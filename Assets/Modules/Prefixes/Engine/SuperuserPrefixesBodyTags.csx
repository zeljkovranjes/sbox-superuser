/// <summary>
/// The body tags of the other players on this machine's screen (never your own): a local screen panel, never networked,
/// with a pooled <see cref="SuperuserPrefixesBodyTag"/> per player. The players are looked up twice a second; each tag
/// traces for walls every third frame, spread so a few trace per frame.
/// </summary>
public sealed class SuperuserPrefixesBodyTags : PanelComponent
{
	const int MostTags = 64;
	const float PlayersSeconds = 0.5f;
	const int TraceEvery = 3;

	List<SuperuserPrefixesBodyTag> _pool = new List<SuperuserPrefixesBodyTag>();
	List<Player> _players = new List<Player>();
	float _playersAt = -100f;
	int _frame;
	bool _hidden = true;

	public static SuperuserPrefixesBodyTags Create( Scene scene )
	{
		var holder = scene.CreateObject( true );
		holder.Name = "Superuser body tags";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved | GameObjectFlags.NotNetworked | GameObjectFlags.Hidden;
		var screen = holder.Components.Create<ScreenPanel>();
		screen.ZIndex = 50;
		return holder.Components.Create<SuperuserPrefixesBodyTags>();
	}

	protected override void OnTreeFirstBuilt()
	{
		var root = Panel;
		root.Style.Position = PositionMode.Absolute;
		root.Style.Left = Length.Pixels( 0f );
		root.Style.Top = Length.Pixels( 0f );
		root.Style.Width = Length.Percent( 100f );
		root.Style.Height = Length.Percent( 100f );
		root.Style.PointerEvents = PointerEvents.None;
	}

	/// <summary>Once a frame from the view: places every tag, or hides them all when <paramref name="on"/> is false.</summary>
	public void Show( SuperuserPrefixesView view, bool on )
	{
		var root = Panel;
		var camera = Scene.Camera;
		if ( root is null || !on || camera is null )
		{
			if ( !_hidden ) HideFrom( 0 );
			_hidden = true;
			return;
		}

		_hidden = false;
		_frame++;
		var now = RealTime.Now;
		if ( now - _playersAt >= PlayersSeconds )
		{
			_playersAt = now;
			Gather();
		}

		var local = Player.FindLocalPlayer();
		var localObject = local is null || !local.IsValid() ? null : local.GameObject;
		var distance = (float)view.Settings.Distance;
		var scale = root.ScaleFromScreen;
		var shown = 0;
		foreach ( var player in _players )
		{
			if ( shown >= MostTags ) break;
			if ( !player.IsValid() || player.IsLocalPlayer ) continue;
			if ( shown >= _pool.Count ) _pool.Add( root.AddChild( new SuperuserPrefixesBodyTag() ) );
			_pool[shown].Follow( view, player, camera, localObject, distance, (_frame + shown) % TraceEvery == 0, scale );
			shown++;
		}

		HideFrom( shown );
	}

	void Gather()
	{
		_players.Clear();
		foreach ( var player in Scene.GetAllComponents<Player>() )
		{
			if ( _players.Count >= MostTags ) break;
			if ( !player.IsLocalPlayer ) _players.Add( player );
		}
	}

	void HideFrom( int first )
	{
		for ( var i = first; i < _pool.Count; i++ ) _pool[i].Conceal();
	}
}
