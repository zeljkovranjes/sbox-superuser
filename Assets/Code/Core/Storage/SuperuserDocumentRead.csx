/// <summary>What reading one file gave: a document, or why not (missing, damaged, or from a newer Superuser).</summary>
public sealed class SuperuserDocumentRead
{
	public SuperuserDocument Document { get; private set; }

	/// <summary>Why there is no document, in plain words; null when there is one or the file doesn't exist.</summary>
	public string Error { get; private set; }

	public bool IsMissing { get; private set; }

	/// <summary>Written by a newer Superuser (unknown schema): it must be neither loaded nor overwritten.</summary>
	public bool IsNewer { get; private set; }

	public SuperuserDocumentRead( SuperuserDocument document, string error, bool isMissing, bool isNewer )
	{
		Document = document;
		Error = error;
		IsMissing = isMissing;
		IsNewer = isNewer;
	}
}
