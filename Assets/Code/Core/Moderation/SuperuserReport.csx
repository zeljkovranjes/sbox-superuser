/// <summary>A player's report about another player, for staff. Times are UTC Unix seconds.</summary>
public sealed class SuperuserReport
{
	public string Id { get; private set; }
	public string Reporter { get; private set; }
	public string Target { get; private set; }
	public string Text { get; private set; }
	public long Created { get; private set; }
	public SuperuserReportState State { get; private set; }

	/// <summary>Staff Steam ID (or the console) that closed it; empty while open.</summary>
	public string ClosedBy { get; private set; }
	public long Closed { get; private set; }

	public SuperuserReport( string id, string reporter, string target, string text, long created )
	{
		Id = id;
		Reporter = reporter;
		Target = target;
		Text = text;
		Created = created;
		State = SuperuserReportState.Open;
		ClosedBy = "";
	}

	public bool IsOpen => State == SuperuserReportState.Open;

	/// <summary>Null when well formed, else what is wrong.</summary>
	public string Problem()
	{
		if ( string.IsNullOrEmpty( Id ) || Id.Length > SuperuserModerationRecord.MaximumIdLength ) return "The report id is missing or too long.";
		if ( !SuperuserSteamId.IsValid( Reporter ) || !SuperuserSteamId.IsValid( Target ) ) return "Reporter and target must be valid Steam IDs.";
		if ( Reporter == Target ) return "Players can't report themselves.";
		if ( !SuperuserModerationRecord.IsReason( Text ) ) return $"Say what happened in 1-{SuperuserModerationRecord.MaximumReasonLength} characters.";
		if ( Created <= 0 || Created > SuperuserUtc.MaximumSeconds ) return "The report time is out of range.";
		if ( IsOpen ) return Closed == 0 ? null : "An open report can't have a closing time.";
		if ( ClosedBy != SuperuserRankResolver.Console && !SuperuserSteamId.IsValid( ClosedBy ) ) return "Whoever closed it isn't a valid Steam ID.";
		return Closed >= Created && Closed <= SuperuserUtc.MaximumSeconds ? null : "The closing time is out of range.";
	}

	/// <summary>Marks it handled or dismissed. Throws when it is already closed or the state is Open.</summary>
	public void Close( string staff, SuperuserReportState state, long now )
	{
		if ( !IsOpen || state == SuperuserReportState.Open ) throw new Exception( "Only an open report can be closed, as handled or dismissed." );
		State = state;
		ClosedBy = staff;
		Closed = now;
	}
}
