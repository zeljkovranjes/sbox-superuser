/// <summary>Small pieces the Ranks tabs share: a toolbar's search well and the length choices for ranks and limits.</summary>
public static class SuperuserRanksUi
{
	/// <summary>A search well (icon and field) in <paramref name="parent"/>; returns the field. Its owner reads <c>Text</c> each frame.</summary>
	public static SuperuserTextField Search( Sandbox.UI.Panel parent, string placeholder )
	{
		var well = parent.AddChild<Sandbox.UI.Panel>( "superuser-search-field" );
		well.AddClass( "ranks-search" );
		SuperuserIcons.Add( well, "search" );
		var field = well.AddChild( new SuperuserTextField() );
		field.AddClass( "superuser-search" );
		field.Placeholder = placeholder;
		field.MaxLength = 64;
		return field;
	}

	/// <summary>The lengths offered for a temporary rank (command form, then words); "" is permanent.</summary>
	public static void AddLengths( SuperuserSegmented lengths )
	{
		lengths.Add( "", "Permanent", "", "Until someone takes it away." );
		lengths.Add( "1h", "1 h", "", "Ends on its own after an hour." );
		lengths.Add( "1d", "1 day", "", "Ends on its own after a day." );
		lengths.Add( "7d", "7 days", "", "Ends on its own after a week." );
		lengths.Add( "30d", "30 days", "", "Ends on its own after 30 days." );
	}

	/// <summary>The longest ban or gag a rank may give: the dropdown's choices ("" is no limit).</summary>
	public static void AddLimits( SuperuserDropdown limits )
	{
		limits.Add( "", "No limit" );
		limits.Add( "30m", "30 min" );
		limits.Add( "1h", "1 h" );
		limits.Add( "2h", "2 h" );
		limits.Add( "1d", "1 day" );
		limits.Add( "3d", "3 days" );
		limits.Add( "1w", "7 days" );
		limits.Add( "30d", "30 days" );
	}

	/// <summary>A length in words: "for 7 days", "" for permanent.</summary>
	public static string ForWords( string length )
	{
		var duration = SuperuserDuration.Parse( length ?? "" );
		if ( duration is null || duration.IsPermanent ) return "";
		var seconds = duration.Seconds;
		if ( seconds % SuperuserDuration.Day == 0 ) return " for " + Count( seconds / SuperuserDuration.Day, "day" );
		if ( seconds % SuperuserDuration.Hour == 0 ) return " for " + Count( seconds / SuperuserDuration.Hour, "hour" );
		return " for " + Count( Math.Max( 1L, seconds / SuperuserDuration.Minute ), "minute" );
	}

	static string Count( long amount, string unit ) => amount + " " + unit + (amount == 1 ? "" : "s");
}
