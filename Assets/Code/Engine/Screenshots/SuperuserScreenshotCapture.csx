/// <summary>
/// A player's machine answering the host's screenshot request, a step a frame: a command list on the scene's camera
/// grabs the rendered frame after post-processing (the game's own image: no UI, nothing drawn outside the game);
/// the next frame it is read back, scaled down to fit <see cref="SuperuserScreenshotLimits.MaximumWidth"/> ×
/// <see cref="SuperuserScreenshotLimits.MaximumHeight"/>, encoded as JPEG and cut into parts, sent one a frame with
/// the request's nonce. When it can't, it says so (a part count of 0) so the host doesn't wait for nothing.
/// </summary>
public sealed class SuperuserScreenshotCapture
{
	const string Token = "SuperuserScreenshotFrame";
	const int MostWaitFrames = 30;
	const int MaximumNonce = 64;
	// Late in the stage, so anything else drawn after post-processing is in the grab
	const int Order = 100000;

	string _nonce = "";
	Sandbox.Rendering.CommandList _list;
	CameraComponent _camera;
	int _frames;
	List<string> _parts;
	int _sent;
	string _details = "";

	/// <summary>Whether a request is being answered (another waits for the host to ask again).</summary>
	public bool Busy => _nonce != "";

	/// <summary>The host asks: starts grabbing. A request while one is answered is ignored (the host times it out).</summary>
	public void Begin( SuperuserHost host, string nonce )
	{
		if ( Busy || string.IsNullOrEmpty( nonce ) || nonce.Length > MaximumNonce ) return;
		_nonce = nonce;
		_frames = 0;
		_parts = null;
		_sent = 0;
		var camera = host.Scene.Camera;
		if ( camera is null || !camera.IsValid() )
		{
			Fail( host, "there is no camera to capture" );
			return;
		}

		try
		{
			_list = new Sandbox.Rendering.CommandList( "Superuser screenshot" );
			_list.Attributes.GrabFrameTexture( Token );
			camera.AddCommandList( _list, Sandbox.Rendering.Stage.AfterPostProcess, Order );
			_camera = camera;
		}
		catch ( Exception e )
		{
			Fail( host, "the frame couldn't be grabbed (" + e.Message + ")" );
		}
	}

	public void Update( SuperuserHost host )
	{
		if ( !Busy ) return;
		if ( _parts is not null )
		{
			Send( host );
			return;
		}

		if ( _list is null ) return;
		_frames++;
		// The grab runs while the frame renders: read it back from the next frame on
		if ( _frames < 2 ) return;
		var target = _list.Attributes.GetRenderTarget( Token );
		var texture = target is null ? null : target.ColorTarget;
		if ( texture is null && _frames < MostWaitFrames ) return;
		Detach();
		if ( texture is null )
		{
			Fail( host, "the frame couldn't be grabbed" );
			return;
		}

		Encode( host, texture );
	}

	void Encode( SuperuserHost host, Texture texture )
	{
		Bitmap frame = null;
		Bitmap scaled = null;
		try
		{
			var started = DateTime.UtcNow.Ticks;
			frame = texture.GetBitmap( 0 );
			if ( frame is null ) throw new Exception( "the frame couldn't be read back" );
			var read = DateTime.UtcNow.Ticks;
			var scale = Math.Min( 1.0, Math.Min( (double)SuperuserScreenshotLimits.MaximumWidth / frame.Width, (double)SuperuserScreenshotLimits.MaximumHeight / frame.Height ) );
			var width = Math.Max( 1, (int)Math.Round( frame.Width * scale ) );
			var height = Math.Max( 1, (int)Math.Round( frame.Height * scale ) );
			scaled = width == frame.Width && height == frame.Height ? null : frame.Resize( width, height, true );
			var jpeg = (scaled ?? frame).ToJpg( SuperuserScreenshotLimits.Quality );
			var text = SuperuserScreenshotImage.Text( jpeg );
			var done = DateTime.UtcNow.Ticks;
			_parts = SuperuserScreenshotParts.Split( text );
			if ( _parts.Count == 0 ) throw new Exception( $"the image came to {text.Length} characters (at most {SuperuserScreenshotLimits.MaximumCharacters})" );
			_details = Details( width, height, (read - started) / 10000, (done - read) / 10000 );
		}
		catch ( Exception e )
		{
			Fail( host, e.Message );
		}
		finally
		{
			if ( scaled is not null ) scaled.Dispose();
			if ( frame is not null ) frame.Dispose();
		}
	}

	static string Details( int width, int height, long captureMs, long encodeMs )
	{
		var json = new JsonObject();
		json["width"] = JsonValue.Create( width );
		json["height"] = JsonValue.Create( height );
		json["captureMs"] = JsonValue.Create( captureMs );
		json["encodeMs"] = JsonValue.Create( encodeMs );
		return json.ToJsonString();
	}

	// One part a frame, so no single frame carries the whole image
	void Send( SuperuserHost host )
	{
		host.ScreenshotPart( _nonce, _sent, _parts.Count, _parts[_sent], _sent == 0 ? _details : "" );
		_sent++;
		if ( _sent >= _parts.Count ) Reset();
	}

	void Fail( SuperuserHost host, string why )
	{
		Detach();
		host.ScreenshotPart( _nonce, 0, 0, "", why ?? "" );
		Reset();
	}

	void Detach()
	{
		if ( _camera is not null && _camera.IsValid() && _list is not null ) _camera.RemoveCommandList( _list );
		_camera = null;
		_list = null;
	}

	void Reset()
	{
		_nonce = "";
		_parts = null;
		_details = "";
		_sent = 0;
	}

	/// <summary>The machine stops answering (Superuser's object is going away).</summary>
	public void Stop()
	{
		Detach();
		Reset();
	}
}
