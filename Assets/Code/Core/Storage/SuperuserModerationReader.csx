/// <summary>Reads the moderation file's data across frames (see <see cref="SuperuserStepReader"/>).</summary>
public sealed class SuperuserModerationReader : SuperuserStepReader
{
	JsonArray _records;

	/// <summary>The ledger; complete once <see cref="SuperuserStepReader.IsDone"/> with no error.</summary>
	public SuperuserModerationLedger Ledger { get; private set; }

	public SuperuserModerationReader( JsonObject data )
	{
		Ledger = new SuperuserModerationLedger();
		try
		{
			SuperuserJson.Fields( data, "records", "moderation" );
			_records = SuperuserJson.Array( data, "records", SuperuserModerationLedger.MaximumRecords, "moderation" );
			Begin( _records.Count );
		}
		catch ( Exception e )
		{
			Fail( e.Message );
		}
	}

	protected override int ReadItem( int index )
	{
		var where = $"moderation record {index + 1}";
		var problem = Ledger.Restore( SuperuserModerationFormat.ReadRecord( SuperuserJson.Item( _records, index, where ), where ) );
		if ( problem is not null ) throw new Exception( problem );
		return 1;
	}
}
