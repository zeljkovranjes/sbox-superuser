/// <summary>Chooses between a kind's two copies (superuser/&lt;kind&gt;.a.json and .b.json).</summary>
public static class SuperuserDocumentCopies
{
	public const string CopyA = "a";
	public const string CopyB = "b";

	/// <summary>
	/// The newer valid copy wins (A on a tie) and the next save goes to the other. A copy from a newer Superuser
	/// refuses everything. A damaged copy is skipped when the other is valid; with no valid copy and a damaged one,
	/// nothing is loaded or written until someone repairs or removes the file.
	/// </summary>
	public static SuperuserDocumentChoice Choose( string kind, SuperuserDocumentRead a, SuperuserDocumentRead b )
	{
		if ( a.IsNewer || b.IsNewer )
		{
			var newer = a.IsNewer ? Path( kind, CopyA ) + ": " + a.Error : Path( kind, CopyB ) + ": " + b.Error;
			return Refused( newer + " Refusing to load or overwrite it; update Superuser." );
		}

		var useA = a.Document is not null && (b.Document is null || a.Document.Generation >= b.Document.Generation);
		var useB = !useA && b.Document is not null;
		if ( useA ) return new SuperuserDocumentChoice( a.Document, null, true, CopyB, a.Document.Generation + 1 );
		if ( useB ) return new SuperuserDocumentChoice( b.Document, null, true, CopyA, b.Document.Generation + 1 );

		if ( a.IsMissing && b.IsMissing ) return new SuperuserDocumentChoice( null, null, true, CopyA, 1 );
		var damaged = a.IsMissing ? Path( kind, CopyB ) + ": " + b.Error : Path( kind, CopyA ) + ": " + a.Error;
		return Refused( damaged + " No good copy is left; repair or remove the file." );
	}

	/// <summary>The data path of one copy: superuser/ranks.a.json.</summary>
	public static string Path( string kind, string copy ) => $"{SuperuserStoragePaths.Root}/{kind}.{copy}.json";

	static SuperuserDocumentChoice Refused( string error ) => new SuperuserDocumentChoice( null, error, false, "", 0 );
}
