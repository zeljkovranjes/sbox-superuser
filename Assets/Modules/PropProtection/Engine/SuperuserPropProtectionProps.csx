/// <summary>
/// The host's record of every owned object (and of unowned props while they matter for prop kills): who owns it, the
/// damage shield, and the pass-through tag. The shield keeps a prop's health at 0, which Sandbox's props take as
/// unbreakable (no damage, fire or explosion). Opened (an allowed player aims at it or hits it) it holds its real
/// health plus <see cref="Buffer"/>, so no single hit breaks it: each frame an allowed player's damage is taken off the
/// real health (breaking it at 0) and anyone else's is put back.
/// </summary>
public sealed class SuperuserPropProtectionProps
{
	public const int MaximumProps = 8192;
	const int InspectionsPerFrame = 64;
	const int MaximumOpen = 256;
	const float OpenSeconds = 3f;

	/// <summary>Health an open prop holds on top of its real health: above the inspector's Break (999999).</summary>
	const float Buffer = 1000000f;

	/// <summary>
	/// The only tag Sandbox's collision rules (ProjectSettings/Collision.config) set to ignore players and nothing else
	/// ("camera_entity" vs "player": Ignore), so a tagged prop passes through players and still hits the world and props.
	/// </summary>
	public const string PassTag = "camera_entity";

	Dictionary<Guid, SuperuserPropProtectionProp> _byId = new Dictionary<Guid, SuperuserPropProtectionProp>();
	List<SuperuserPropProtectionProp> _all = new List<SuperuserPropProtectionProp>();
	List<SuperuserPropProtectionProp> _open = new List<SuperuserPropProtectionProp>();
	int _cursor;

	public int Count => _all.Count;

	public SuperuserPropProtectionProp Get( GameObject root ) => root is not null && _byId.ContainsKey( root.Id ) ? _byId[root.Id] : null;

	/// <summary>The record of a root, made when there is room; null when full.</summary>
	public SuperuserPropProtectionProp Ensure( GameObject root )
	{
		var record = Get( root );
		if ( record is not null || _all.Count >= MaximumProps ) return record;
		record = new SuperuserPropProtectionProp( root );
		record.Body = root.Components.Get<Prop>();
		_byId[root.Id] = record;
		_all.Add( record );
		return record;
	}

	/// <summary>A copy of the records of one owner's objects that still exist.</summary>
	public List<SuperuserPropProtectionProp> OwnedBy( string owner )
	{
		var owned = new List<SuperuserPropProtectionProp>();
		foreach ( var record in _all )
			if ( record.Owner == owner && record.Root.IsValid() ) owned.Add( record );
		return owned;
	}

	/// <summary>Every owner with an object still in the world.</summary>
	public void Owners( HashSet<string> into )
	{
		into.Clear();
		foreach ( var record in _all )
			if ( record.IsOwned && record.Root.IsValid() ) into.Add( record.Owner );
	}

	public int CountOwnedBy( string owner )
	{
		var count = 0;
		foreach ( var record in _all )
			if ( record.Owner == owner && record.Root.IsValid() ) count++;
		return count;
	}

	/// <summary>Destroys an owner's objects (on the host, so every machine loses them) and forgets them; how many went.</summary>
	public int Destroy( string owner )
	{
		var count = 0;
		for ( var i = _all.Count - 1; i >= 0; i-- )
		{
			var record = _all[i];
			if ( record.Owner != owner ) continue;
			if ( record.Root.IsValid() )
			{
				record.Root.Destroy();
				count++;
			}

			Forget( i );
		}

		return count;
	}

	/// <summary>Takes an owner's name off their objects (their shields too), so anyone may touch them; how many there were.</summary>
	public int Disown( string owner )
	{
		var count = 0;
		foreach ( var record in _all )
		{
			if ( record.Owner != owner ) continue;
			Unshield( record );
			record.Owner = "";
			record.OwnerName = "";
			if ( record.Root.IsValid() ) count++;
		}

		return count;
	}

	/// <summary>Forgets records whose object is gone.</summary>
	public void Prune()
	{
		for ( var i = _all.Count - 1; i >= 0; i-- )
		{
			if ( !_all[i].Root.IsValid() ) Forget( i );
		}
	}

	void Forget( int index )
	{
		var record = _all[index];
		_byId.Remove( record.Id );
		Close( record );
		_all.RemoveAt( index );
		if ( _cursor >= _all.Count ) _cursor = 0;
	}

	/// <summary>Gives every shield back its health and takes off our tags (the module stopping).</summary>
	public void ReleaseAll()
	{
		foreach ( var record in _all )
		{
			Unshield( record );
			record.Ghost = false;
			record.Held = false;
			record.DroppedAt = -1000f;
			SetPass( record, false );
		}

		_open.Clear();
	}

	// ---- Shield

	/// <summary>Shields an owned prop (once), keeping its real health; a duplicated or saved shielded prop gets its model's health.</summary>
	public void Shield( SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( record.Shielded || !record.IsOwned || !body.IsValid() ) return;
		var health = body.Health > 0f ? body.Health : ModelHealth( body );
		if ( health <= 0f ) return;
		record.RealHealth = health;
		record.Shielded = true;
		record.IsOpen = false;
		body.Health = 0f;
	}

	public void Unshield( SuperuserPropProtectionProp record )
	{
		if ( !record.Shielded ) return;
		record.Shielded = false;
		Close( record );
		var body = record.Body;
		if ( body.IsValid() ) body.Health = record.RealHealth;
	}

	public void UnshieldAll()
	{
		foreach ( var record in _all ) Unshield( record );
		_open.Clear();
	}

