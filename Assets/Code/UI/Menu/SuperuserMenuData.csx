/// <summary>
/// What the admin menu shows and asks on this machine: the client side of the host's data. The menu uses the loaded
/// subclass with the highest <see cref="Priority"/> (<see cref="SuperuserMenuFakeData"/> while the host side is being
/// built; the host-backed provider outranks it once it lands, with no change to any screen).
/// Reads are cheap and allocate nothing: a provider keeps its lists and changes them when news comes from the host;
/// <see cref="Version"/> goes up whenever anything changed, so screens rebuild only then. Lists are the provider's
/// own: read them, never change them. A request (<see cref="Run"/>) returns at once; its outcome comes later
/// (<see cref="Result"/>). This base class is the empty provider: nobody is an admin, nothing is listed.
/// </summary>
public class SuperuserMenuData
{
	List<SuperuserMenuPlayer> _noPlayers = new List<SuperuserMenuPlayer>();
	List<SuperuserMenuProblem> _noProblems = new List<SuperuserMenuProblem>();
	List<SuperuserMenuActivity> _noActivity = new List<SuperuserMenuActivity>();
	List<SuperuserCommandDescriptor> _noCommands = new List<SuperuserCommandDescriptor>();
	List<SuperuserMenuSetting> _noSettings = new List<SuperuserMenuSetting>();
	List<SuperuserMenuModule> _noModules = new List<SuperuserMenuModule>();
	SuperuserMenuServer _noServer = new SuperuserMenuServer();

	/// <summary>Which provider the menu uses: the highest wins; 0 is never used.</summary>
	public virtual int Priority() => 0;

	/// <summary>Once a frame while the menu exists (open, or pinned windows shown): take in news from the host.</summary>
	public virtual void Update()
	{
	}

	/// <summary>Goes up whenever anything a screen shows changed.</summary>
	public virtual int Version() => 0;

	/// <summary>Whether this player holds any admin permission: only then is the menu built at all.</summary>
	public virtual bool IsAdmin() => false;

	/// <summary>Whether this player holds the exact permission key (<c>admin.bans.edit</c>).</summary>
	public virtual bool Has( string permission ) => false;

	/// <summary>The server as a whole: name, map, players, uptime.</summary>
	public virtual SuperuserMenuServer Server() => _noServer;

	/// <summary>The players online, in join order.</summary>
	public virtual List<SuperuserMenuPlayer> Players() => _noPlayers;

	/// <summary>What needs an admin now (Home shows these first), worst first.</summary>
	public virtual List<SuperuserMenuProblem> Problems() => _noProblems;

	/// <summary>The latest staff actions and server events, newest first (at most 50).</summary>
	public virtual List<SuperuserMenuActivity> Activity() => _noActivity;

	/// <summary>The commands this player may run (the host sends each player only theirs).</summary>
	public virtual List<SuperuserCommandDescriptor> Commands() => _noCommands;

	/// <summary>The settings this player may see, for the palette and the Settings section.</summary>
	public virtual List<SuperuserMenuSetting> Settings() => _noSettings;

	/// <summary>The modules installed on the server (a running module's section is in the rail).</summary>
	public virtual List<SuperuserMenuModule> Modules() => _noModules;

	/// <summary>Asks the host to run <paramref name="commandLine"/> ("kick Ralph afk"); returns the request's id (0: refused here, nothing sent).</summary>
	public virtual int Run( string commandLine ) => 0;

	/// <summary>Where request <paramref name="request"/> stands; null for an unknown id.</summary>
	public virtual SuperuserMenuResult Result( int request ) => null;
}
