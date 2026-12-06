/// <summary>
/// Sandbox's server settings (its replicated game ConVars, <c>ServerSettings.All</c>) for Superuser's settings: listed
/// with Sandbox's titles, groups and sections, their kind from the ConVar's type and their range where one is declared,
/// and changed on the host through <c>ServerSettings.Set</c>, so Sandbox's own checks, its admin events, its "setting
/// changed" notice and replication all apply. A value is checked against its kind and range here before Sandbox sees it.
/// </summary>
public static class SuperuserSandboxSettings
{
	public const int MaximumSettings = 256;
	const int MaximumText = 256;
	const int MaximumChoices = 64;
	const float ListSeconds = 0.5f;

	/// <summary>The settings as Superuser's game-settings JSON, built again at most twice a second or after a change.</summary>
	public static string List( SuperuserSandboxSettingsCache cache )
	{
		if ( cache.Text is not null && RealTime.Now - cache.BuiltAt < ListSeconds ) return cache.Text;
		var items = new JsonArray();
		foreach ( var setting in ServerSettings.All )
		{
			if ( items.Count >= MaximumSettings ) break;
			var item = Item( setting );
			if ( item is not null ) items.Add( item );
		}

		var root = new JsonObject();
		root["settings"] = items;
		cache.Text = root.ToJsonString();
		cache.BuiltAt = RealTime.Now;
		return cache.Text;
	}

	static JsonObject Item( ServerSettings.Setting setting )
	{
		var key = setting.Name;
		if ( !SuperuserKey.IsValid( key ) ) return null;
		var kind = Kind( setting );
		var item = new JsonObject();
		item["key"] = JsonValue.Create( key );
		item["title"] = JsonValue.Create( Phrase( setting.Title ) );
		item["description"] = JsonValue.Create( Phrase( setting.Description ?? "" ) );
		item["group"] = JsonValue.Create( Group( setting ) );
		item["section"] = JsonValue.Create( "settings" );
		item["kind"] = JsonValue.Create( kind );
		var range = setting.Property.GetCustomAttribute<RangeAttribute>();
		if ( range is not null && (kind == "number" || kind == "integer") )
		{
			item["min"] = JsonValue.Create( (double)range.Min );
			item["max"] = JsonValue.Create( (double)range.Max );
		}

		var step = setting.Property.GetCustomAttribute<StepAttribute>();
		if ( step is not null && kind == "number" ) item["step"] = JsonValue.Create( (double)step.Step );
		item["choices"] = SuperuserJson.TextArray( kind == "choice" ? Choices( setting ) : new List<string>() );
		item["value"] = JsonValue.Create( Value( setting ) );
		return item;
	}

	/// <summary>bool, integer, number, choice (an enum) or text, from the ConVar property's type.</summary>
	static string Kind( ServerSettings.Setting setting )
	{
		var type = setting.Property.PropertyType;
		if ( type == typeof( bool ) ) return "bool";
		if ( type == typeof( int ) || type == typeof( long ) ) return "integer";
		if ( type == typeof( float ) || type == typeof( double ) ) return "number";
		if ( type.IsEnum ) return "choice";
		return "text";
	}

	static List<string> Choices( ServerSettings.Setting setting )
	{
		var choices = new List<string>();
		var description = TypeLibrary.GetEnumDescription( setting.Property.PropertyType );
		if ( description is null ) return choices;
		foreach ( var entry in description )
			if ( choices.Count < MaximumChoices ) choices.Add( entry.Name );
		return choices;
	}

	// The ConVar's value as Superuser writes values: "true"/"false", plain decimals, an enum's name, or the text
	static string Value( ServerSettings.Setting setting )
	{
		var value = setting.Property.GetValue( null );
		if ( value is bool on ) return on ? "true" : "false";
		if ( value is int whole ) return whole.ToString();
		if ( value is long wide ) return wide.ToString();
		if ( value is float single ) return SuperuserArgumentParser.Format( single );
		if ( value is double number ) return SuperuserArgumentParser.Format( number );
		return value is null ? "" : value.ToString();
	}

	static string Group( ServerSettings.Setting setting )
	{
		var group = Phrase( ServerSettings.GroupTitle( setting.Group ) );
		var section = setting.Section;
		if ( string.IsNullOrEmpty( section ) ) return "Sandbox: " + group;
		var token = "server.section." + section.ToLowerInvariant();
		var phrase = Game.Language.GetPhrase( token );
		return "Sandbox: " + group + " · " + (phrase == token ? section : phrase);
	}

	// "#server.x" phrase keys as the player's language says them; plain text as it is
	static string Phrase( string text )
	{
		if ( string.IsNullOrEmpty( text ) || text[0] != '#' ) return text ?? "";
		return Game.Language.GetPhrase( text.Substring( 1 ) );
	}

	/// <summary>On the host: checks the value against the setting and has Sandbox set it. Null when it changed, else why not.</summary>
	public static string Change( SuperuserSandboxSettingsCache cache, string key, string value )
	{
		ServerSettings.Setting setting = null;
		foreach ( var candidate in ServerSettings.All )
			if ( candidate.Name == key ) setting = candidate;
		if ( setting is null ) return $"Sandbox has no server setting '{key}'.";
		var kind = Kind( setting );
		var text = (value ?? "").Trim();
		var problem = Check( setting, kind, text );
		if ( problem is not null ) return problem;
		cache.Text = null;
		cache.Applying = true;
		try
		{
			ServerSettings.Set( key, Typed( kind, text ) );
		}
		finally
		{
			cache.Applying = false;
		}

		var now = Value( setting );
		if ( Same( kind, now, text ) ) return null;
		return $"Sandbox kept {key} at {now}: it refused the change.";
	}

	static string Check( ServerSettings.Setting setting, string kind, string text )
	{
		var key = setting.Name;
		if ( kind == "bool" ) return text == "true" || text == "false" ? null : $"{key} is on or off: true or false.";
		if ( kind == "choice" )
		{
			var choices = Choices( setting );
			return choices.Contains( text ) ? null : $"{key} is one of {string.Join( ", ", choices )}.";
		}

		if ( kind == "text" ) return text.Length <= MaximumText ? null : $"{key} holds at most {MaximumText} characters.";
		if ( kind == "integer" && !SuperuserArgumentParser.IsInteger( text ) ) return $"{key} takes a whole number, like 5.";
		if ( kind == "number" && !SuperuserArgumentParser.IsNumber( text ) ) return $"{key} takes a number, like 2 or 0.5.";
		var number = SuperuserArgumentParser.ReadNumber( text );
		var range = setting.Property.GetCustomAttribute<RangeAttribute>();
		if ( range is null || (number >= range.Min && number <= range.Max) ) return null;
		return $"{key} goes from {SuperuserArgumentParser.Format( range.Min )} to {SuperuserArgumentParser.Format( range.Max )}; {text} is out of range.";
	}

	// What ServerSettings.Set takes: the ConVar's own type, so Sandbox writes it in its own format
	static object Typed( string kind, string text )
	{
		if ( kind == "bool" ) return text == "true";
		if ( kind == "integer" ) return (int)SuperuserArgumentParser.ReadInteger( text );
		if ( kind == "number" ) return (float)SuperuserArgumentParser.ReadNumber( text );
		return text;
	}

	static bool Same( string kind, string now, string wanted )
	{
		if ( kind != "number" && kind != "integer" ) return now == wanted;
		if ( !SuperuserArgumentParser.IsNumber( now ) ) return false;
		return Math.Abs( SuperuserArgumentParser.ReadNumber( now ) - SuperuserArgumentParser.ReadNumber( wanted ) ) < 0.0001;
	}
}
