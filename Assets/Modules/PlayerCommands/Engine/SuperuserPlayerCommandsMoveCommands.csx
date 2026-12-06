/// <summary>
/// Commands that hold or move players: freeze, jail, bring, goto, send, teleport, return, unstuck, spectate. Every
/// teleport remembers where the player was, so /return (and Undo) puts them back.
/// </summary>
public static class SuperuserPlayerCommandsMoveCommands
{
	public static void Run( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, string command )
	{
		switch ( command )
		{
			case "goto": Goto( net, world, caller ); return;
			case "send": Send( net, world, caller ); return;
			case "unspectate": Unspectate( net, world, caller ); return;
		}

		var target = SuperuserPlayerCommandsAsk.Target( "target", caller );
		if ( target is null ) return;
		var id = SuperuserPlayerCommandsBodies.Id( target );
		var undoTarget = SuperuserPlayerCommandsAsk.UndoTarget( target, caller );
		switch ( command )
		{
			case "unfreeze": Unfreeze( world, target, id ); return;
			case "unjail": Unjail( net, world, target, id ); return;
			case "spectate": Spectate( net, world, caller, target, id ); return;
			case "return": Return( net, world, target, id ); return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		if ( body is null ) return;
		switch ( command )
		{
			case "freeze": Freeze( world, target, body, id ); return;
			case "jail": Jail( net, world, target, body, id ); return;
			case "bring": Bring( net, world, caller, target, body, id ); return;
			case "teleport": Look( net, world, caller, target, body, id, undoTarget ); return;
			case "unstuck": Unstuck( net, world, target, body, id, undoTarget ); return;
		}
	}

	static void Freeze( SuperuserPlayerCommandsWorld world, Connection target, Player body, string id )
	{
		var held = world.Hold( id );
		if ( held is null )
		{
			Superuser.Refuse( "failed", $"At most {SuperuserPlayerCommandsWorld.MaximumHeld} players can be held at once." );
			return;
		}

		if ( held.Frozen )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} is already frozen." );
			return;
		}

