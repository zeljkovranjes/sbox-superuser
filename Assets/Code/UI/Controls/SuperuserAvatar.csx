/// <summary>
/// A player's Steam avatar: a small square (20px; class <c>large</c>: 64px) drawn from <c>avatar:&lt;steamid&gt;</c>,
/// the source Sandbox's scoreboard uses, on a neutral well that shows while it loads or when there is no player.
/// Pooled owners hand it a Steam id each refresh; the image is set only when the id changes, so nothing reloads.
/// </summary>
public sealed class SuperuserAvatar : Sandbox.UI.Panel
{
	string _steamId = "";

	/// <summary>The Steam id it shows ("" for none).</summary>
	public string SteamId => _steamId;

	public SuperuserAvatar()
	{
		AddClass( "superuser-avatar" );
	}

	/// <summary>Shows <paramref name="steamId"/>'s avatar ("" or null: the placeholder only).</summary>
	public void Show( string steamId )
	{
		steamId = steamId ?? "";
		if ( steamId == _steamId ) return;
		_steamId = steamId;
		if ( steamId == "" ) Style.BackgroundImage = null;
		else Style.SetBackgroundImage( "avatar:" + steamId );
	}
}
