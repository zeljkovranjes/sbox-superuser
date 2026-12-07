/// <summary>
/// One setting as a property row, the same everywhere (Settings, a module's page): a toggle for "bool", a slider for
/// "number" (sent once it settles), a stepper for "integer", a dropdown for "choice", a list editor for "list" (each
/// add or remove sends), a field for "text" (Enter sends). A change runs
/// <c>set &lt;key&gt; &lt;value&gt;</c> on the host with the menu's feedback and an Undo back to the old value; a refused
/// change puts the control back. <see cref="Show"/> takes a new value from the host without sending anything.
/// </summary>
public sealed class SuperuserMenuSettingRow : Sandbox.UI.Panel
{
	const float SettleSeconds = 0.5f;

	SuperuserMenuSetting _setting;
	SuperuserPropertyRow _row;
	SuperuserTextField _field;
	SuperuserStepper _stepper;
	SuperuserListEditor _list;
	string _hostValue = "";
	string _sent = "";
	string _waiting = "";
	float _changedAt = -1f;
	int _request;
	bool _hostUpdated;

	/// <summary>Adds <paramref name="setting"/>'s row to <paramref name="section"/> and returns it.</summary>
	public static SuperuserPropertyRow Make( SuperuserMenuSetting setting, SuperuserPropertySection section )
	{
		var title = setting.Title != "" ? SuperuserLocale.Text( setting.Title ) : setting.Key;
		var description = setting.Description != "" ? SuperuserLocale.Text( setting.Description ) : "";
		var row = section.Add( new SuperuserPropertyRow( title, "setting-" + setting.Kind ) );
		row.SetTip( description + (description != "" ? "\n" : "") + "/set " + setting.Key + " <value>" );
		var keeper = new SuperuserMenuSettingRow( setting, row );
		row.AddControl( keeper );
		return row;
	}

	SuperuserMenuSettingRow( SuperuserMenuSetting setting, SuperuserPropertyRow row )
	{
		_setting = setting;
		_row = row;
		_hostValue = setting.Value ?? "";
		_sent = _hostValue;
		_waiting = _hostValue;
		AddClass( "setting-keeper" );
		var kind = setting.Kind ?? "text";
		if ( kind == "bool" ) MakeToggle();
		else if ( kind == "number" ) MakeSlider();
		else if ( kind == "integer" ) MakeStepper();
		else if ( kind == "choice" ) MakeDropdown();
		else if ( kind == "list" ) MakeList();
		else MakeField();
	}

	void MakeToggle()
	{
		var toggle = _row.AddToggle();
		toggle.Default = IsTrue( _setting.Default );
		toggle.Set( IsTrue( _setting.Value ), false );
		System.Action<bool> changed = on => { Want( on ? "true" : "false", true ); };
		toggle.Changed = changed;
	}

	void MakeSlider()
	{
		var slider = _row.AddSlider();
		slider.Min = _setting.Min;
		slider.Max = _setting.Max;
		var whole = IsWhole( _setting.Min ) && IsWhole( _setting.Max ) && IsWhole( Number( _setting.Value ) );
		slider.Decimals = whole ? 0 : 2;
		slider.Step = whole ? 1f : 0f;
		slider.Default = Number( _setting.Default );
		slider.Set( Number( _setting.Value ), false );
		System.Action<float> changed = value => { Want( Text( value, whole ), false ); };
		slider.Changed = changed;
	}

	void MakeDropdown()
	{
		var dropdown = _row.AddDropdown();
		var choices = _setting.Choices;
		for ( int i = 0; choices is not null && i < choices.Count && i < 256; i++ ) dropdown.Add( choices[i], choices[i] );
		dropdown.Default = _setting.Default ?? "";
		dropdown.Set( _setting.Value ?? "", false );
		System.Action<string> changed = value => { Want( value, true ); };
		dropdown.Changed = changed;
	}

	void MakeStepper()
	{
		_stepper = AddChild( new SuperuserStepper() );
		_stepper.Min = Whole( _setting.Min );
		_stepper.Max = Whole( _setting.Max );
		_stepper.Default = Whole( Number( _setting.Default ) );
		_stepper.Set( Whole( Number( _setting.Value ) ), false );
		System.Action<long> changed = value => { Want( value.ToString(), true ); };
		_stepper.Changed = changed;
		System.Func<bool> off = () => _stepper.Value != _stepper.Default;
		_row.ChangedWhen = off;
		System.Action reset = () => { _stepper.Set( _stepper.Default, true ); };
		_row.ResetWith = reset;
	}

	void MakeList()
	{
		AddClass( "with-list" );
		_list = AddChild( new SuperuserListEditor( SuperuserLocale.Text( "Add an item, then Enter" ) ) );
		_list.Default = _setting.Default ?? "";
		_list.Set( _setting.Value ?? "", false );
		System.Action<string> changed = value => { Want( value, true ); };
		_list.Changed = changed;
		System.Func<bool> off = () => _list.Value != _list.Default;
		_row.ChangedWhen = off;
		System.Action reset = () => { _list.Set( _list.Default, true ); };
		_row.ResetWith = reset;
	}