	/// <summary>One frame of the shield: every open prop, and the next few closed ones in turn.</summary>
	public void StepShields( SuperuserPropProtectionState state )
	{
		for ( var i = _open.Count - 1; i >= 0; i-- ) FollowOpen( state, _open[i] );
		var count = Math.Min( InspectionsPerFrame, _all.Count );
		for ( var i = 0; i < count; i++ )
		{
			if ( _cursor >= _all.Count ) _cursor = 0;
			var record = _all[_cursor];
			_cursor++;
			if ( !record.Shielded ) Shield( record );
			else if ( !record.IsOpen ) InspectClosed( state, record );
		}
	}

	// A closed shield only notices hits by their attacker (Sandbox sets it even when the prop takes no damage): an
	// allowed one opens it (that hit itself is lost: StepAims opens it before an aimed shot, not before splash or a throw)
	void InspectClosed( SuperuserPropProtectionState state, SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !body.IsValid() ) return;
		var attacker = body.LastAttacker;
		if ( attacker is null ) return;
		body.LastAttacker = null;
		if ( state.MayDamage( attacker, record ) ) Open( record );
	}

	/// <summary>Opens a shielded prop for a few seconds (longer while it is opened again): see the class summary.</summary>
	public void Open( SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !record.Shielded || !body.IsValid() ) return;
		record.OpenUntil = RealTime.Now + OpenSeconds;
		if ( record.IsOpen || _open.Count >= MaximumOpen ) return;
		body.LastAttacker = null;
		body.Health = record.RealHealth + Buffer;
		record.LastHealth = body.Health;
		if ( !record.FireAllowed ) record.Burning = body.IsOnFire;
		record.IsOpen = true;
		_open.Add( record );
	}

	// While open: an allowed hit (or a fire one lit) comes off the real health, anyone else's is put back
	void FollowOpen( SuperuserPropProtectionState state, SuperuserPropProtectionProp record )
	{
		var body = record.Body;
		if ( !body.IsValid() || !record.Shielded )
		{
			Close( record );
			return;
		}

		var attacker = body.LastAttacker;
		body.LastAttacker = null;
		var allowed = attacker is null ? record.FireAllowed : state.MayDamage( attacker, record );
		var hurt = false;
		if ( body.IsOnFire && !record.Burning ) Ignited( record, allowed );
		else if ( body.Health < record.LastHealth )
		{
			if ( !allowed ) body.Health = record.LastHealth;
			else
			{
				hurt = true;
				record.RealHealth -= record.LastHealth - body.Health;
				if ( record.RealHealth <= 0f )
				{
					Break( record, attacker );
					return;
				}
			}
		}

		record.LastHealth = body.Health;
		if ( hurt || (allowed && attacker is not null) ) record.OpenUntil = RealTime.Now + OpenSeconds;
		if ( RealTime.Now < record.OpenUntil ) return;
		body.Health = 0f;
		Close( record );
	}

	// Sandbox set it on fire (its health becomes its model's, about): lit by someone allowed it burns down as usual;
	// lit by anyone else it burns harmlessly
	static void Ignited( SuperuserPropProtectionProp record, bool allowed )
	{
		var body = record.Body;
		record.Burning = true;
		record.FireAllowed = allowed;
		if ( allowed && body.Health > 0f ) record.RealHealth = body.Health;
		body.Health = record.RealHealth + Buffer;
	}

	// An allowed player's damage used up the real health: it breaks as it would have (gibs, explosion)
	void Break( SuperuserPropProtectionProp record, GameObject attacker )
	{
		var body = record.Body;
		Close( record );
		body.Health = 0f;
		var damage = new DamageInfo();
		damage.Attacker = attacker;
		body.Kill( damage );
	}

	// Off the open list (found by id: script objects can't be compared)
	void Close( SuperuserPropProtectionProp record )
	{
		if ( !record.IsOpen ) return;
		record.IsOpen = false;
		for ( var i = _open.Count - 1; i >= 0; i-- )
		{
			if ( _open[i].Id != record.Id ) continue;
			_open.RemoveAt( i );
			return;
		}
	}

	static float ModelHealth( Prop body )
	{
		var model = body.Model;
		return model is null ? 0f : model.Data.Health;
	}

	// ---- Passing through players

	/// <summary>Adds or takes away the pass-through tag; only a tag we added is ever taken away.</summary>
	public static void SetPass( SuperuserPropProtectionProp record, bool pass )
	{
		var root = record.Root;
		if ( !root.IsValid() ) return;
		if ( pass && !record.TagAdded && !root.Tags.Has( PassTag ) )
		{
			root.Tags.Add( PassTag );
			record.TagAdded = true;
		}
		else if ( !pass && record.TagAdded )
		{
			root.Tags.Remove( PassTag );
			record.TagAdded = false;
		}
		else return;

		if ( root.Network.Active ) root.Network.Refresh();
	}

	/// <summary>"root id&gt;owner" of the objects of these owners that still exist, at most <c>maximum</c>.</summary>
	public void Departed( HashSet<string> owners, List<string> into, int maximum )
	{
		into.Clear();
		if ( owners.Count == 0 ) return;
		foreach ( var record in _all )
		{
			if ( into.Count >= maximum ) return;
			if ( record.IsOwned && owners.Contains( record.Owner ) && record.Root.IsValid() ) into.Add( record.Id + ">" + record.Owner );
		}
	}

	/// <summary>Records that need their pass-through looked at (ghosts, held and recently dropped props).</summary>
	public void Passing( List<SuperuserPropProtectionProp> into )
	{
		into.Clear();
		foreach ( var record in _all )
			if ( record.TagAdded || record.Ghost || record.Held ) into.Add( record );
	}
}
