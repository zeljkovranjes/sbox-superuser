/// <summary>
/// Applies the movement settings to the local player's controller, on their own machine (the one that moves them). The
/// game's own values are remembered per controller (a respawn makes a new one) and come back when a setting returns to
/// 0 or the module stops. Reads the host's text again only when it changes; otherwise a few comparisons a frame.
/// </summary>
public sealed class SuperuserGameplayMover
{
	PlayerController _controller;
	float[] _original = new float[SuperuserGameplayMovement.Values];
	int[] _values = new int[SuperuserGameplayMovement.Values];
	string _text;
	string _localId;

	/// <summary>The host: one player's movement settings, as published (speeds in units, times in milliseconds).</summary>
	public static void Values( Connection player, int[] values )
	{
		values[SuperuserGameplayMovement.Walk] = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.WalkSpeed, player, 2000 );
		values[SuperuserGameplayMovement.Run] = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.RunSpeed, player, 4000 );
		values[SuperuserGameplayMovement.Crouch] = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.CrouchSpeed, player, 2000 );
		values[SuperuserGameplayMovement.Jump] = SuperuserGameplaySettings.Whole( SuperuserGameplaySettings.JumpSpeed, player, 3000 );
		values[SuperuserGameplayMovement.Acceleration] = Milliseconds( SuperuserGameplaySettings.Acceleration, player );
		values[SuperuserGameplayMovement.Deceleration] = Milliseconds( SuperuserGameplaySettings.Deceleration, player );
	}

	static int Milliseconds( string key, Connection player ) => (int)Math.Clamp( Math.Round( (double)SuperuserGameplaySettings.Number( key, player ) * 1000.0 ), 0.0, 5000.0 );

	/// <summary>Every frame on every machine: the local player's controller follows their entry in <c>text</c>.</summary>
	public void Apply( string text )
	{
		var player = Player.FindLocalPlayer();
		var controller = player is null || !player.IsValid() ? null : player.Controller;
		if ( controller is null || !controller.IsValid() ) return;
		if ( controller != _controller )
		{
			_controller = controller;
			Remember( controller );
			_text = null;
		}

		if ( text != _text )
		{
			_text = text;
			_localId = SuperuserHostState.PlayerId( Connection.Local );
			SuperuserGameplayMovement.Find( text, _localId, _values );
		}

		Set( controller );
	}

	/// <summary>Puts the game's own values back on the controller this machine changed.</summary>
	public void Restore()
	{
		if ( _controller is null || !_controller.IsValid() ) return;
		for ( var i = 0; i < _values.Length; i++ ) _values[i] = 0;
		Set( _controller );
	}

	void Remember( PlayerController controller )
	{
		_original[SuperuserGameplayMovement.Walk] = controller.WalkSpeed;
		_original[SuperuserGameplayMovement.Run] = controller.RunSpeed;
		_original[SuperuserGameplayMovement.Crouch] = controller.DuckedSpeed;
		_original[SuperuserGameplayMovement.Jump] = controller.JumpSpeed;
		_original[SuperuserGameplayMovement.Acceleration] = controller.AccelerationTime;
		_original[SuperuserGameplayMovement.Deceleration] = controller.DeaccelerationTime;
	}

	void Set( PlayerController controller )
	{
		var walk = Pick( SuperuserGameplayMovement.Walk, 1f );
		if ( controller.WalkSpeed != walk ) controller.WalkSpeed = walk;
		var run = Pick( SuperuserGameplayMovement.Run, 1f );
		if ( controller.RunSpeed != run ) controller.RunSpeed = run;
		var crouch = Pick( SuperuserGameplayMovement.Crouch, 1f );
		if ( controller.DuckedSpeed != crouch ) controller.DuckedSpeed = crouch;
		var jump = Pick( SuperuserGameplayMovement.Jump, 1f );
		if ( controller.JumpSpeed != jump ) controller.JumpSpeed = jump;
		var accelerate = Pick( SuperuserGameplayMovement.Acceleration, 0.001f );
		if ( controller.AccelerationTime != accelerate ) controller.AccelerationTime = accelerate;
		var decelerate = Pick( SuperuserGameplayMovement.Deceleration, 0.001f );
		if ( controller.DeaccelerationTime != decelerate ) controller.DeaccelerationTime = decelerate;
	}

	float Pick( int index, float unit ) => _values[index] > 0 ? _values[index] * unit : _original[index];
}
