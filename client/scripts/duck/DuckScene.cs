using Godot;
using System.Threading.Tasks;

/// <summary>
/// DuckScene — Displays the duck, its evolution progress, stats, and happiness/energy.
/// </summary>
public partial class DuckScene : Control
{
    private Label _duckEmoji, _duckName, _stageLabel, _levelLabel, _xpLabel;
    private ProgressBar _happinessBar, _energyBar, _xpBar;
    private Label _happinessValue, _energyValue;
    private Label _totalHoursLabel, _streakLabel, _sessionsLabel;
    private Panel _evolutionCard;
    private Timer _animTimer;
    private float _animOffset;

    public override void _Ready()
    {
        BuildUI();
        _ = LoadData();
        StartDuckAnimation();

        GameManager.Instance.DuckUpdated += OnDuckUpdated;
        GameManager.Instance.LevelUp     += OnLevelUp;
    }

    public override void _ExitTree()
    {
        GameManager.Instance.DuckUpdated -= OnDuckUpdated;
        GameManager.Instance.LevelUp     -= OnLevelUp;
    }

    public override void _Process(double delta)
    {
        // Gentle floating animation for the duck emoji
        _animOffset += (float)delta * 1.2f;
        if (_duckEmoji != null)
            _duckEmoji.Position = new Vector2(0, Mathf.Sin(_animOffset) * 6f);
    }

    private void BuildUI()
    {
        var root = new Panel();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        var rs = new StyleBoxFlat(); rs.BgColor = new Color("#EDE9FF");
        root.AddThemeStyleboxOverride("panel", rs);
        AddChild(root);

        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        root.AddChild(scroll);

        var vbox = new VBoxContainer();
        vbox.OffsetLeft = 20; vbox.OffsetRight = -20; vbox.OffsetTop = 16;
        vbox.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(vbox);

        // Back button
        var backBtn = UIHelper.MakeButton("← Dashboard", new Color("#F3F4FF"), 14);
        backBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        backBtn.Pressed += () => NavigationManager.Instance.GoTo("dashboard");
        vbox.AddChild(backBtn);

        // ── Duck Display Card ─────────────────────────────
        var duckCard = new Panel();
        duckCard.CustomMinimumSize = new Vector2(0, 260);
        duckCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#FAF5FF"), 20));
        vbox.AddChild(duckCard);

        var duckVbox = new VBoxContainer();
        duckVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        duckVbox.Alignment = BoxContainer.AlignmentMode.Center;
        duckVbox.AddThemeConstantOverride("separation", 8);
        duckCard.AddChild(duckVbox);

        _duckEmoji = new Label(); _duckEmoji.Text = "🐣";
        _duckEmoji.AddThemeFontSizeOverride("font_size", 96);
        _duckEmoji.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_duckEmoji);

