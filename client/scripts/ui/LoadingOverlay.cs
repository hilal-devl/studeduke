using Godot;

/// <summary>
/// LoadingOverlay — Full-screen semi-transparent loading spinner.
/// Add to any scene via: var overlay = LoadingOverlay.Create(); AddChild(overlay);
/// </summary>
public partial class LoadingOverlay : CanvasLayer
{
    private Panel _bg;
    private Label _label;
    private AnimationPlayer _anim;

    public static LoadingOverlay Create(string message = "Loading...")
    {
        var overlay = new LoadingOverlay();
        overlay.Layer = 100;

        // Background
        var bg = new Panel();
        bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var style = new StyleBoxFlat();
        style.BgColor = new Color(0, 0, 0, 0.6f);
        bg.AddThemeStyleboxOverride("panel", style);
        overlay.AddChild(bg);

        // Spinner container
        var vbox = new VBoxContainer();
        vbox.SetAnchorsPreset(Control.LayoutPreset.Center);
        vbox.CustomMinimumSize = new Vector2(200, 100);
        vbox.Position = new Vector2(-100, -50);
        vbox.Alignment = BoxContainer.AlignmentMode.Center;
        bg.AddChild(vbox);

        // Duck emoji spinner (fallback for no asset)
        var spinner = new Label();
        spinner.Text = "🦆";
        spinner.HorizontalAlignment = HorizontalAlignment.Center;
        spinner.AddThemeFontSizeOverride("font_size", 48);
        vbox.AddChild(spinner);

        // Animate spinner rotation
        var timer = new Timer(); timer.WaitTime = 0.1f; timer.Autostart = true;
        float rot = 0f;
        timer.Timeout += () => { rot += 0.2f; spinner.Rotation = Mathf.Sin(rot) * 0.3f; };
        overlay.AddChild(timer);

        // Label
        var lbl = new Label();
        lbl.Text = message;
        lbl.HorizontalAlignment = HorizontalAlignment.Center;
        lbl.AddThemeFontSizeOverride("font_size", 16);
        lbl.AddThemeColorOverride("font_color", Colors.White);
        vbox.AddChild(lbl);

        overlay._label = lbl;
        return overlay;
    }

    public void SetMessage(string msg)
    {
        if (_label != null) _label.Text = msg;
    }

    public void Hide() => QueueFree();
}