	void MakeField()
	{
		_field = AddChild( new SuperuserTextField() );
		_field.AddClass( "superuser-field" );
		_field.AddClass( "setting-field" );
		_field.Text = _setting.Value ?? "";
		_field.MaxLength = 256;
		System.Func<string, bool> keys = button =>
		{
			if ( button != "enter" ) return false;
			Want( (_field.Text ?? "").Trim(), true );
			return true;
		};
		_field.Keys = keys;
	}

	// A new value from the admin: sent now, or once a slider settles
	void Want( string value, bool now )
	{
		_waiting = value;
		_changedAt = now ? 0f : RealTime.Now;
		if ( now ) Send();
	}

	public override void Tick()
	{
		base.Tick();
		if ( _changedAt > 0f && !Dragging() && RealTime.Now - _changedAt >= SettleSeconds ) Send();
		if ( _request != 0 ) Follow();
	}

	bool Dragging() => _row.Slider is not null && _row.Slider.IsDragging;

	bool Busy() => _changedAt > 0f || _request != 0 || Dragging();

	void Send()
	{
		_changedAt = -1f;
		var value = _waiting;
		if ( value == _sent ) return;
		var old = _sent;
		_hostUpdated = false;
		var key = SuperuserMenuLines.Clean( _setting.Key );
		// The host's answer and Undo as they are: it offers none where the change can't be undone (lower audit retention)
		_request = SuperuserMenuSections.Change( this, "set " + key + " " + SuperuserMenuLines.Clean( value ), "", "" );
		if ( _request != 0 ) _sent = value;
		else Apply( old );
	}

	// The host's answer: refused, the control goes back to the value the host has
	void Follow()
	{
		var result = SuperuserMenuSections.Data( this ).Result( _request );
		if ( result is not null && result.State == "pending" ) return;
		_request = 0;
		if ( result is null || result.State != "ok" )
		{
			_hostUpdated = false;
			Apply( _hostValue );
			return;
		}
		if ( _hostUpdated && !Busy() )
		{
			_hostUpdated = false;
			Apply( _hostValue );
		}
	}

	/// <summary>Shows <paramref name="value"/> (from the host) without sending it.</summary>
	public void Show( string value )
	{
		value = value ?? "";
		if ( value == _hostValue ) return;
		_hostValue = value;
		if ( Busy() )
		{
			_hostUpdated = true;
			return;
		}
		Apply( value );
	}

	void Apply( string value )
	{
		_sent = value;
		_waiting = value;
		_changedAt = -1f;
		if ( _row.Toggle is not null ) _row.Toggle.Set( IsTrue( value ), false );
		else if ( _row.Slider is not null ) _row.Slider.Set( Number( value ), false );
		else if ( _row.Dropdown is not null ) _row.Dropdown.Set( value, false );
		else if ( _stepper is not null ) _stepper.Set( Whole( Number( value ) ), false );
		else if ( _list is not null ) _list.Set( value, false );
		else if ( _field is not null && !_field.HasFocus ) _field.Text = value;
	}

	static bool IsTrue( string value ) => value == "true" || value == "1" || value == "True";

	static string Label( string value ) => value == "true" ? "on" : value == "false" ? "off" : value;

	static long Whole( float value ) => (long)MathF.Round( value );

	static bool IsWhole( float value ) => MathF.Abs( value - MathF.Round( value ) ) < 0.0001f;

	// Numbers travel as text written with a point; parsed by hand (CultureInfo is out of reach)
	static float Number( string text )
	{
		text = (text ?? "").Trim();
		var negative = text.StartsWith( "-" );
		if ( negative ) text = text.Substring( 1 );
		var whole = 0.0;
		var fraction = 0.0;
		var scale = 1.0;
		var point = false;
		for ( int i = 0; i < text.Length && i < 32; i++ )
		{
			var c = text[i];
			if ( c == '.' && !point ) { point = true; continue; }
			if ( c < '0' || c > '9' ) break;
			if ( point )
			{
				scale *= 10.0;
				fraction += (c - '0') / scale;
			}
			else whole = whole * 10.0 + (c - '0');
		}
		var value = (float)(whole + fraction);
		return negative ? -value : value;
	}

	static string Text( float value, bool whole )
	{
		if ( whole ) return ((int)MathF.Round( value )).ToString();
		var hundredths = (int)MathF.Round( MathF.Abs( value ) * 100f );
		var sign = value < 0f && hundredths != 0 ? "-" : "";
		var cents = hundredths % 100;
		return sign + (hundredths / 100) + "." + (cents < 10 ? "0" : "") + cents;
	}
}
