/// <summary>
/// The stand-in feed's bans and gags (<see cref="SuperuserMenuFakeData"/>): made-up restrictions answering the
/// "restrictions" list a page at a time, filtered by kind (the query's Key) and by name or Steam ID (its Search).
/// </summary>
public sealed class SuperuserMenuFakeRestrictions
{
	const long TicksPerMinute = 600000000L;
	const int MadeUp = 27;

	List<SuperuserMenuRestriction> _all = new List<SuperuserMenuRestriction>();

	/// <summary>Fills <paramref name="page"/> from the made-up restrictions (made on the first call), newest first.</summary>
	public void Answer( SuperuserMenuPage page )
	{
		if ( _all.Count == 0 ) Make( System.DateTime.UtcNow.Ticks );
		var kind = page.Query.Key;
		var search = page.Query.Search.ToLowerInvariant();
		var matches = new List<SuperuserMenuRestriction>();
		for ( int i = 0; i < _all.Count; i++ )
		{
			var restriction = _all[i];
			if ( kind != "" && restriction.Kind != kind ) continue;
			if ( search != "" && !restriction.Name.ToLowerInvariant().Contains( search ) && !restriction.SteamId.Contains( search ) ) continue;
			matches.Add( restriction );
		}

		page.Items.Clear();
		var first = page.Query.Page * SuperuserMenuPage.PageSize;
		for ( int i = first; i < matches.Count && i < first + SuperuserMenuPage.PageSize; i++ ) page.Items.Add( matches[i] );
		page.Count = matches.Count;
		page.Pages = Math.Max( 1, (matches.Count + SuperuserMenuPage.PageSize - 1) / SuperuserMenuPage.PageSize );
		page.State = "ok";
		page.Problem = "";
	}

	void Make( long now )
	{
		var names = new List<string> { "Moe", "Barney", "Snake", "Jimbo", "Kearney", "Dolph", "Nelson", "Otto", "Cletus" };
		var reasons = new List<string> { "cheating", "prop spam", "mic spam", "ban evasion", "harassment" };
		for ( int i = 0; i < MadeUp; i++ )
		{
			var restriction = new SuperuserMenuRestriction();
			restriction.Id = "fake-" + i;
			restriction.Kind = i % 3 == 0 ? "gag" : "ban";
			restriction.SteamId = (76561198000000200L + i).ToString();
			restriction.Name = names[i % names.Count] + (i < names.Count ? "" : " " + (i / names.Count + 1));
			restriction.Reason = reasons[i % reasons.Count];
			restriction.ActorSteamId = i % 4 == 0 ? "" : "76561198000000103";
			restriction.ActorName = i % 4 == 0 ? "Server" : "Edna";
			restriction.CreatedTicks = now - (i * 37 + 5) * TicksPerMinute;
			restriction.ExpiresTicks = i % 5 == 0 ? 0 : now + (i * 61 + 30) * TicksPerMinute;
			_all.Add( restriction );
		}
	}
}
