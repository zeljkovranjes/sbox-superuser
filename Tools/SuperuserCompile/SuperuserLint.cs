using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Breen traps that publish and then fail, or misbehave, only when the line runs (CLAUDE.md "Breen gotchas found here",
// sbox-picasso/docs/breen.md). Syntax checks over every script, with the script classes indexed by name; a name the
// scripts don't declare is looked up in the engine through the script resolver.
static class SuperuserLint
{
	// House rules from CLAUDE.md whose failure doesn't reproduce on the installed Breen with the engine's resolver (an
	// expression-bodied void engine call, a protected call on another instance and overloads all ran when called):
	// reported as warnings, which don't fail the check
	public static readonly HashSet<string> HouseRules = new( StringComparer.Ordinal ) { "SU_EXPRESSION_VOID", "SU_PROTECTED_CALL", "SU_OVERLOAD" };

	sealed class ScriptClass
	{
		public ClassDeclarationSyntax Syntax;
		public string File;
		public string Base;
	}

	public static List<CompileProblem> Run( SuperuserEngine engine, Dictionary<string, string> sources )
	{
		var options = new CSharpParseOptions( LanguageVersion.CSharp14, DocumentationMode.None, SourceCodeKind.Script );
		var trees = sources.OrderBy( p => p.Key, StringComparer.Ordinal ).Select( p => CSharpSyntaxTree.ParseText( p.Value, options, p.Key ) ).ToList();
		var classes = new Dictionary<string, ScriptClass>( StringComparer.Ordinal );
		foreach ( var tree in trees )
			foreach ( var syntax in tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>() )
				classes.TryAdd( syntax.Identifier.ValueText, new ScriptClass { Syntax = syntax, File = tree.FilePath, Base = BaseName( syntax ) } );

		// Every name a script declares a type for (fields, properties, methods' return types), for "is this a Dictionary"
		var memberTypes = new Dictionary<string, List<string>>( StringComparer.Ordinal );
		foreach ( var c in classes.Values )
			foreach ( var member in c.Syntax.Members )
				foreach ( var (name, type) in Declared( member ) )
				{
					if ( !memberTypes.TryGetValue( name, out var list ) ) memberTypes[name] = list = new List<string>();
					list.Add( type );
				}
		var scriptMethods = classes.Values.SelectMany( c => c.Syntax.Members.OfType<MethodDeclarationSyntax>() ).Select( m => m.Identifier.ValueText ).ToHashSet( StringComparer.Ordinal );

		var problems = new List<CompileProblem>();
		foreach ( var c in classes.Values )
		{
			StaticFields( c, problems );
			GetOnlyProperties( c, problems );
			Overloads( c, classes, engine, problems );
			ExpressionVoids( c, scriptMethods, problems );
			ProtectedCalls( c, classes, problems );
		}
		foreach ( var tree in trees )
		{
			KeyValuePairs( tree, memberTypes, problems );
			CaseLabels( tree, classes, problems );
		}
		return problems;
	}

	static CompileProblem At( SyntaxNode node, string code, string message )
	{
		var at = node.GetLocation().GetLineSpan();
		return new CompileProblem( at.Path, at.StartLinePosition.Line + 1, at.StartLinePosition.Character + 1, code, message );
	}

	static string BaseName( ClassDeclarationSyntax syntax )
	{
		var first = syntax.BaseList?.Types.FirstOrDefault()?.Type;
		return first switch
		{
			QualifiedNameSyntax q => q.ToString(),
			SimpleNameSyntax s => s.Identifier.ValueText,
			_ => null,
		};
	}

	static IEnumerable<(string Name, string Type)> Declared( MemberDeclarationSyntax member )
	{
		switch ( member )
		{
			case FieldDeclarationSyntax f:
				foreach ( var v in f.Declaration.Variables ) yield return (v.Identifier.ValueText, f.Declaration.Type.ToString());
				break;
			case PropertyDeclarationSyntax p:
				yield return (p.Identifier.ValueText, p.Type.ToString());
				break;
			case MethodDeclarationSyntax m:
				yield return (m.Identifier.ValueText, m.ReturnType.ToString());
				break;
		}
	}

	// A plain static field fails ("Field declaration with modifiers 'static' is not supported"): const, static readonly
	// or instance only
	static void StaticFields( ScriptClass c, List<CompileProblem> problems )
	{
		foreach ( var field in c.Syntax.Members.OfType<FieldDeclarationSyntax>() )
			if ( field.Modifiers.Any( SyntaxKind.StaticKeyword ) && !field.Modifiers.Any( SyntaxKind.ReadOnlyKeyword ) )
				problems.Add( At( field, "SU_STATIC_FIELD", $"{c.Syntax.Identifier.ValueText}: a mutable static field; script fields are instance, const or static readonly." ) );
	}

	// `{ get; }` auto-properties and static properties aren't supported in script classes
	static void GetOnlyProperties( ScriptClass c, List<CompileProblem> problems )
	{
		foreach ( var property in c.Syntax.Members.OfType<PropertyDeclarationSyntax>() )
		{
			if ( property.Modifiers.Any( SyntaxKind.StaticKeyword ) )
			{
				problems.Add( At( property, "SU_STATIC_PROPERTY", $"{c.Syntax.Identifier.ValueText}.{property.Identifier.ValueText}: a static property; script properties are instance only (use a static method)." ) );
				continue;
			}
			var accessors = property.AccessorList?.Accessors;
			if ( accessors is { Count: 1 } list && list[0].IsKind( SyntaxKind.GetAccessorDeclaration ) && list[0].Body is null && list[0].ExpressionBody is null )
				problems.Add( At( property, "SU_GET_ONLY", $"{c.Syntax.Identifier.ValueText}.{property.Identifier.ValueText}: a get-only auto-property; use {{ get; private set; }}." ) );
		}
	}

	// House rule: two methods with one name in a script class, or a script method named like a method of its engine base
	// class it doesn't override (Picasso's Focus( int ) on a Panel broke a reload on an older engine)
	static void Overloads( ScriptClass c, Dictionary<string, ScriptClass> classes, SuperuserEngine engine, List<CompileProblem> problems )
	{
		var methods = c.Syntax.Members.OfType<MethodDeclarationSyntax>().ToList();
		foreach ( var group in methods.GroupBy( m => m.Identifier.ValueText ).Where( g => g.Count() > 1 ) )
			foreach ( var method in group.Skip( 1 ) )
				problems.Add( At( method, "SU_OVERLOAD", $"{c.Syntax.Identifier.ValueText}.{group.Key} is declared {group.Count()} times; give each overload its own name." ) );

		var engineBase = EngineBase( c, classes, engine );
		if ( engineBase is null ) return;
		var engineMethods = engineBase.GetMethods( BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static )
			.Where( m => (m.IsPublic || m.IsFamily || m.IsFamilyOrAssembly) && !m.IsSpecialName ).Select( m => m.Name ).ToHashSet( StringComparer.Ordinal );
		foreach ( var method in methods )
			if ( !method.Modifiers.Any( SyntaxKind.OverrideKeyword ) && !method.Modifiers.Any( SyntaxKind.NewKeyword ) && engineMethods.Contains( method.Identifier.ValueText ) )
				problems.Add( At( method, "SU_OVERLOAD", $"{c.Syntax.Identifier.ValueText}.{method.Identifier.ValueText} overloads {engineBase.Name}.{method.Identifier.ValueText} (not an override); pick a name the engine type doesn't have." ) );
	}

	// The first engine type up the script base chain
	static Type EngineBase( ScriptClass c, Dictionary<string, ScriptClass> classes, SuperuserEngine engine )
	{
		var name = c.Base;
		for ( int depth = 0; name != null && depth < 64; depth++ )
		{
			if ( !classes.TryGetValue( name, out var script ) ) return engine.Resolver.ResolveType( name );
			name = script.Base;
		}
		return null;
	}

	// House rule: `void X() => EngineCall( … );` was blamed for "Expected a value." (CLAUDE.md; the case turned out to be
	// an undeclared field, which SuperuserCompiler reports); a block body is the rule
	static void ExpressionVoids( ScriptClass c, HashSet<string> scriptMethods, List<CompileProblem> problems )
	{
		foreach ( var method in c.Syntax.Members.OfType<MethodDeclarationSyntax>() )
		{
			if ( method.ExpressionBody is null || method.ReturnType is not PredefinedTypeSyntax { Keyword.ValueText: "void" } ) continue;
			if ( method.ExpressionBody.Expression is not InvocationExpressionSyntax call ) continue;
			var name = call.Expression switch
			{
				MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
				SimpleNameSyntax s => s.Identifier.ValueText,
				_ => null,
			};
			if ( name != null && scriptMethods.Contains( name ) ) continue;
			problems.Add( At( method, "SU_EXPRESSION_VOID", $"{c.Syntax.Identifier.ValueText}.{method.Identifier.ValueText}: a void method whose expression body calls an engine member; give it a block body." ) );
		}
	}

	// House rule: a protected non-virtual method of a script base class called on another instance than this one
	static void ProtectedCalls( ScriptClass c, Dictionary<string, ScriptClass> classes, List<CompileProblem> problems )
	{
		var inherited = new HashSet<string>( StringComparer.Ordinal );
		var name = c.Base;
		for ( int depth = 0; name != null && depth < 64 && classes.TryGetValue( name, out var script ); depth++ )
		{
			foreach ( var m in script.Syntax.Members.OfType<MethodDeclarationSyntax>() )
				if ( m.Modifiers.Any( SyntaxKind.ProtectedKeyword ) && !m.Modifiers.Any( SyntaxKind.VirtualKeyword ) && !m.Modifiers.Any( SyntaxKind.OverrideKeyword ) && !m.Modifiers.Any( SyntaxKind.AbstractKeyword ) )
					inherited.Add( m.Identifier.ValueText );
			name = script.Base;
		}
		if ( inherited.Count == 0 ) return;
		foreach ( var call in c.Syntax.DescendantNodes().OfType<InvocationExpressionSyntax>() )
			if ( call.Expression is MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax and not BaseExpressionSyntax } access && inherited.Contains( access.Name.Identifier.ValueText ) )
				problems.Add( At( call, "SU_PROTECTED_CALL", $"{c.Syntax.Identifier.ValueText} calls the protected non-virtual {access.Name.Identifier.ValueText} on another instance; make it public or call it on this." ) );
	}

	// KeyValuePair isn't exposed to scripts: naming the type fails (SCR_TYPE), and .Key/.Value on a pair fails
	// (SCR_BIND) unless the pair comes from enumerating a Dictionary<,> (Breen enumerates those itself). Flagged where
	// the enumerated thing is declared as another source of pairs: a JsonObject, an IDictionary, IReadOnlyDictionary,
	// SortedDictionary... (an undeclared or engine-returned collection isn't followed)
	static void KeyValuePairs( SyntaxTree tree, Dictionary<string, List<string>> memberTypes, List<CompileProblem> problems )
	{
		var root = tree.GetRoot();
		foreach ( var name in root.DescendantNodes().OfType<SimpleNameSyntax>() )
			if ( name.Identifier.ValueText == "KeyValuePair" )
				problems.Add( At( name, "SU_KEYVALUEPAIR", "KeyValuePair is unavailable to scripts; enumerate the Dictionary with var, or its Keys." ) );

		foreach ( var loop in root.DescendantNodes().OfType<ForEachStatementSyntax>() )
		{
			if ( !loop.Type.IsVar ) continue;
			var variable = loop.Identifier.ValueText;
			var use = loop.Statement.DescendantNodes().OfType<MemberAccessExpressionSyntax>()
				.FirstOrDefault( m => m.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == variable && m.Name.Identifier.ValueText is "Key" or "Value" );
			if ( use is null ) continue;
			var types = DeclaredTypes( loop.Expression, loop, memberTypes );
			if ( types.Count == 0 || !types.All( YieldsUnavailablePairs ) ) continue;
			problems.Add( At( use, "SU_KEYVALUEPAIR", $"'{use}' on a pair from a {types[0]} fails when it runs (GetMember '{use.Name}' is unavailable on KeyValuePair`2); only a Dictionary<,>'s pairs work." ) );
		}
	}

	static bool YieldsUnavailablePairs( string type )
	{
		type = type.TrimEnd( '?' );
		if ( type.StartsWith( "Dictionary<", StringComparison.Ordinal ) || type.StartsWith( "System.Collections.Generic.Dictionary<", StringComparison.Ordinal ) ) return false;
		return type.EndsWith( "JsonObject", StringComparison.Ordinal ) || type.Contains( "Dictionary<", StringComparison.Ordinal ) || type.Contains( "KeyValuePair", StringComparison.Ordinal );
	}

	// The declared types of the enumerated expression's name: the local or parameter in scope, else every field,
	// property or method of a script class with that name; empty when nothing declares it
	static List<string> DeclaredTypes( ExpressionSyntax expression, SyntaxNode at, Dictionary<string, List<string>> memberTypes )
	{
		var name = expression switch
		{
			IdentifierNameSyntax id => id.Identifier.ValueText,
			MemberAccessExpressionSyntax m => m.Name.Identifier.ValueText,
			InvocationExpressionSyntax { Expression: IdentifierNameSyntax id } => id.Identifier.ValueText,
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax m } => m.Name.Identifier.ValueText,
			_ => null,
		};
		if ( name is null ) return new List<string>();
		var scope = at.Ancestors().OfType<BaseMethodDeclarationSyntax>().FirstOrDefault() as SyntaxNode ?? at.Ancestors().OfType<AccessorDeclarationSyntax>().FirstOrDefault();
		if ( scope != null && expression is IdentifierNameSyntax )
		{
			foreach ( var parameter in scope.DescendantNodes().OfType<ParameterSyntax>() )
				if ( parameter.Identifier.ValueText == name && parameter.Type != null ) return new List<string> { parameter.Type.ToString() };
			foreach ( var local in scope.DescendantNodes().OfType<VariableDeclarationSyntax>() )
				foreach ( var v in local.Variables )
					if ( v.Identifier.ValueText == name )
						return !local.Type.IsVar ? new List<string> { local.Type.ToString() }
							: v.Initializer?.Value is ObjectCreationExpressionSyntax created ? new List<string> { created.Type.ToString() }
							: new List<string>();
		}
		return memberTypes.TryGetValue( name, out var types ) ? types : new List<string>();
	}

	// A case label naming another script class's const string field doesn't compile in a script switch (SCR_TYPE on
	// that class); a literal, an own const or an integral const work
	static void CaseLabels( SyntaxTree tree, Dictionary<string, ScriptClass> classes, List<CompileProblem> problems )
	{
		foreach ( var label in tree.GetRoot().DescendantNodes().OfType<CaseSwitchLabelSyntax>() )
		{
			if ( label.Value is not MemberAccessExpressionSyntax { Expression: IdentifierNameSyntax owner } access ) continue;
			if ( !classes.TryGetValue( owner.Identifier.ValueText, out var c ) ) continue;
			var constant = c.Syntax.Members.OfType<FieldDeclarationSyntax>()
				.FirstOrDefault( f => f.Modifiers.Any( SyntaxKind.ConstKeyword ) && f.Declaration.Variables.Any( v => v.Identifier.ValueText == access.Name.Identifier.ValueText ) );
			if ( constant?.Declaration.Type is PredefinedTypeSyntax { Keyword.ValueText: "string" } )
				problems.Add( At( label, "SU_CASE_CONST", $"case {access}: a switch label can't name another class's const string; use the literal." ) );
		}
	}
}
