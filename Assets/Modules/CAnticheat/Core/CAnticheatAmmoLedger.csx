/// <summary>
/// One gun's shots against the rounds its magazine gave up, as the host counts them. The shooter's machine takes a
/// round out of the magazine (the host keeps the count) and then sends the shot, so every shot comes with a round. A
/// magazine that grows (a reload, a pickup) starts the count again. A balance below minus the slack is shots without
/// rounds: a game that doesn't spend its ammo, or fires an empty gun.
/// </summary>
public sealed class CAnticheatAmmoLedger
{
	// Rounds out ahead of their shots that are carried over (the host may see two rounds go before either shot)
	const int MostCredit = 2;

	/// <summary>The magazine when last looked at (-1 before the first look).</summary>
	public int Clip { get; private set; } = -1;

	/// <summary>Rounds given up minus shots since the magazine last grew (credit capped).</summary>
	public int Balance { get; private set; }

	/// <summary>Shots since the magazine last grew.</summary>
	public int Shots { get; private set; }

	/// <summary>Rounds the magazine gave up since it last grew.</summary>
	public int Spent { get; private set; }

	/// <summary>The magazine as the host holds it now; true when it grew (or was seen for the first time) and the count started again.</summary>
	public bool Seen( int clip )
	{
		if ( clip < 0 ) return false;
		if ( Clip < 0 || clip > Clip )
		{
			Clip = clip;
			Balance = 0;
			Shots = 0;
			Spent = 0;
			return true;
		}

		if ( clip == Clip ) return false;
		var given = Clip - clip;
		Spent += given;
		Balance = Math.Min( Balance + given, MostCredit );
		Clip = clip;
		return false;
	}

	/// <summary>One shot heard (after <see cref="Seen"/> with the magazine at that moment).</summary>
	public void Shot()
	{
		Shots++;
		Balance--;
	}

	/// <summary>More shots than rounds by over <paramref name="slack"/>.</summary>
	public bool Owes( int slack ) => Balance < -slack;
}
