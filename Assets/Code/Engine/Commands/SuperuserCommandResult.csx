/// <summary>How a command ended: an audit outcome (success, nochange, invalid, failed, storage, ...) and the reply in plain words.</summary>
public sealed class SuperuserCommandResult
{
	public string Outcome { get; private set; }
	public string Message { get; private set; }

	public SuperuserCommandResult( string outcome, string message )
	{
		Outcome = outcome;
		Message = message ?? "";
	}

	public static SuperuserCommandResult Success( string message ) => new SuperuserCommandResult( "success", message );
	public static SuperuserCommandResult Refused( string outcome, string message ) => new SuperuserCommandResult( outcome, message );
}
