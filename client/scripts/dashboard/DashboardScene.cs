using Godot;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// DashboardScene — Main hub. Shows duck preview, XP, streak, today's plan, weekly chart.
/// </summary>
public partial class DashboardScene : Control
{
    private Label  _duckEmoji, _duckStageLabel, _usernameLabel, _motivationLabel;
    private Label  _streakLabel, _todayLabel, _levelLabel;
    private ProgressBar _xpBar;
    private VBoxContainer _todayPlanContainer;
    private LoadingOverlay _loading;

    // Weekly chart bars (7 days)
    private readonly ProgressBar[] _weekBars = new ProgressBar[7];
    private readonly Label[]       _weekDays = new Label[7];

    public override void _Ready()
    {
        BuildUI();
        _ = LoadData();

        // Live updates from GameManager
        GameManager.Instance.DuckUpdated     += OnDuckUpdated;
        GameManager.Instance.SessionCompleted += OnSessionCompleted;
        GameManager.Instance.LevelUp          += OnLevelUp;
    }

    public override void _ExitTree()
    {
        GameManager.Instance.DuckUpdated     -= OnDuckUpdated;
        GameManager.Instance.SessionCompleted -= OnSessionCompleted;
        GameManager.Instance.LevelUp          -= OnLevelUp;
    }

    private void BuildUI()
    {
        // Root
        var root = new Panel();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        var rootStyle = new StyleBoxFlat(); rootStyle.BgColor = UIHelper.Background;
        root.AddThemeStyleboxOverride("panel", rootStyle);
        AddChild(root);

        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        root.AddChild(scroll);

        var main = new VBoxContainer();
        main.OffsetLeft = 20; main.OffsetRight = -20; main.OffsetTop = 16;
        main.AddThemeConstantOverride("separation", 16);
        scroll.AddChild(main);

        // ── Top bar ───────────────────────────────────────
        var topBar = new HBoxContainer();
        _usernameLabel = UIHelper.MakeLabel("Hey, Trainer! 👋", 20, UIHelper.Primary, true);
        topBar.AddChild(_usernameLabel);
        topBar.AddThemeConstantOverride("separation", 8);
        var spacer = new Control(); spacer.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        topBar.AddChild(spacer);
        var settingsBtn = UIHelper.MakeButton("⚙", new Color("#F3F4FF"), 18);
        settingsBtn.CustomMinimumSize = new Vector2(44, 44);
        settingsBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        settingsBtn.Pressed += () => NavigationManager.Instance.GoTo("settings");
        topBar.AddChild(settingsBtn);
        main.AddChild(topBar);

        // ── Duck Card ─────────────────────────────────────
        var duckCard = new Panel();
        duckCard.CustomMinimumSize = new Vector2(0, 180);
        var duckStyle = UIHelper.CardStyle(new Color("#EDE9FF"));
        duckCard.AddThemeStyleboxOverride("panel", duckStyle);
        main.AddChild(duckCard);

        var duckHBox = new HBoxContainer();
        duckHBox.SetAnchorsPreset(LayoutPreset.FullRect);
        duckHBox.AddThemeConstantOverride("separation", 16);
        duckCard.AddChild(duckHBox);

        // Duck emoji (left)
        var duckVbox = new VBoxContainer();
        duckVbox.Alignment = BoxContainer.AlignmentMode.Center;
        duckVbox.CustomMinimumSize = new Vector2(100, 0);
        _duckEmoji = new Label(); _duckEmoji.Text = "🐣";
        _duckEmoji.AddThemeFontSizeOverride("font_size", 72);
        _duckEmoji.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_duckEmoji);
        _duckStageLabel = UIHelper.MakeLabel("Baby Duck", 13, UIHelper.TextMuted);
        _duckStageLabel.HorizontalAlignment = HorizontalAlignment.Center;
        duckVbox.AddChild(_duckStageLabel);
        duckHBox.AddChild(duckVbox);

        // Duck stats (right)
        var duckInfo = new VBoxContainer();
        duckInfo.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        duckInfo.AddThemeConstantOverride("separation", 8);
        duckHBox.AddChild(duckInfo);

        _levelLabel = UIHelper.MakeLabel("Level 1", 22, UIHelper.Primary, true);
        duckInfo.AddChild(_levelLabel);

