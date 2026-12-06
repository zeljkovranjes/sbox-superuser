/// <summary>
/// CAnticheat's files in Superuser's module data (the host's data folder): the flag log in parts
/// (canticheat.flags.n&lt;part&gt;, a new flag rewrites only the newest part, a few seconds after it changed), each evidence
/// bundle as a file of its own (canticheat.evidence.&lt;flag id&gt;, written with its flag and deleted when the log lets it
/// go) and the strikes (canticheat.strikes, a few seconds after they changed).
/// </summary>
public sealed class CAnticheatFlagStore
{
	const string PartPrefix = "canticheat.flags.n";
	const string EvidencePrefix = "canticheat.evidence.";
	const string StrikesFile = "canticheat.strikes";
	const double SaveSeconds = 10;
	const int MostSweep = 512;

	double _changedAt = -1;
	int _strikesVersion;
	double _strikesChangedAt = -1;
	string _lastError = "";

	/// <summary>The saved log, or an empty one when there is none yet or it can't be read (said in the log).</summary>
	public CAnticheatFlagLog Load()
	{
		try
		{
			var files = Superuser.ModuleFiles( CAnticheatSettings.Module );
			var parts = new List<string>();
			for ( int i = 0; i < files.Count && i < MostSweep; i++ )
			{
				var name = "canticheat." + files[i];
				if ( !name.StartsWith( PartPrefix ) || parts.Count >= CAnticheatFlagLog.MostParts * 2 ) continue;
				var text = Superuser.ModuleRead( name );
				if ( text is not null ) parts.Add( text );
			}

			var log = CAnticheatFlagLog.Read( parts );
			Sweep( log, files );
			return log;
		}
		catch ( Exception e )
		{
			Log.Warning( "CAnticheat: the flag log couldn't be read, starting a new one: " + e.Message );
			return new CAnticheatFlagLog();
		}
	}

	// Evidence files whose flag is gone or lost its evidence (a run that stopped between writes)
	static void Sweep( CAnticheatFlagLog log, List<string> files )
	{
		var keep = log.WithEvidence();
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

	/// <summary>Writes the changed parts some seconds after a change (a burst of flags is one write); <paramref name="force"/> writes now.</summary>
	public void Save( CAnticheatFlagLog log, bool force )
	{
		var dirty = log.DirtyParts();
		if ( dirty.Count == 0 ) return;
		var now = RealTime.Now;
		if ( _changedAt < 0 ) _changedAt = now;
		if ( !force && now - _changedAt < SaveSeconds ) return;
		for ( int i = 0; i < dirty.Count; i++ )
		{
			var problem = Superuser.ModuleWrite( PartPrefix + dirty[i], log.Part( dirty[i] ) );
			if ( problem is not null )
			{
				Failed( now, "the flag log wasn't saved", problem );
				return;
			}

			log.Saved( dirty[i] );
		}

		var obsolete = log.ObsoleteParts();
		for ( int i = 0; i < obsolete.Count; i++ )
		{
			var problem = Superuser.ModuleDelete( PartPrefix + obsolete[i] );
			if ( problem is not null )
			{
				Failed( now, "an old part of the flag log wasn't deleted", problem );
				return;
			}

			log.Deleted( obsolete[i] );
		}

		_changedAt = -1;
		_lastError = "";
	}

	/// <summary>The saved strikes, or none when there are none yet or they can't be read (said in the log).</summary>
	public CAnticheatStrikes LoadStrikes()
	{
		try
		{
			var text = Superuser.ModuleRead( StrikesFile );
			var strikes = text is null ? new CAnticheatStrikes() : CAnticheatStrikes.Read( text );
			_strikesVersion = strikes.Version;
			return strikes;
		}
		catch ( Exception e )
		{
			Log.Warning( "CAnticheat: the strikes couldn't be read, everyone starts at none: " + e.Message );
			return new CAnticheatStrikes();
		}
	}

	/// <summary>Writes the strikes some seconds after they changed; <paramref name="force"/> writes now.</summary>
	public void SaveStrikes( CAnticheatStrikes strikes, double unixNow, double decayMinutes, bool force )
	{
		if ( strikes.Version == _strikesVersion ) return;
		var now = RealTime.Now;
		if ( _strikesChangedAt < 0 ) _strikesChangedAt = now;
		if ( !force && now - _strikesChangedAt < SaveSeconds ) return;
		var version = strikes.Version;
		var problem = Superuser.ModuleWrite( StrikesFile, strikes.Write( unixNow, decayMinutes ) );
		if ( problem is not null )
		{
			_strikesChangedAt = now;
			Failed( now, "the strikes weren't saved", problem );
			return;
		}

		_strikesVersion = version;
		_strikesChangedAt = -1;
	}

	// One warning per distinct problem; the next save tries again after the delay
	void Failed( double now, string what, string problem )
	{
		_changedAt = now;
		if ( problem == _lastError ) return;
		_lastError = problem;
		Log.Warning( $"CAnticheat: {what}, trying again shortly: {problem}" );
	}
}
