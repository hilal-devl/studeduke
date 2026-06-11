using Godot;

/// <summary>
/// UIHelper — Static helpers for building consistent UI elements.
/// StudyDuck design tokens: cozy, rounded, soft colors.
/// </summary>
public static class UIHelper
{
    // ── Color Palette ─────────────────────────────────────
    public static readonly Color Primary     = new("#6C63FF");
    public static readonly Color PrimaryDark = new("#4F46E5");
    public static readonly Color Accent      = new("#FFD166");
    public static readonly Color Success     = new("#06D6A0");
    public static readonly Color Danger      = new("#EF476F");
    public static readonly Color Background  = new("#F8F7FF");
    public static readonly Color CardBg      = new("#FFFFFF");
    public static readonly Color TextPrimary = new("#1A1A2E");
    public static readonly Color TextMuted   = new("#6B7280");
    public static readonly Color DuckYellow  = new("#FFD166");
    public static readonly Color XpBlue      = new("#60A5FA");

    // ── Card StyleBox ─────────────────────────────────────
    public static StyleBoxFlat CardStyle(Color? bg = null, int radius = 16)
    {
        var s = new StyleBoxFlat();
        s.BgColor = bg ?? CardBg;
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight =
        s.CornerRadiusBottomLeft = s.CornerRadiusBottomRight = radius;
        s.ContentMarginLeft = s.ContentMarginRight = 16;
        s.ContentMarginTop  = s.ContentMarginBottom = 14;
        s.ShadowColor = new Color(0, 0, 0, 0.08f);
        s.ShadowSize  = 4;
        s.ShadowOffset = new Vector2(0, 2);
        return s;
    }

    // ── Button StyleBox ───────────────────────────────────
    public static StyleBoxFlat ButtonStyle(Color? bg = null, int radius = 12)
    {
        var s = new StyleBoxFlat();
        s.BgColor = bg ?? Primary;
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight =
        s.CornerRadiusBottomLeft = s.CornerRadiusBottomRight = radius;
        s.ContentMarginLeft = s.ContentMarginRight = 20;
        s.ContentMarginTop  = s.ContentMarginBottom = 12;
        return s;
    }

    // ── Input StyleBox ────────────────────────────────────
    public static StyleBoxFlat InputStyle(bool focused = false)
    {
        var s = new StyleBoxFlat();
        s.BgColor = new Color(1, 1, 1);
        s.BorderColor = focused ? Primary : new Color("#E5E7EB");
        s.BorderWidthBottom = s.BorderWidthTop = s.BorderWidthLeft = s.BorderWidthRight = 2;
        s.CornerRadiusTopLeft = s.CornerRadiusTopRight =
        s.CornerRadiusBottomLeft = s.CornerRadiusBottomRight = 10;
        s.ContentMarginLeft = s.ContentMarginRight = 14;
        s.ContentMarginTop  = s.ContentMarginBottom = 10;
        return s;
    }

    // ── Progress Bar ──────────────────────────────────────
    public static ProgressBar MakeProgressBar(Color fill, Color bg, float value = 0f, float max = 100f)
    {
        var bar = new ProgressBar();
        bar.MinValue = 0; bar.MaxValue = max; bar.Value = value;
        bar.ShowPercentage = false;
        bar.CustomMinimumSize = new Vector2(0, 10);

        var fillStyle = new StyleBoxFlat();
        fillStyle.BgColor = fill;
        fillStyle.CornerRadiusTopLeft = fillStyle.CornerRadiusTopRight =
        fillStyle.CornerRadiusBottomLeft = fillStyle.CornerRadiusBottomRight = 5;
        bar.AddThemeStyleboxOverride("fill", fillStyle);

        var bgStyle = new StyleBoxFlat();
        bgStyle.BgColor = bg;
        bgStyle.CornerRadiusTopLeft = bgStyle.CornerRadiusTopRight =
        bgStyle.CornerRadiusBottomLeft = bgStyle.CornerRadiusBottomRight = 5;
        bar.AddThemeStyleboxOverride("background", bgStyle);

        return bar;
    }

    // ── Label helpers ─────────────────────────────────────
    public static Label MakeLabel(string text, int fontSize = 14, Color? color = null, bool bold = false)
    {
        var lbl = new Label();
        lbl.Text = text;
        lbl.AddThemeFontSizeOverride("font_size", fontSize);
        lbl.AddThemeColorOverride("font_color", color ?? TextPrimary);
        lbl.AutowrapMode = TextServer.AutowrapMode.Word;
        return lbl;
    }

    // ── Styled button ─────────────────────────────────────
    public static Button MakeButton(string text, Color? bg = null, int fontSize = 15)
    {
        var btn = new Button();
        btn.Text = text;
        btn.AddThemeFontSizeOverride("font_size", fontSize);
        btn.AddThemeColorOverride("font_color", Colors.White);
        btn.AddThemeStyleboxOverride("normal",   ButtonStyle(bg));
        btn.AddThemeStyleboxOverride("hover",    ButtonStyle((bg ?? Primary).Lightened(0.1f)));
        btn.AddThemeStyleboxOverride("pressed",  ButtonStyle((bg ?? Primary).Darkened(0.1f)));
        btn.AddThemeStyleboxOverride("focus",    ButtonStyle(bg));
        return btn;
    }

    // ── Separator ─────────────────────────────────────────
    public static HSeparator MakeSeparator(Color? color = null)
    {
        var sep = new HSeparator();
        var style = new StyleBoxLine();
        style.Color = color ?? new Color("#E5E7EB");
        style.Thickness = 1;
        sep.AddThemeStyleboxOverride("separator", style);
        return sep;
    }

    // ── Stat card (icon + value + label) ──────────────────
    public static Panel MakeStatCard(string icon, string value, string label, Color? accent = null)
    {
        var card = new Panel();
        card.CustomMinimumSize = new Vector2(90, 80);
        card.AddThemeStyleboxOverride("panel", CardStyle(accent?.Lightened(0.85f) ?? new Color("#F3F4FF")));

        var vbox = new VBoxContainer();
        vbox.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        vbox.Alignment = BoxContainer.AlignmentMode.Center;
        card.AddChild(vbox);

        var iconLbl = MakeLabel(icon, 22); iconLbl.HorizontalAlignment = HorizontalAlignment.Center;
        var valLbl  = MakeLabel(value, 18, accent ?? Primary, true); valLbl.HorizontalAlignment = HorizontalAlignment.Center;
        var nameLbl = MakeLabel(label, 11, TextMuted); nameLbl.HorizontalAlignment = HorizontalAlignment.Center;

        vbox.AddChild(iconLbl);
        vbox.AddChild(valLbl);
        vbox.AddChild(nameLbl);
        return card;
    }
}