        var xpRow = new HBoxContainer();
        xpRow.AddChild(UIHelper.MakeLabel("XP", 12, UIHelper.TextMuted));
        var xpSpacer = new Control(); xpSpacer.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        xpRow.AddChild(xpSpacer);
        duckInfo.AddChild(xpRow);

        _xpBar = UIHelper.MakeProgressBar(UIHelper.XpBlue, new Color("#DBEAFE"), 0, 500);
        _xpBar.CustomMinimumSize = new Vector2(0, 12);
        duckInfo.AddChild(_xpBar);

        _streakLabel = UIHelper.MakeLabel("🔥 0 day streak", 14, new Color("#F59E0B"));
        duckInfo.AddChild(_streakLabel);

        // Navigate to duck scene
        var duckBtn = UIHelper.MakeButton("View My Duck →", UIHelper.Primary, 13);
        duckBtn.Pressed += () => NavigationManager.Instance.GoTo("duck");
        duckInfo.AddChild(duckBtn);

        // ── Stats Row ─────────────────────────────────────
        var statsRow = new HBoxContainer();
        statsRow.AddThemeConstantOverride("separation", 10);
        main.AddChild(statsRow);

        var todayStat   = UIHelper.MakeStatCard("📚", "0 min", "Today",   UIHelper.Success);
        var weekStat    = UIHelper.MakeStatCard("📅", "0 min", "Week",    UIHelper.XpBlue);
        var sessionStat = UIHelper.MakeStatCard("✅", "0",     "Sessions",UIHelper.Accent);
        todayStat.SizeFlagsHorizontal = weekStat.SizeFlagsHorizontal = sessionStat.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        statsRow.AddChild(todayStat); statsRow.AddChild(weekStat); statsRow.AddChild(sessionStat);

        // ── Motivation ────────────────────────────────────
        var motCard = new Panel();
        motCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#FFF8E7")));
        main.AddChild(motCard);
        _motivationLabel = UIHelper.MakeLabel("Loading motivation...", 14, new Color("#92400E"));
        _motivationLabel.SetAnchorsPreset(LayoutPreset.FullRect);
        _motivationLabel.AutowrapMode = TextServer.AutowrapMode.Word;
        _motivationLabel.HorizontalAlignment = HorizontalAlignment.Center;
        motCard.AddChild(_motivationLabel);

        // ── Weekly Chart ──────────────────────────────────
        var chartCard = new Panel();
        chartCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        chartCard.CustomMinimumSize = new Vector2(0, 140);
        main.AddChild(chartCard);

        var chartVbox = new VBoxContainer();
        chartVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        chartVbox.AddThemeConstantOverride("separation", 8);
        chartCard.AddChild(chartVbox);

        chartVbox.AddChild(UIHelper.MakeLabel("📊 Weekly Progress", 15, UIHelper.Primary, true));

        var barRow  = new HBoxContainer();
        var dayRow  = new HBoxContainer();
        barRow.AddThemeConstantOverride("separation", 6);
        dayRow.AddThemeConstantOverride("separation", 6);

        for (int i = 0; i < 7; i++)
        {
            var col = new VBoxContainer();
            col.SizeFlagsHorizontal = Control.SizeFlags.Expand;
            col.Alignment = BoxContainer.AlignmentMode.End;

            _weekBars[i] = UIHelper.MakeProgressBar(UIHelper.Primary, new Color("#EDE9FF"), 0, 120);
            _weekBars[i].CustomMinimumSize = new Vector2(0, 80);
            // Rotate 90deg — use VProgressBar workaround: just set value
            col.AddChild(_weekBars[i]);
            barRow.AddChild(col);

            _weekDays[i] = UIHelper.MakeLabel("Mon", 11, UIHelper.TextMuted);
            _weekDays[i].HorizontalAlignment = HorizontalAlignment.Center;
            _weekDays[i].SizeFlagsHorizontal = Control.SizeFlags.Expand;
            dayRow.AddChild(_weekDays[i]);
        }
        chartVbox.AddChild(barRow);
        chartVbox.AddChild(dayRow);

