using Godot;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// StudyPlanScene — Shows today's generated study plan and lets user start sessions.
/// </summary>
public partial class StudyPlanScene : Control
{
    private VBoxContainer _planList;
    private Label _totalLabel, _subjectCountLabel;
    private Button _refreshBtn;
    private LoadingOverlay _loading;

    private List<PlanTask> _currentPlan = new();

    public override void _Ready()
    {
        BuildUI();
        _ = LoadPlan();
    }

    private void BuildUI()
    {
        var root = new Panel();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        var rs = new StyleBoxFlat(); rs.BgColor = UIHelper.Background;
        root.AddThemeStyleboxOverride("panel", rs);
        AddChild(root);

        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        root.AddChild(scroll);

        var main = new VBoxContainer();
        main.OffsetLeft = 20; main.OffsetRight = -20; main.OffsetTop = 16;
        main.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(main);

        // Header
        var header = new HBoxContainer();
        header.AddChild(UIHelper.MakeLabel("📋 Today's Plan", 22, UIHelper.Primary, true));
        var sp = new Control(); sp.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        header.AddChild(sp);
        var backBtn = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 13);
        backBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        backBtn.Pressed += () => NavigationManager.Instance.GoTo("dashboard");
        header.AddChild(backBtn);
        main.AddChild(header);

        // Summary card
        var summaryCard = new Panel();
        summaryCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#EDE9FF")));
        main.AddChild(summaryCard);

        var sumHbox = new HBoxContainer();
        sumHbox.SetAnchorsPreset(LayoutPreset.FullRect);
        sumHbox.AddThemeConstantOverride("separation", 20);
        summaryCard.AddChild(sumHbox);

        var sumLeft = new VBoxContainer(); sumLeft.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _totalLabel = UIHelper.MakeLabel("0 min", 28, UIHelper.Primary, true);
        sumLeft.AddChild(_totalLabel);
        sumLeft.AddChild(UIHelper.MakeLabel("Total today", 13, UIHelper.TextMuted));
        sumHbox.AddChild(sumLeft);

        var sumRight = new VBoxContainer();
        _subjectCountLabel = UIHelper.MakeLabel("0 subjects", 20, UIHelper.Primary);
        sumRight.AddChild(_subjectCountLabel);
        sumRight.AddChild(UIHelper.MakeLabel("Scheduled", 13, UIHelper.TextMuted));
        sumHbox.AddChild(sumRight);

        // Refresh button
        _refreshBtn = UIHelper.MakeButton("🔄 Regenerate Plan", new Color("#F3F4FF"), 14);
        _refreshBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        _refreshBtn.Pressed += () => _ = LoadPlan();
        main.AddChild(_refreshBtn);

        // Plan list
        _planList = new VBoxContainer();
        _planList.AddThemeConstantOverride("separation", 10);
        main.AddChild(_planList);

