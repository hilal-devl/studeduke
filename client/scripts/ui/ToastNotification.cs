using Godot;

/// <summary>
/// ToastNotification — Animated slide-in/out toast messages.
/// Usage: ToastNotification.Show(GetTree(), "Session complete! 🦆", ToastType.Success);
/// </summary>
public partial class ToastNotification : CanvasLayer
{
    public enum ToastType { Info, Success, Error, LevelUp }

    private Panel _panel;
    private Label _label;
    private Tween _tween;

    private static readonly Color[] _colors =
    {
        new Color("#3B82F6"),   // Info   — blue
        new Color("#22C55E"),   // Success — green
        new Color("#EF4444"),   // Error  — red
        new Color("#F59E0B"),   // LevelUp — gold
    };

    public static void Show(SceneTree tree, string message, ToastType type = ToastType.Info, float duration = 2.5f)
    {
        var toast = new ToastNotification();
        toast.Layer = 200;
        tree.Root.AddChild(toast);
        toast._Build(message, type, duration);
    }

    private void _Build(string message, ToastType type, float duration)
    {
        _panel = new Panel();
        _panel.CustomMinimumSize = new Vector2(300, 56);

        var style = new StyleBoxFlat();
        style.BgColor = _colors[(int)type];
        style.CornerRadiusTopLeft = style.CornerRadiusTopRight =
        style.CornerRadiusBottomLeft = style.CornerRadiusBottomRight = 12;
        style.ContentMarginLeft = style.ContentMarginRight = 16;
        style.ContentMarginTop = style.ContentMarginBottom = 8;
        _panel.AddThemeStyleboxOverride("panel", style);

        // Anchor top-center
        _panel.SetAnchorsPreset(Control.LayoutPreset.TopWide);
        _panel.OffsetTop    = -80;
        _panel.OffsetBottom = -24;
        _panel.OffsetLeft   = 45;
        _panel.OffsetRight  = -45;
        AddChild(_panel);

        _label = new Label();
        _label.Text = message;
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        _label.VerticalAlignment   = VerticalAlignment.Center;
        _label.AddThemeColorOverride("font_color", Colors.White);
        _label.AddThemeFontSizeOverride("font_size", 15);
        _label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _panel.AddChild(_label);

        // Slide in
        _tween = CreateTween();
        _tween.TweenProperty(_panel, "offset_top", 12f, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _tween.TweenProperty(_panel, "offset_bottom", 68f, 0.3f).SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        _tween.TweenInterval(duration);
        // Slide out
        _tween.TweenProperty(_panel, "offset_top", -80f, 0.25f).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In);
        _tween.TweenCallback(Callable.From(QueueFree));
    }
}
