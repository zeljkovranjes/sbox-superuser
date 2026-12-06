/// <summary>
/// A bounded set of identifiers in the order they were seen: adding past the cap drops the oldest. Empty values and
/// values longer than <see cref="SuperuserEvasionProfile.MaximumIdentifierLength"/> are ignored; lookups don't allocate.
/// </summary>
public sealed class SuperuserEvasionSeen
{
	int _capacity;
	List<string> _order = new List<string>();
	HashSet<string> _values = new HashSet<string>();

	public SuperuserEvasionSeen( int capacity )
	{
		if ( capacity < 1 ) throw new Exception( "A seen list holds at least one value." );
		_capacity = capacity;
	}

	public int Count => _order.Count;

	public void Add( string value )
	{
		if ( string.IsNullOrEmpty( value ) || value.Length > SuperuserEvasionProfile.MaximumIdentifierLength || _values.Contains( value ) ) return;
		if ( _order.Count >= _capacity )
		{
			_values.Remove( _order[0] );
			_order.RemoveAt( 0 );
		}

		_order.Add( value );
		_values.Add( value );
	}

	public bool Has( string value ) => !string.IsNullOrEmpty( value ) && _values.Contains( value );

	/// <summary>Oldest first (a copy, for saving).</summary>
	public List<string> Values() => _order.ToList();
}
