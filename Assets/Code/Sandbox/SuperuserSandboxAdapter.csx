/// <summary>
/// Superuser in Sandbox: Sandbox's admins are owners. Lives on Superuser's object, so it exists on every machine.
/// </summary>
public sealed class SuperuserSandboxAdapter : SuperuserGameAdapter
{
	public override bool IsGameAdmin( Connection connection ) => Permissions.Has( connection, Permissions.Admin );
}
