/// <summary>
/// The selected restriction under the Bans table: the player (avatar, name, Steam ID), what it is, who issued it and
/// when it ends, its whole reason, and the actions: an optional reason for lifting, Lift (its /command in the tooltip
/// only) and Open player. Hidden while nothing is selected. Made once; showing another restriction sets texts only.
/// </summary>
public sealed class SuperuserBansDetail : Sandbox.UI.Panel
{
	SuperuserAvatar _avatar;
	Sandbox.UI.Label _name;
	Sandbox.UI.Label _steamId;
	Sandbox.UI.Label _facts;
	Sandbox.UI.Label _reason;
	SuperuserTextField _why;
	SuperuserButton _lift;
	SuperuserMenuRestriction _shown;
	bool _lifting;
	string _refusal = "";

	/// <summary>Told the lift reason typed ("" for none) when Lift is pressed or Enter typed in the reason.</summary>
	public System.Action<string> Lift { get; set; }

	/// <summary>Told when Open player is pressed.</summary>
	public System.Action Open { get; set; }

	public SuperuserBansDetail()
	{
		AddClass( "bans-detail" );
		AddClass( "hidden" );
		var top = AddChild<Sandbox.UI.Panel>( "bans-detail-top" );
		var who = top.AddChild<Sandbox.UI.Panel>( "bans-detail-who" );
		_avatar = who.AddChild( new SuperuserAvatar() );
		var names = who.AddChild<Sandbox.UI.Panel>( "bans-detail-names" );
		_name = SuperuserText.Clip( names.AddChild( new Sandbox.UI.Label( "" ) ) );
		_name.AddClass( "bans-detail-name" );
		_steamId = names.AddChild( new Sandbox.UI.Label( "" ) );
		_steamId.AddClass( "bans-detail-id" );
		var actions = top.AddChild<Sandbox.UI.Panel>( "bans-detail-actions" );
		_why = actions.AddChild( new SuperuserTextField() );
		_why.AddClass( "superuser-field" );
		_why.AddClass( "bans-detail-why" );
		_why.Placeholder = "Reason (optional)";
		System.Func<string, bool> keys = Typed;
		_why.Keys = keys;
		System.Action lift = Pressed;
		_lift = actions.AddChild( new SuperuserButton( "Lift ban", "secondary", lift ) );
		System.Action open = () =>
		{
			var told = Open;
			if ( told is not null ) told();
		};
		actions.AddChild( new SuperuserButton( "Open player", "ghost", open ) );
		_facts = SuperuserText.Clip( AddChild( new Sandbox.UI.Label( "" ) ) );
		_facts.AddClass( "bans-detail-facts" );
		_reason = SuperuserText.Clamp( AddChild( new Sandbox.UI.Label( "" ) ), 2, 18f );
		_reason.AddClass( "bans-detail-reason" );
	}

	bool Typed( string key )
	{
		if ( key != "enter" ) return false;
		Pressed();
		return true;
	}

	void Pressed()
	{
		if ( _shown is null || _lifting || _refusal != "" ) return;
		var told = Lift;
		var reason = _why.Text ?? "";
		_why.Text = "";
		if ( told is not null ) told( reason );
	}

	public void ShowNone()
	{
		_shown = null;
		AddClass( "hidden" );
	}

	/// <summary>Shows <paramref name="restriction"/>; <paramref name="lifting"/> while its lift waits for the host; <paramref name="refusal"/> why it can't be lifted ("" when it can).</summary>
	public void ShowRestriction( SuperuserMenuRestriction restriction, bool lifting, string refusal )
	{
		var other = _shown is null || _shown.Id != restriction.Id;
		_shown = restriction;
		_lifting = lifting;
		_refusal = refusal ?? "";
		RemoveClass( "hidden" );
		if ( other ) _why.Text = "";
		_avatar.Show( restriction.SteamId );
		_name.Text = restriction.Name != "" ? restriction.Name : "Unknown player";
		_steamId.Text = restriction.SteamId;
		_reason.Text = restriction.Reason;
		var ban = restriction.Kind == "ban";
		_lift.Text = lifting ? "Lifting…" : ban ? "Lift ban" : "Ungag";
		_lift.SetEnabled( !lifting && _refusal == "", lifting ? "Waiting for the server" : _refusal );
		if ( !lifting && _refusal == "" ) _lift.Tooltip = "/" + SuperuserBansLines.Lift( restriction, "" );
		_why.SetClass( "hidden", _refusal != "" );
		ShowTime( System.DateTime.UtcNow.Ticks );
	}

	/// <summary>Brings "ends in" up to <paramref name="nowTicks"/>.</summary>
	public void ShowTime( long nowTicks )
	{
		if ( _shown is null ) return;
		var by = _shown.ActorName != "" ? _shown.ActorName : "Server";
		var what = (_shown.Kind == "ban" ? "Banned by " : "Gagged by ") + by + " " + SuperuserMenuTime.Ago( _shown.CreatedTicks );
		var ends = _shown.ExpiresTicks == 0 ? "Permanent."
			: "Ends in " + SuperuserLogsTime.Left( SuperuserLogsTime.SecondsUntil( _shown.ExpiresTicks, nowTicks ) ) + ", " + SuperuserLogsTime.Exact( _shown.ExpiresTicks ) + ".";
		var text = what + ". " + ends;
		if ( _facts.Text != text ) _facts.Text = text;
	}
}
