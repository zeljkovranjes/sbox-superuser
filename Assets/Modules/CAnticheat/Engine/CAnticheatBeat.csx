/// <summary>
/// CAnticheat's part on players' machines: an object the host spawns while the heartbeat or camera check runs. The
/// host sends a player's machine a challenge (<see cref="Ask"/>, only to that player); the machine answers at once
/// from the network callback (no frame of its own needed, so a stalled or unfocused game still answers when it
/// catches up) with where its camera's view is and a proof binding both (<see cref="CAnticheatProof"/>). The host
/// keeps the answers for the checks to judge (<see cref="Take"/>) and each player's last reported view
/// (<see cref="View"/>). A modified game can answer with anything; what it can't do is skip answering unseen.
/// </summary>
public sealed class CAnticheatBeat : Component
{
	public const int MostQueued = 512;
	const int MostViews = 256;

	// Host only: answers not yet judged, oldest first, and each connection's last reported view
	List<Connection> _from = new List<Connection>();
	List<string> _nonces = new List<string>();
	List<string> _proofs = new List<string>();
	List<Vector3> _views = new List<Vector3>();
	List<double> _at = new List<double>();
	Dictionary<Guid, Vector3> _lastView = new Dictionary<Guid, Vector3>();
	Dictionary<Guid, double> _lastViewAt = new Dictionary<Guid, double>();

	/// <summary>Answers the host received and dropped because the queue was full (none in normal play).</summary>
	public int Dropped { get; private set; }

	/// <summary>A challenge for this machine (only the player it is sent to receives it): answered at once.</summary>
	[Rpc.Broadcast( NetFlags.HostOnly | NetFlags.Reliable )]
	public void Ask( string nonce )
	{
		if ( Networking.IsHost || (Rpc.Caller is not null && !Rpc.Caller.IsHost) ) return;
		if ( nonce is null || nonce.Length > CAnticheatBeatBook.MostNonce ) return;
		var camera = Scene.Camera;
		var view = camera is null ? Vector3.Zero : camera.WorldPosition;
		Answer( nonce, CAnticheatProof.Of( nonce, view.x, view.y, view.z ), view );
	}

	/// <summary>A machine's answer, kept on the host for the checks (any caller's: judging it is the heartbeat check's job).</summary>
	[Rpc.Host( NetFlags.Reliable )]
	public void Answer( string nonce, string proof, Vector3 view )
	{
		var caller = Rpc.Caller;
		if ( !Networking.IsHost || caller is null || caller.IsHost ) return;
		if ( !float.IsFinite( view.x ) || !float.IsFinite( view.y ) || !float.IsFinite( view.z ) ) return;
		if ( _nonces.Count >= MostQueued )
		{
			Dropped++;
			return;
		}

		var now = (double)RealTime.Now;
		_from.Add( caller );
		_nonces.Add( Cut( nonce, CAnticheatBeatBook.MostNonce + 1 ) );
		_proofs.Add( Cut( proof, CAnticheatProof.Length + 1 ) );
		_views.Add( view );
		_at.Add( now );
		if ( !_lastView.ContainsKey( caller.Id ) && _lastView.Count >= MostViews ) return;
		_lastView[caller.Id] = view;
		_lastViewAt[caller.Id] = now;
	}

	/// <summary>The host: sends <paramref name="player"/>'s machine a challenge.</summary>
	public void SendAsk( Connection player, string nonce )
	{
		if ( player is null || nonce is null ) return;
		using ( Rpc.FilterInclude( player ) )
		{
			Ask( nonce );
		}
	}

	/// <summary>Answers waiting to be judged.</summary>
	public int Waiting => _nonces.Count;

	public Connection From( int index ) => _from[index];
	public string Nonce( int index ) => _nonces[index];
	public string Proof( int index ) => _proofs[index];
	public Vector3 Reported( int index ) => _views[index];
	public double At( int index ) => _at[index];

	/// <summary>Forgets the first <paramref name="count"/> answers (the heartbeat check judged them).</summary>
	public void Take( int count )
	{
		count = Math.Min( count, _nonces.Count );
		if ( count <= 0 ) return;
		_from.RemoveRange( 0, count );
		_nonces.RemoveRange( 0, count );
		_proofs.RemoveRange( 0, count );
		_views.RemoveRange( 0, count );
		_at.RemoveRange( 0, count );
	}

	/// <summary>Whether a view from <paramref name="player"/> came at or after <paramref name="since"/> (RealTime).</summary>
	public bool HasView( Connection player, double since ) => player is not null && _lastViewAt.ContainsKey( player.Id ) && _lastViewAt[player.Id] >= since;

	/// <summary>The player's last reported view (zero before one).</summary>
	public Vector3 View( Connection player ) => player is not null && _lastView.ContainsKey( player.Id ) ? _lastView[player.Id] : Vector3.Zero;

	/// <summary>When the player's last view came (RealTime; -1 before one).</summary>
	public double ViewAt( Connection player ) => player is not null && _lastViewAt.ContainsKey( player.Id ) ? _lastViewAt[player.Id] : -1;

	public void Forget( Connection player )
	{
		if ( player is null ) return;
		_lastView.Remove( player.Id );
		_lastViewAt.Remove( player.Id );
	}

	static string Cut( string text, int most )
	{
		text = text ?? "";
		return text.Length > most ? text.Substring( 0, most ) : text;
	}

	/// <summary>The object in the scene (not one being destroyed), or null.</summary>
	public static CAnticheatBeat Find( Scene scene )
	{
		if ( scene is null ) return null;
		foreach ( var beat in scene.GetAllComponents<CAnticheatBeat>() )
			if ( !beat.GameObject.IsDestroyed ) return beat;
		return null;
	}

	/// <summary>The host: the object, made and networked when it isn't there yet.</summary>
	public static CAnticheatBeat Ensure( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null || scene is null || !Networking.IsActive ) return existing;
		var holder = scene.CreateObject( true );
		holder.Name = "CAnticheat client";
		holder.Flags = holder.Flags | GameObjectFlags.NotSaved;
		Superuser.Own( holder );
		var beat = holder.Components.Create<CAnticheatBeat>();
		holder.NetworkSpawn( true, null );
		return beat;
	}

	/// <summary>The host: removes the object (CAnticheat stopped).</summary>
	public static void Remove( Scene scene )
	{
		var existing = Find( scene );
		if ( existing is not null ) existing.GameObject.Destroy();
	}
}
