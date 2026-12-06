/// <summary>Reads the moderation file's data across frames (see <see cref="SuperuserStepReader"/>): records, then tallies.</summary>
public sealed class SuperuserModerationReader : SuperuserStepReader
{
	// A record checks up to about 700 characters of text (two reasons, template, ids) character by character: four units; a tally one
	const int UnitsPerRecord = 4;

	JsonArray _records;
	JsonArray _tallies;

	/// <summary>The ledger; complete once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserModerationLedger Ledger { get; private set; }

	public SuperuserModerationReader( JsonObject data )
	{
		Ledger = new SuperuserModerationLedger();
		try
		{
			// Schema 1 files have no tallies
			var hasTallies = data.ContainsKey( "tallies" );
			SuperuserJson.Fields( data, hasTallies ? "records,tallies" : "records", "moderation" );
			_records = SuperuserJson.Array( data, "records", SuperuserModerationLedger.MaximumRecords, "moderation" );
			_tallies = hasTallies ? SuperuserJson.Array( data, "tallies", SuperuserModerationLedger.MaximumTallies, "moderation" ) : new JsonArray();
			Begin( _records.Count + _tallies.Count );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		if ( index >= _records.Count )
		{
			var at = $"moderation tally {index - _records.Count + 1}";
			var refused = Ledger.RestoreTally( SuperuserModerationFormat.ReadTally( SuperuserJson.Item( _tallies, index - _records.Count, at ), at ) );
			if ( refused is not null ) throw new Exception( $"{at}: {refused}" );
			return 1;
		}

		var where = $"moderation record {index + 1}";
		var problem = Ledger.Restore( SuperuserModerationFormat.ReadRecord( SuperuserJson.Item( _records, index, where ), where ) );
		if ( problem is not null ) throw new Exception( problem );
		return UnitsPerRecord;
	}
}