        var bottomSpace = new Control(); bottomSpace.CustomMinimumSize = new Vector2(0, 20);
        main.AddChild(bottomSpace);
    }

    private async Task LoadPlan()
    {
        _loading = LoadingOverlay.Create("Generating your plan...");
        AddChild(_loading);
        _refreshBtn.Disabled = true;

        var resp = await ApiManager.Instance.GetTodayPlan();

        _loading?.Hide(); _loading = null;
        _refreshBtn.Disabled = false;

        if (resp == null)
        {
            ToastNotification.Show(GetTree(), "Failed to load plan.", ToastNotification.ToastType.Error);
            return;
        }

        var data = ApiManager.GetData(resp);
        if (data == null) return;

        _currentPlan.Clear();
        if (data.TryGetValue("plan", out var planRaw) && planRaw is JsonElement planEl)
            _currentPlan = JsonSerializer.Deserialize<List<PlanTask>>(planEl.GetRawText()) ?? new();

        RenderPlan();
    }

    private void RenderPlan()
    {
        _planList.QueueFreeChildren();

        if (_currentPlan.Count == 0)
        {
            var empty = new Panel();
            empty.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#FEF9C3")));
            empty.CustomMinimumSize = new Vector2(0, 100);
            var msg = UIHelper.MakeLabel("No subjects added yet! Go to Subjects and add your study topics first. 📚", 14, new Color("#92400E"));
            msg.SetAnchorsPreset(LayoutPreset.FullRect);
            msg.AutowrapMode = TextServer.AutowrapMode.Word;
            msg.HorizontalAlignment = HorizontalAlignment.Center;
            msg.VerticalAlignment = VerticalAlignment.Center;
            empty.AddChild(msg);
            _planList.AddChild(empty);

            var goBtn = UIHelper.MakeButton("Add Subjects →", UIHelper.Primary, 15);
            goBtn.Pressed += () => NavigationManager.Instance.GoTo("subjects");
            _planList.AddChild(goBtn);

            _totalLabel.Text = "0 min";
            _subjectCountLabel.Text = "0 subjects";
            return;
        }

        int totalMins = 0;
        var seenSubjects = new HashSet<string>();

        for (int i = 0; i < _currentPlan.Count; i++)
        {
            var task = _currentPlan[i];
            totalMins += task.DurationMinutes;
            seenSubjects.Add(task.SubjectId);
            _planList.AddChild(BuildTaskCard(task, i));
        }

        _totalLabel.Text = totalMins >= 60
            ? $"{totalMins / 60}h {totalMins % 60}m"
            : $"{totalMins} min";
        _subjectCountLabel.Text = $"{seenSubjects.Count} subject{(seenSubjects.Count != 1 ? "s" : "")}";
    }

    private Panel BuildTaskCard(PlanTask task, int index)
    {
        var card = new Panel();
        card.CustomMinimumSize = new Vector2(0, 80);
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(hbox);

        // Order badge
        var badge = new Panel();
        badge.CustomMinimumSize = new Vector2(36, 36);
        var badgeStyle = UIHelper.CardStyle(UIHelper.Primary.Lightened(0.85f), 18);
        badge.AddThemeStyleboxOverride("panel", badgeStyle);
        var badgeLbl = UIHelper.MakeLabel($"{index + 1}", 14, UIHelper.Primary, true);
        badgeLbl.SetAnchorsPreset(LayoutPreset.FullRect);
        badgeLbl.HorizontalAlignment = HorizontalAlignment.Center;
        badgeLbl.VerticalAlignment = VerticalAlignment.Center;
        badge.AddChild(badgeLbl);
        hbox.AddChild(badge);

        // Info
        var info = new VBoxContainer();
        info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        info.Alignment = BoxContainer.AlignmentMode.Center;
        info.AddChild(UIHelper.MakeLabel(task.SubjectName, 16, UIHelper.TextPrimary, true));

        var meta = new HBoxContainer();
        meta.AddThemeConstantOverride("separation", 8);
        meta.AddChild(BuildTag(DiffLabel(task.Difficulty), DiffColor(task.Difficulty)));
        meta.AddChild(UIHelper.MakeLabel($"⏱ {task.DurationMinutes} min", 12, UIHelper.TextMuted));
        meta.AddChild(UIHelper.MakeLabel(PrefLabel(task.Preference), 12, UIHelper.TextMuted));
        info.AddChild(meta);
        hbox.AddChild(info);

        // Start button
        var startBtn = UIHelper.MakeButton("▶ Start", UIHelper.Success, 13);
        startBtn.CustomMinimumSize = new Vector2(72, 44);
        string sid = task.SubjectId; string sname = task.SubjectName; int dur = task.DurationMinutes;
        startBtn.Pressed += () =>
        {
            // Pass params to StudySessionScene via GameManager temp state
            StudySessionLauncher.Pending = new StudySessionParams
            { SubjectId = sid, SubjectName = sname, DurationMinutes = dur, Difficulty = task.Difficulty };
            NavigationManager.Instance.GoTo("study");
        };
        hbox.AddChild(startBtn);

        return card;
    }

    private Panel BuildTag(string text, Color bg)
    {
        var tag = new Panel();
        var ts = new StyleBoxFlat(); ts.BgColor = bg; ts.CornerRadiusTopLeft = ts.CornerRadiusTopRight =
            ts.CornerRadiusBottomLeft = ts.CornerRadiusBottomRight = 6;
        ts.ContentMarginLeft = ts.ContentMarginRight = 8;
        ts.ContentMarginTop = ts.ContentMarginBottom = 2;
        tag.AddThemeStyleboxOverride("panel", ts);
        var lbl = UIHelper.MakeLabel(text, 11, UIHelper.TextPrimary);
        tag.AddChild(lbl);
        return tag;
    }

    private static string DiffLabel(string d) => d switch { "easy" => "😊 Easy", "hard" => "💪 Hard", _ => "🤔 Medium" };
    private static Color  DiffColor(string d) => d switch { "easy" => UIHelper.Success.Lightened(0.8f), "hard" => UIHelper.Danger.Lightened(0.8f), _ => UIHelper.Accent.Lightened(0.7f) };
    private static string PrefLabel(string p) => p switch { "like" => "❤️ Like", "dislike" => "😓 Dislike", _ => "😐 Neutral" };
}

// ── Session launcher shared state ──────────────────────────
public static class StudySessionLauncher
{
    public static StudySessionParams Pending { get; set; }
}

public class StudySessionParams
{
    public string SubjectId      { get; set; }
    public string SubjectName    { get; set; }
    public int    DurationMinutes{ get; set; }
    public string Difficulty     { get; set; }
}