		held.Frozen = true;
		held.FreezeSpot = held.Jailed ? held.Cell : body.WorldPosition;
		world.HeldChanged( held );
		Superuser.Reply( $"Froze {target.DisplayName}: no moving, shooting or tools until /unfreeze." );
		Superuser.Undo( "unfreeze " + id );
	}

	static void Unfreeze( SuperuserPlayerCommandsWorld world, Connection target, string id )
	{
		var held = world.Held( id );
		if ( held is null || !held.Frozen )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} isn't frozen." );
			return;
		}

		held.Frozen = false;
		world.HeldChanged( held );
		Superuser.Reply( $"{target.DisplayName} can move again." );
		Superuser.Undo( "freeze " + id );
	}

	static void Jail( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, Player body, string id )
	{
		var held = world.Hold( id );
		if ( held is null || held.Jailed )
		{
			Superuser.Refuse( held is null ? "failed" : "nochange", held is null ? $"At most {SuperuserPlayerCommandsWorld.MaximumHeld} players can be held at once." : $"{target.DisplayName} is already jailed." );
			return;
		}

		held.Before = body.WorldPosition;
		held.Cell = body.WorldPosition;
		held.Cage = SuperuserPlayerCommandsCage.Build( net.Scene, held.Cell, target.DisplayName );
		held.Jailed = true;
		if ( held.Frozen ) held.FreezeSpot = held.Cell;
		world.HeldChanged( held );
		net.SendMove( target, held.Cell, 0f, false );
		Superuser.Reply( $"Jailed {target.DisplayName}: they can't leave the cell, shoot, spawn or use tools until /unjail." );
		Superuser.Undo( "unjail " + id );
	}

	static void Unjail( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, string id )
	{
		var held = world.Held( id );
		if ( held is null || !held.Jailed )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} isn't jailed." );
			return;
		}

		if ( held.Cage.IsValid() ) held.Cage.Destroy();
		held.Cage = null;
		held.Jailed = false;
		if ( held.Frozen ) held.FreezeSpot = held.Before;
		var before = held.Before;
		world.HeldChanged( held );
		if ( SuperuserPlayerCommandsBodies.Body( target ) is not null ) net.SendMove( target, before, 0f, false );
		Superuser.Reply( $"Freed {target.DisplayName} and put them back where they were." );
		Superuser.Undo( "jail " + id );
	}

	static void Bring( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, Connection target, Player body, string id )
	{
		var admin = SuperuserPlayerCommandsAsk.CallerBody( caller );
		if ( admin is null || Jailed( world, target, id ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( SuperuserPlayerCommandsBodies.InFront( admin ), body.GameObject );
		Move( net, world, target, body, id, spot, SuperuserPlayerCommandsBodies.YawTowards( spot, admin.WorldPosition ) );
		Superuser.Reply( $"Brought {target.DisplayName} to you." );
		Superuser.Undo( "return " + id );
	}

	static void Goto( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller )
	{
		var admin = SuperuserPlayerCommandsAsk.CallerBody( caller );
		if ( admin is null ) return;
		var target = Superuser.ArgConnection( "target" );
		var adminId = SuperuserPlayerCommandsBodies.Id( caller );
		if ( target is null || SuperuserPlayerCommandsBodies.Id( target ) == adminId )
		{
			Superuser.Refuse( target is null ? "notfound" : "invalid", target is null ? "That player isn't online any more." : "You are already there." );
			return;
		}

		var there = SuperuserPlayerCommandsAsk.Body( target );
		if ( there is null || Jailed( world, caller, adminId ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( SuperuserPlayerCommandsBodies.InFront( there ), admin.GameObject );
		Move( net, world, caller, admin, adminId, spot, SuperuserPlayerCommandsBodies.YawTowards( spot, there.WorldPosition ) );
		Superuser.Reply( $"Went to {target.DisplayName}." );
		Superuser.Undo( "return" );
	}

	static void Send( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller )
	{
		var target = Superuser.ArgConnection( "target" );
		var to = Superuser.ArgConnection( "to" );
		if ( target is null || to is null )
		{
			Superuser.Refuse( "notfound", "That player isn't online any more." );
			return;
		}

		var id = SuperuserPlayerCommandsBodies.Id( target );
		if ( id == SuperuserPlayerCommandsBodies.Id( to ) )
		{
			Superuser.Refuse( "invalid", $"{target.DisplayName} is already with themself." );
			return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		var there = body is null ? null : SuperuserPlayerCommandsAsk.Body( to );
		if ( there is null || Jailed( world, target, id ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( SuperuserPlayerCommandsBodies.InFront( there ), body.GameObject );
		Move( net, world, target, body, id, spot, SuperuserPlayerCommandsBodies.YawTowards( spot, there.WorldPosition ) );
		Superuser.Reply( $"Sent {target.DisplayName} to {to.DisplayName}." );
		Superuser.Undo( "return " + id );
	}

	static void Look( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, Connection target, Player body, string id, string undoTarget )
	{
		var admin = SuperuserPlayerCommandsAsk.CallerBody( caller );
		if ( admin is null || Jailed( world, target, id ) ) return;
		var look = SuperuserPlayerCommandsBodies.LookPoint( admin );
		if ( look.Distance( admin.EyeTransform.Position ) < 1f )
		{
			Superuser.Refuse( "invalid", "You aren't looking at anything within reach; look at the ground or a wall where they should go." );
			return;
		}

		var spot = SuperuserPlayerCommandsBodies.ClearSpot( look, body.GameObject );
		Move( net, world, target, body, id, spot, 0f );
		Superuser.Reply( $"Moved {target.DisplayName} to where you are looking." );
		Superuser.Undo( "return" + undoTarget );
	}

	static void Return( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, string id )
	{
		if ( !world.HasReturn( id ) )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} hasn't been teleported, so there is nowhere to return them to." );
			return;
		}

		var body = SuperuserPlayerCommandsAsk.Body( target );
		if ( body is null || Jailed( world, target, id ) ) return;
		var spot = world.TakeReturn( id );
		Place( net, world, target, id, spot, 0f, false );
		Superuser.Reply( $"Returned {target.DisplayName} to where they were." );
	}

	static void Unstuck( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, Player body, string id, string undoTarget )
	{
		if ( SuperuserPlayerCommandsBodies.IsClear( body ) )
		{
			Superuser.Refuse( "nochange", $"{target.DisplayName} isn't stuck: there is room where they stand." );
			return;
		}

		if ( Jailed( world, target, id ) ) return;
		var spot = SuperuserPlayerCommandsBodies.ClearSpot( body.WorldPosition, body.GameObject );
		if ( spot.Distance( body.WorldPosition ) < 1f )
		{
			Superuser.Refuse( "failed", $"There is no free spot near {target.DisplayName}." );
			return;
		}

		var distance = (long)spot.Distance( body.WorldPosition );
		Move( net, world, target, body, id, spot, 0f );
		Superuser.Reply( $"Moved {target.DisplayName} {distance} units to a free spot." );
		Superuser.Undo( "return" + undoTarget );
	}

	static void Spectate( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller, Connection target, string id )
	{
		if ( caller is null )
		{
			Superuser.Refuse( "unsupported", "The server console has no camera; spectate as a player." );
			return;
		}

		var adminId = SuperuserPlayerCommandsBodies.Id( caller );
		world.SetWatching( adminId, id );
		net.SendWatch( caller, id );
		Superuser.Reply( $"Spectating {target.DisplayName}: move the mouse to look around, /unspectate to stop." );
		Superuser.Undo( "unspectate" );
	}

	static void Unspectate( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection caller )
	{
		var adminId = SuperuserPlayerCommandsBodies.Id( caller );
		if ( caller is null || world.Watching( adminId ) == "" )
		{
			Superuser.Refuse( "nochange", "You aren't spectating anyone." );
			return;
		}

		world.SetWatching( adminId, "" );
		net.SendWatch( caller, "" );
		Superuser.Reply( "Stopped spectating." );
	}

	// A teleport: remember where they were, then move them
	static void Move( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, Player body, string id, Vector3 spot, float yaw )
	{
		world.RememberReturn( id, body.WorldPosition );
		Place( net, world, target, id, spot, yaw, true );
	}

	// A frozen player is held at the new spot from now on
	static void Place( SuperuserPlayerCommandsNet net, SuperuserPlayerCommandsWorld world, Connection target, string id, Vector3 spot, float yaw, bool turn )
	{
		var held = world.Held( id );
		if ( held is not null && held.Frozen )
		{
			held.FreezeSpot = spot;
			world.HeldChanged( held );
		}

		net.SendMove( target, spot, yaw, turn );
	}

	static bool Jailed( SuperuserPlayerCommandsWorld world, Connection target, string id )
	{
		if ( !world.IsJailed( id ) ) return false;
		Superuser.Refuse( "conflict", $"{target.DisplayName} is jailed; /unjail them first." );
		return true;
	}
}
