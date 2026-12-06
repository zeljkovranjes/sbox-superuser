/// <summary>A module command being run: who asked, its parsed arguments, and the replies the module gives.</summary>
public sealed class SuperuserInvocation
{
	public const int MaximumReplies = 40;

	/// <summary>The player who ran it; null for the server console.</summary>
	public Connection Caller { get; private set; }

	public SuperuserArguments Arguments { get; private set; }

	List<string> _replies = new List<string>();

	public SuperuserInvocation( Connection caller, SuperuserArguments arguments )
	{
		Caller = caller;
		Arguments = arguments;
	}

	public void Reply( string text )
	{
		if ( text is not null && _replies.Count < MaximumReplies ) _replies.Add( text );
	}

	public string Replies() => string.Join( "\n", _replies );
}
