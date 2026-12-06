/// <summary>
/// A module command being run: who asked, its parsed arguments, the replies the module gives, whether it refused
/// (with an audit outcome other than success) and the command lines that would undo it.
/// </summary>
public sealed class SuperuserInvocation
{
	public const int MaximumReplies = 40;
	public const int MaximumUndoLines = 8;
	public const int MaximumUndoLength = 512;

	/// <summary>The player who ran it; null for the server console.</summary>
	public Connection Caller { get; private set; }

	public SuperuserArguments Arguments { get; private set; }

	/// <summary>"" while it hasn't refused; else an audit outcome other than success (nochange, invalid, failed, ...).</summary>
	public string Refusal { get; private set; } = "";

	List<string> _replies = new List<string>();
	List<string> _undo = new List<string>();

	public SuperuserInvocation( Connection caller, SuperuserArguments arguments )
	{
		Caller = caller;
		Arguments = arguments;
	}

	public void Reply( string text )
	{
		if ( text is not null && _replies.Count < MaximumReplies ) _replies.Add( text );
	}

	/// <summary>
	/// The command didn't do what was asked: <c>outcome</c> is one of the audit outcomes other than success (anything
	/// else counts as failed, logged), <c>text</c> says why. The first refusal counts.
	/// </summary>
	public void Refuse( string outcome, string text )
	{
		var known = outcome is not null && outcome != "success" && SuperuserAuditEntry.Outcomes.Split( ',' ).Contains( outcome );
		if ( !known ) Log.Warning( $"Superuser: a module refused with the outcome '{outcome}', which isn't one; recorded as failed." );
		if ( Refusal != "" ) return;
		Refusal = known ? outcome : "failed";
		Reply( string.IsNullOrWhiteSpace( text ) ? "It didn't work." : text );
	}

	/// <summary>A command line that undoes what the command did (without its / prefix); bad lines are logged and dropped.</summary>
	public void Undo( string line )
	{
		var text = (line ?? "").Trim();
		if ( text == "" || text.Length > MaximumUndoLength || text.Contains( "\n" ) || _undo.Count >= MaximumUndoLines )
		{
			Log.Warning( $"Superuser: an undo line was dropped (empty, over {MaximumUndoLength} characters, several lines, or more than {MaximumUndoLines})." );
			return;
		}

		_undo.Add( text );
	}

	public string Replies() => string.Join( "\n", _replies );

	/// <summary>The undo lines, '\n' between them; "" for none (always none once it refused).</summary>
	public string UndoLines() => Refusal != "" ? "" : string.Join( "\n", _undo );
}