        // ── Today's Plan ──────────────────────────────────
        var planHeader = new HBoxContainer();
        planHeader.AddChild(UIHelper.MakeLabel("📋 Today's Plan", 17, UIHelper.Primary, true));
        var planSpacer = new Control(); planSpacer.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        planHeader.AddChild(planSpacer);
        var studyBtn = UIHelper.MakeButton("Start Studying →", UIHelper.Primary, 13);
        studyBtn.Pressed += () => NavigationManager.Instance.GoTo("study_plan");
        planHeader.AddChild(studyBtn);
        main.AddChild(planHeader);

        _todayPlanContainer = new VBoxContainer();
        _todayPlanContainer.AddThemeConstantOverride("separation", 8);
        main.AddChild(_todayPlanContainer);

        // ── Bottom Nav ────────────────────────────────────
        var spacerBottom = new Control(); spacerBottom.CustomMinimumSize = new Vector2(0, 16);
        main.AddChild(spacerBottom);
        main.AddChild(BuildBottomNav());
    }

    // ── Data Loading ──────────────────────────────────────

    private async Task LoadData()
    {
        _loading = LoadingOverlay.Create("Loading your dashboard...");
        AddChild(_loading);

        await GameManager.Instance.LoadDashboard();
        await GameManager.Instance.LoadSubjects();

        _loading?.Hide(); _loading = null;
        RefreshUI();
        UpdateWeeklyChart(GameManager.Instance.WeeklyData);
        await LoadTodayPlan();
    }

    private async Task LoadTodayPlan()
    {
        var resp = await ApiManager.Instance.GetTodayPlan();
        if (resp == null) return;

        var data = ApiManager.GetData(resp);
        if (data == null || !data.TryGetValue("plan", out var planRaw)) return;

        _todayPlanContainer.QueueFreeChildren();

        if (planRaw is JsonElement planEl)
        {
            var plan = JsonSerializer.Deserialize<System.Collections.Generic.List<PlanTask>>(planEl.GetRawText());
            if (plan == null || plan.Count == 0)
            {
                _todayPlanContainer.AddChild(UIHelper.MakeLabel("No subjects yet. Add some! 📚", 14, UIHelper.TextMuted));
                return;
            }

            foreach (var task in plan)
            {
                var taskCard = BuildPlanTaskCard(task);
                _todayPlanContainer.AddChild(taskCard);
            }
        }
    }

    private Panel BuildPlanTaskCard(PlanTask task)
    {
        var card = new Panel();
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(UIHelper.CardBg, 12));
        card.CustomMinimumSize = new Vector2(0, 60);

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(hbox);

        // Difficulty color indicator
        var indicator = new Panel();
        indicator.CustomMinimumSize = new Vector2(4, 0);
        var indStyle = new StyleBoxFlat();
        indStyle.BgColor = task.Difficulty switch
        {
            "hard"   => UIHelper.Danger,
            "easy"   => UIHelper.Success,
            _        => UIHelper.Accent,
        };
        indStyle.CornerRadiusTopLeft = indStyle.CornerRadiusBottomLeft = 8;
        indicator.AddThemeStyleboxOverride("panel", indStyle);
        hbox.AddChild(indicator);

        var info = new VBoxContainer();
        info.Alignment = BoxContainer.AlignmentMode.Center;
        info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        info.AddChild(UIHelper.MakeLabel(task.SubjectName, 15, UIHelper.TextPrimary, true));
        info.AddChild(UIHelper.MakeLabel($"{task.DurationMinutes} min  •  {task.Difficulty}", 12, UIHelper.TextMuted));
        hbox.AddChild(info);

        var startBtn = UIHelper.MakeButton("▶", UIHelper.Primary, 14);
        startBtn.CustomMinimumSize = new Vector2(40, 40);
        startBtn.Pressed += () => NavigationManager.Instance.GoTo("study");
        hbox.AddChild(startBtn);

        return card;
    }

    // ── UI Refresh ────────────────────────────────────────

    private void RefreshUI()
    {
        var duck  = GameManager.Instance.Duck;
        var stats = GameManager.Instance.StudyStats;
        var streak = GameManager.Instance.Streak;
        var user  = AuthManager.Instance.CurrentUser;

        if (user != null)
            _usernameLabel.Text = $"Hey, {user.Username}! 👋";

        _duckEmoji.Text   = DuckEmojiForStage(duck.Stage);
        _duckStageLabel.Text = GameManager.GetStageLabel(duck.Stage);
        _levelLabel.Text  = $"Level {duck.Level}";
        _xpBar.Value      = duck.Xp % 500;
        _streakLabel.Text = $"🔥 {streak.Current} day streak";
        _motivationLabel.Text = GameManager.Instance.MotivationalMessage;
    }

    private void UpdateWeeklyChart(System.Collections.Generic.List<WeeklyDay> data)
    {
        if (data == null) return;
        float maxMins = 1;
        foreach (var d in data) if (d.Minutes > maxMins) maxMins = d.Minutes;

        for (int i = 0; i < Math.Min(7, data.Count); i++)
        {
            _weekBars[i].MaxValue = maxMins;
            _weekBars[i].Value    = data[i].Minutes;
            _weekDays[i].Text     = data[i].DayName;
        }
    }

    // ── Bottom Navigation ─────────────────────────────────

    private Panel BuildBottomNav()
    {
        var nav = new Panel();
        nav.CustomMinimumSize = new Vector2(0, 64);
        var navStyle = UIHelper.CardStyle(UIHelper.CardBg, 20);
        navStyle.ShadowSize = 6; navStyle.ShadowOffset = new Vector2(0, -2);
        nav.AddThemeStyleboxOverride("panel", navStyle);

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.Alignment = BoxContainer.AlignmentMode.Center;
        hbox.AddThemeConstantOverride("separation", 0);
        nav.AddChild(hbox);

        var navItems = new (string icon, string label, string scene)[]
        {
            ("🏠", "Home",     "dashboard"),
            ("🦆", "Duck",     "duck"),
            ("📚", "Subjects", "subjects"),
            ("🏆", "Ranks",    "leaderboard"),
        };

        foreach (var (icon, label, scene) in navItems)
        {
            var btn = new Button();
            btn.Text = $"{icon}\n{label}";
            btn.CustomMinimumSize = new Vector2(80, 56);
            btn.SizeFlagsHorizontal = Control.SizeFlags.Expand;
            btn.AddThemeFontSizeOverride("font_size", 11);
            btn.AddThemeColorOverride("font_color", scene == "dashboard" ? UIHelper.Primary : UIHelper.TextMuted);
            btn.AddThemeStyleboxOverride("normal",  new StyleBoxEmpty());
            btn.AddThemeStyleboxOverride("hover",   new StyleBoxEmpty());
            btn.AddThemeStyleboxOverride("pressed", new StyleBoxEmpty());
            btn.AddThemeStyleboxOverride("focus",   new StyleBoxEmpty());
            btn.Pressed += () => NavigationManager.Instance.GoTo(scene);
            hbox.AddChild(btn);
        }

        return nav;
    }

    // ── Event Handlers ────────────────────────────────────

    private void OnDuckUpdated() => RefreshUI();

    private void OnSessionCompleted(int xpEarned)
    {
        ToastNotification.Show(GetTree(), $"+{xpEarned} XP earned! 🦆", ToastNotification.ToastType.Success);
        AudioManager.Instance?.PlaySound("complete");
    }

    private void OnLevelUp(int newLevel, string newStage)
    {
        ToastNotification.Show(GetTree(), $"🎉 Level Up! Level {newLevel} — {GameManager.GetStageLabel(newStage)}!", ToastNotification.ToastType.LevelUp, 4f);
        AudioManager.Instance?.PlaySound("level_up");
        AudioManager.Instance?.PlayDuckSound("duck_happy");
    }

    private static string DuckEmojiForStage(string stage) => stage switch
    {
        "baby"      => "🐣",
        "young"     => "🐥",
        "teen"      => "🦆",
        "adult"     => "🦆",
        "legendary" => "👑🦆",
        _           => "🐣",
    };
}

// ── DTOs ──────────────────────────────────────────────────
public class PlanTask
{
    public string SubjectId      { get; set; }
    public string SubjectName    { get; set; }
    public string Difficulty     { get; set; }
    public string Preference     { get; set; }
    public int    DurationMinutes{ get; set; }
    public bool   Completed      { get; set; }
    public int    Order          { get; set; }
}

public class WeeklyDay
{
    public string Date    { get; set; }
    public string DayName { get; set; }
    public float  Minutes { get; set; }
    public int    Sessions{ get; set; }
}
