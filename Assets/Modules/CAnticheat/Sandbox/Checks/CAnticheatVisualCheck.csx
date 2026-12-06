/// <summary>
/// Visual tampering: goes over what players spawned and built, and their own objects, a few at a time, for components
/// put on by hand that change what everyone sees (an outline that shows through walls, a light, sky, fog,
/// post-processing or a camera added to a prop after it was spawned). Blocking removes them; the flag names the owner.
/// </summary>
public sealed class CAnticheatVisualCheck : CAnticheatSandboxSpawnCheck
{
	const int MostRoots = 4096;
	const int MostLooked = 512;
	const int RootsPerTick = 4;
	const double OwnedSeconds = 2;

	List<GameObject> _roots = new List<GameObject>();
	List<Connection> _owners = new List<Connection>();
	HashSet<string> _known = new HashSet<string>();
	List<Component> _found = new List<Component>();
	HashSet<string> _kinds = new HashSet<string>();
	int _cursor;
	double _ownedAt = -100;

	public override string Id() => "visual";
	public override string Title() => "Visual tampering";
	public override string Description() => "Components added to players' things after the fact that change what everyone sees: outlines through walls, lights, sky, fog, post-processing, cameras.";
	public override string Blind() => "What a player's own machine draws only for them (fullbright, wallhacks), the game's own lamp, fog and camera entities (allowed), and changes inside a prefab's own objects.";
	public override string DefaultAction() => "block";

	public override void Define()
	{
		Setting( "kinds", "list", "Kinds looked for", "Kinds of components that may not be added by hand: outline, lights, sky, fog, postprocess, cameras.", 0, 0, "", CAnticheatVisuals.Kinds, "", false );
	}

	public override void Spawned( Global.ISpawnEvents.PostSpawnData e )
	{
		if ( e.Player is null ) return;
		for ( int i = 0; i < e.Objects.Count && i < MostLooked; i++ ) Track( e.Objects[i], e.Player );
	}

	public override void Made( Connection player, List<GameObject> objects )
	{
		for ( int i = 0; i < objects.Count && i < MostLooked; i++ ) Track( objects[i], player );
	}

	void Track( GameObject root, Connection owner )
	{
		if ( root is null || !root.IsValid() || _roots.Count >= MostRoots ) return;
		root = root.Root;
		if ( !_known.Add( root.Id.ToString() ) ) return;
		_roots.Add( root );
		_owners.Add( owner );
	}

	public override void Scan( int budget )
	{
		var now = RealTime.Now;
		if ( now - _ownedAt >= OwnedSeconds )
		{
			_ownedAt = now;
			Owned();
		}

		if ( _roots.Count == 0 ) return;
		Kinds();
		for ( int n = 0; n < RootsPerTick && _roots.Count > 0; n++ )
		{
			_cursor = (_cursor + 1) % _roots.Count;
			var root = _roots[_cursor];
			if ( root is null || !root.IsValid() )
			{
				Drop( _cursor );
				continue;
			}

			Look( root, _owners[_cursor] );
		}
	}

	// Players' own objects (their bodies, what their machine made on the network)
	void Owned()
	{
		foreach ( var root in Game.ActiveScene.Children )
		{
			if ( _roots.Count >= MostRoots ) return;
			var owner = root.Network.Owner;
			if ( owner is not null && !owner.IsHost ) Track( root, owner );
		}
	}

	void Look( GameObject root, Connection owner )
	{
		if ( owner is null || !Watching( owner ) ) return;
		CAnticheatVisuals.Find( root, _kinds, true, MostLooked, _found );
		if ( _found.Count == 0 ) return;
		var kinds = CAnticheatVisuals.Names( _found );
		var facts = new CAnticheatFacts().Text( "object", root.Name ).Text( "kinds", kinds ).Add( "components", _found.Count ).Text( "first on", _found[0].GameObject.Name );
		if ( !FlagWith( owner, $"{root.Name} has {kinds} added by hand ({_found.Count} components)", facts.Json() ) ) return;
		for ( int i = 0; i < _found.Count; i++ )
			if ( _found[i].IsValid() ) _found[i].Destroy();
	}

	void Drop( int index )
	{
		var root = _roots[index];
		if ( root is not null ) _known.Remove( root.Id.ToString() );
		_roots.RemoveAt( index );
		_owners.RemoveAt( index );
		if ( _cursor >= _roots.Count ) _cursor = 0;
	}

	void Kinds()
	{
		_kinds.Clear();
		var parts = Text( "kinds" ).Split( ',' );
		for ( int i = 0; i < parts.Length && i < 16; i++ )
		{
			var kind = parts[i].Trim().ToLowerInvariant();
			if ( kind != "" ) _kinds.Add( kind );
		}
	}

	public override void OnLeave( Connection player )
	{
		for ( int i = _owners.Count - 1; i >= 0; i-- )
		{
			if ( _owners[i] is null || _owners[i].Id.ToString() != player.Id.ToString() ) continue;
			var root = _roots[i];
			if ( root is not null ) _known.Remove( root.Id.ToString() );
			_roots.RemoveAt( i );
			_owners.RemoveAt( i );
		}

		_cursor = 0;
	}
}
