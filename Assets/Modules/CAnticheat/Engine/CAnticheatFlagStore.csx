/// <summary>
/// The flag log and the evidence bundles in Superuser's module data (the host's data folder): the log as one file
/// (canticheat.flags) written a few seconds after it changed, each bundle as a file of its own
/// (canticheat.evidence.&lt;flag id&gt;) written with its flag and deleted when the log lets it go.
/// </summary>
public sealed class CAnticheatFlagStore
{
	const string LogFile = "canticheat.flags";
	const string EvidencePrefix = "canticheat.evidence.";
	const double SaveSeconds = 10;
	const int MostSweep = 512;

	int _savedVersion;
	double _changedAt = -1;
	string _lastError = "";

	/// <summary>The saved log, or an empty one when there is none yet or it can't be read (said in the log).</summary>
	public CAnticheatFlagLog Load()
	{
		try
		{
			var text = Superuser.ModuleRead( LogFile );
			if ( text is null ) return new CAnticheatFlagLog();
			var log = CAnticheatFlagLog.Read( text );
			Sweep( log );
			return log;
		}
		catch ( Exception e )
		{
			Log.Warning( "CAnticheat: the flag log couldn't be read, starting a new one: " + e.Message );
			return new CAnticheatFlagLog();
		}
	}

	// Evidence files whose flag is gone or lost its evidence (a run that stopped between writes)
	static void Sweep( CAnticheatFlagLog log )
	{
		var keep = log.WithEvidence();
		var files = Superuser.ModuleFiles( CAnticheatSettings.Module );
		for ( int i = 0; i < files.Count && i < MostSweep; i++ )
		{
			// The names come without the module id ("evidence.f3a…")
			var name = "canticheat." + files[i];
			if ( name.StartsWith( EvidencePrefix ) && !keep.Contains( name.Substring( EvidencePrefix.Length ) ) ) Superuser.ModuleDelete( name );
		}
	}

	/// <summary>Writes a flag's bundle; false when it couldn't be (the flag is kept without evidence).</summary>
	public bool WriteEvidence( string flagId, string bundle )
	{
		var problem = Superuser.ModuleWrite( EvidencePrefix + flagId, bundle );
		if ( problem is null ) return true;
		Log.Warning( $"CAnticheat: the evidence of flag {flagId} wasn't saved: {problem}" );
		return false;
	}

	/// <summary>A flag's bundle (JSON text), or null when it is gone.</summary>
	public string ReadEvidence( string flagId )
	{
		try
		{
			return Superuser.ModuleRead( EvidencePrefix + flagId );
		}
		catch ( Exception e )
		{
			Log.Warning( $"CAnticheat: the evidence of flag {flagId} couldn't be read: {e.Message}" );
			return null;
		}
	}

	public void DeleteEvidence( string flagId )
	{
		if ( flagId is null ) return;
		var problem = Superuser.ModuleDelete( EvidencePrefix + flagId );
		if ( problem is not null ) Log.Warning( $"CAnticheat: old evidence {flagId} wasn't deleted: {problem}" );
	}

	/// <summary>Writes the log some seconds after it changed (so a burst of flags is one write); <paramref name="force"/> writes now.</summary>
	public void Save( CAnticheatFlagLog log, bool force )
	{
		if ( log.Version == _savedVersion ) return;
		var now = RealTime.Now;
		if ( _changedAt < 0 ) _changedAt = now;
		if ( !force && now - _changedAt < SaveSeconds ) return;
		var problem = Superuser.ModuleWrite( LogFile, log.Write() );
		if ( problem is null )
		{
			_savedVersion = log.Version;
			_changedAt = -1;
			_lastError = "";
			return;
		}

		_changedAt = now;
		if ( problem == _lastError ) return;
		_lastError = problem;
		Log.Warning( "CAnticheat: the flag log wasn't saved, trying again shortly: " + problem );
	}
}