        _duckName = UIHelper.MakeLabel("Baby Duck", 24, UIHelper.Primary, true);
        _duckName.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_duckName);

        _stageLabel = UIHelper.MakeLabel("🥚 Hatchling Stage", 14, UIHelper.TextMuted);
        _stageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_stageLabel);

        _levelLabel = UIHelper.MakeLabel("Level 1", 18, UIHelper.Primary);
        _levelLabel.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_levelLabel);

        // XP bar
        _xpLabel = UIHelper.MakeLabel("0 / 500 XP", 12, UIHelper.TextMuted);
        _xpLabel.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_xpLabel);

        _xpBar = UIHelper.MakeProgressBar(UIHelper.XpBlue, new Color("#DBEAFE"), 0, 500);
        _xpBar.CustomMinimumSize = new Vector2(200, 10);
        _xpBar.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        duckVbox.AddChild(_xpBar);

        // ── Happiness & Energy ────────────────────────────
        var statusCard = new Panel();
        statusCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        vbox.AddChild(statusCard);

        var statusVbox = new VBoxContainer();
        statusVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        statusVbox.AddThemeConstantOverride("separation", 12);
        statusCard.AddChild(statusVbox);

        statusVbox.AddChild(UIHelper.MakeLabel("Duck Status", 16, UIHelper.Primary, true));

        statusVbox.AddChild(BuildStatRow("😊 Happiness", ref _happinessBar, ref _happinessValue,
            UIHelper.Success, new Color("#DCFCE7")));
        statusVbox.AddChild(BuildStatRow("⚡ Energy",    ref _energyBar,    ref _energyValue,
            UIHelper.Accent,  new Color("#FEF9C3")));

        // ── Stats Card ────────────────────────────────────
        var statsCard = new Panel();
        statsCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        vbox.AddChild(statsCard);

        var statsVbox = new VBoxContainer();
        statsVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        statsVbox.AddThemeConstantOverride("separation", 10);
        statsCard.AddChild(statsVbox);

        statsVbox.AddChild(UIHelper.MakeLabel("Duck Stats", 16, UIHelper.Primary, true));

        var statsRow = new HBoxContainer();
        statsRow.AddThemeConstantOverride("separation", 10);
        statsVbox.AddChild(statsRow);

        _totalHoursLabel = UIHelper.MakeLabel("0h", 22, UIHelper.Primary, true);
        _streakLabel     = UIHelper.MakeLabel("0",  22, new Color("#F59E0B"), true);
        _sessionsLabel   = UIHelper.MakeLabel("0",  22, UIHelper.Success, true);

        statsRow.AddChild(BuildMiniStat("📚", _totalHoursLabel, "Study Hours"));
        statsRow.AddChild(BuildMiniStat("🔥", _streakLabel,     "Day Streak"));
        statsRow.AddChild(BuildMiniStat("✅", _sessionsLabel,   "Sessions"));

        // ── Evolution Roadmap ─────────────────────────────
        vbox.AddChild(UIHelper.MakeLabel("🗺️ Evolution Path", 16, UIHelper.Primary, true));

        var stages = new (string emoji, string name, string req)[]
        {
            ("🐣", "Baby",      "0–5 hours"),
            ("🐥", "Young",     "5–15 hours"),
            ("🦆", "Teen",      "15–30 hours"),
            ("🦆✨","Adult",    "30–60 hours"),
            ("👑🦆","Legendary","60+ hours"),
        };

        foreach (var (emoji, name, req) in stages)
        {
            var row = new Panel();
            row.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(UIHelper.CardBg, 10));
            row.CustomMinimumSize = new Vector2(0, 52);
            vbox.AddChild(row);

            var hbox = new HBoxContainer();
            hbox.SetAnchorsPreset(LayoutPreset.FullRect);
            hbox.AddThemeConstantOverride("separation", 12);
            row.AddChild(hbox);

            var emojiLbl = new Label(); emojiLbl.Text = emoji;
            emojiLbl.AddThemeFontSizeOverride("font_size", 28);
            hbox.AddChild(emojiLbl);

            var info = new VBoxContainer();
            info.Alignment = BoxContainer.AlignmentMode.Center;
            info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
            info.AddChild(UIHelper.MakeLabel(name, 15, UIHelper.TextPrimary, true));
            info.AddChild(UIHelper.MakeLabel(req,  12, UIHelper.TextMuted));
            hbox.AddChild(info);
        }

        var bottomSpace = new Control(); bottomSpace.CustomMinimumSize = new Vector2(0, 20);
        vbox.AddChild(bottomSpace);
    }

    private Control BuildStatRow(string label, ref ProgressBar bar, ref Label valueLabel, Color fill, Color bg)
    {
        var container = new VBoxContainer();
        container.AddThemeConstantOverride("separation", 4);

        var row = new HBoxContainer();
        row.AddChild(UIHelper.MakeLabel(label, 14, UIHelper.TextPrimary));
        var spacer = new Control(); spacer.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        row.AddChild(spacer);
        valueLabel = UIHelper.MakeLabel("100%", 14, fill, true);
        row.AddChild(valueLabel);
        container.AddChild(row);

        bar = UIHelper.MakeProgressBar(fill, bg, 100, 100);
        bar.CustomMinimumSize = new Vector2(0, 14);
        container.AddChild(bar);
        return container;
    }

    private Control BuildMiniStat(string icon, Label valueLabel, string label)
    {
        var card = new Panel();
        card.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#F9FAFB"), 10));
        card.CustomMinimumSize = new Vector2(0, 70);

        var vbox = new VBoxContainer();
        vbox.SetAnchorsPreset(LayoutPreset.FullRect);
        vbox.Alignment = BoxContainer.AlignmentMode.Center;
        card.AddChild(vbox);

        var iconLbl = new Label(); iconLbl.Text = icon;
        iconLbl.AddThemeFontSizeOverride("font_size", 20);
        iconLbl.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(iconLbl);
        valueLabel.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(valueLabel);
        var lbl = UIHelper.MakeLabel(label, 11, UIHelper.TextMuted);
        lbl.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(lbl);

        return card;
    }

    private async Task LoadData()
    {
        await GameManager.Instance.LoadDashboard();
        RefreshUI();
    }

    private void RefreshUI()
    {
        var duck   = GameManager.Instance.Duck;
        var stats  = GameManager.Instance.StudyStats;
        var streak = GameManager.Instance.Streak;

        _duckEmoji.Text     = StageToEmoji(duck.Stage);
        _duckName.Text      = GameManager.GetStageLabel(duck.Stage);
        _stageLabel.Text    = $"Stage: {duck.Stage.ToUpper()}";
        _levelLabel.Text    = $"⭐ Level {duck.Level}";
        _xpLabel.Text       = $"{duck.Xp % 500} / 500 XP";
        _xpBar.Value        = duck.Xp % 500;

        _happinessBar.Value   = duck.Happiness;
        _happinessValue.Text  = $"{duck.Happiness}%";
        _energyBar.Value      = duck.Energy;
        _energyValue.Text     = $"{duck.Energy}%";

        _totalHoursLabel.Text = $"{duck.TotalStudyHours:F1}h";
        _streakLabel.Text     = $"{streak.Current}";
        _sessionsLabel.Text   = $"{stats.TotalSessions}";
    }

    private void StartDuckAnimation()
    {
        _animOffset = 0;
        SetProcess(true);
    }

    private void OnDuckUpdated() => RefreshUI();
    private void OnLevelUp(int level, string stage)
    {
        ToastNotification.Show(GetTree(), $"🎉 Your duck evolved to {stage}!", ToastNotification.ToastType.LevelUp, 4f);
        AudioManager.Instance?.PlayDuckSound("duck_happy");
        // Bounce animation
        var tween = CreateTween();
        tween.TweenProperty(_duckEmoji, "scale", new Vector2(1.4f, 1.4f), 0.2f);
        tween.TweenProperty(_duckEmoji, "scale", Vector2.One, 0.3f).SetTrans(Tween.TransitionType.Elastic);
    }

    private static string StageToEmoji(string stage) => stage switch
    {
        "baby"      => "🐣",
        "young"     => "🐥",
        "teen"      => "🦆",
        "adult"     => "🦆",
        "legendary" => "👑🦆",
        _           => "🐣",
    };
}
