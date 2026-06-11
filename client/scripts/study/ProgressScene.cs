using Godot;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// ProgressScene — Study history: session log, weekly chart, subject breakdown, XP timeline.
/// </summary>
public partial class ProgressScene : Control
{
    private VBoxContainer _sessionList;
    private Label _totalHoursLabel, _totalSessionsLabel, _bestStreakLabel, _avgDailyLabel;
    private VBoxContainer _chartContainer;
    private Label _emptyLabel;
    private LoadingOverlay _loading;

    // Weekly bar chart (7 days)
    private readonly ProgressBar[] _bars    = new ProgressBar[7];
    private readonly Label[]       _barDays = new Label[7];
    private readonly Label[]       _barMins = new Label[7];

    public override void _Ready()
    {
        BuildUI();
        _ = LoadData();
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
        main.AddThemeConstantOverride("separation", 16);
        scroll.AddChild(main);

        // ── Header ────────────────────────────────────────
        var hdr = new HBoxContainer();
        hdr.AddChild(UIHelper.MakeLabel("📊 My Progress", 22, UIHelper.Primary, true));
        var sp = new Control(); sp.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        hdr.AddChild(sp);
        var back = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 13);
        back.AddThemeColorOverride("font_color", UIHelper.Primary);
        back.Pressed += () => NavigationManager.Instance.GoBack();
        hdr.AddChild(back);
        main.AddChild(hdr);

        // ── Summary stats row ─────────────────────────────
        var statsRow = new HBoxContainer();
        statsRow.AddThemeConstantOverride("separation", 10);
        main.AddChild(statsRow);

        _totalHoursLabel   = UIHelper.MakeLabel("0h", 20, UIHelper.Primary, true);
        _totalSessionsLabel = UIHelper.MakeLabel("0",  20, UIHelper.Success, true);
        _bestStreakLabel    = UIHelper.MakeLabel("0d", 20, new Color("#F59E0B"), true);
        _avgDailyLabel     = UIHelper.MakeLabel("0m", 20, UIHelper.XpBlue, true);

        statsRow.AddChild(_buildStatBox("📚", _totalHoursLabel,    "Total Hours"));
        statsRow.AddChild(_buildStatBox("✅", _totalSessionsLabel, "Sessions"));
        statsRow.AddChild(_buildStatBox("🔥", _bestStreakLabel,    "Best Streak"));
        statsRow.AddChild(_buildStatBox("⏱", _avgDailyLabel,      "Avg/Day"));

        // ── Weekly bar chart ──────────────────────────────
        main.AddChild(UIHelper.MakeLabel("📅 Last 7 Days", 16, UIHelper.Primary, true));

        var chartCard = new Panel();
        chartCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        chartCard.CustomMinimumSize = new Vector2(0, 160);
        main.AddChild(chartCard);

        var chartInner = new VBoxContainer();
        chartInner.SetAnchorsPreset(LayoutPreset.FullRect);
        chartInner.AddThemeConstantOverride("separation", 6);
        chartCard.AddChild(chartInner);

        // Minute values row
        var minRow = new HBoxContainer();
        minRow.AddThemeConstantOverride("separation", 4);
        for (int i = 0; i < 7; i++)
        {
            _barMins[i] = UIHelper.MakeLabel("", 10, UIHelper.TextMuted);
            _barMins[i].HorizontalAlignment = HorizontalAlignment.Center;
            _barMins[i].SizeFlagsHorizontal = Control.SizeFlags.Expand;
            minRow.AddChild(_barMins[i]);
        }
        chartInner.AddChild(minRow);

        // Bars row
        var barRow = new HBoxContainer();
        barRow.AddThemeConstantOverride("separation", 4);
        for (int i = 0; i < 7; i++)
        {
            var col = new VBoxContainer();
            col.SizeFlagsHorizontal = Control.SizeFlags.Expand;
            col.Alignment = BoxContainer.AlignmentMode.End;

            _bars[i] = UIHelper.MakeProgressBar(UIHelper.Primary.Lightened(0.2f), new Color("#EDE9FF"), 0, 120);
            _bars[i].CustomMinimumSize = new Vector2(0, 90);
            col.AddChild(_bars[i]);
            barRow.AddChild(col);
        }
        chartInner.AddChild(barRow);

        // Day labels row
        var dayRow = new HBoxContainer();
        dayRow.AddThemeConstantOverride("separation", 4);
        for (int i = 0; i < 7; i++)
        {
            _barDays[i] = UIHelper.MakeLabel("", 11, UIHelper.TextMuted);
            _barDays[i].HorizontalAlignment = HorizontalAlignment.Center;
            _barDays[i].SizeFlagsHorizontal = Control.SizeFlags.Expand;
            dayRow.AddChild(_barDays[i]);
        }
        chartInner.AddChild(dayRow);

        // ── Session history ───────────────────────────────
        var histHdr = new HBoxContainer();
        histHdr.AddChild(UIHelper.MakeLabel("🕐 Recent Sessions", 16, UIHelper.Primary, true));
        main.AddChild(histHdr);

        _emptyLabel = UIHelper.MakeLabel("No sessions yet. Start studying! 🦆", 14, UIHelper.TextMuted);
        _emptyLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _emptyLabel.Visible = false;
        main.AddChild(_emptyLabel);

        _sessionList = new VBoxContainer();
        _sessionList.AddThemeConstantOverride("separation", 8);
        main.AddChild(_sessionList);

        var bottomSpacer = new Control(); bottomSpacer.CustomMinimumSize = new Vector2(0, 24);
        main.AddChild(bottomSpacer);
    }

    private Control _buildStatBox(string icon, Label valLabel, string label)
    {
        var card = new Panel();
        card.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(UIHelper.CardBg, 12));
        card.CustomMinimumSize = new Vector2(0, 72);

        var vb = new VBoxContainer();
        vb.SetAnchorsPreset(LayoutPreset.FullRect);
        vb.Alignment = BoxContainer.AlignmentMode.Center;
        vb.AddThemeConstantOverride("separation", 2);
        card.AddChild(vb);

        var iconLbl = new Label(); iconLbl.Text = icon;
        iconLbl.AddThemeFontSizeOverride("font_size", 18);
        iconLbl.HorizontalAlignment = HorizontalAlignment.Center;
        vb.AddChild(iconLbl);

        valLabel.HorizontalAlignment = HorizontalAlignment.Center;
        vb.AddChild(valLabel);

        var nameLbl = UIHelper.MakeLabel(label, 10, UIHelper.TextMuted);
        nameLbl.HorizontalAlignment = HorizontalAlignment.Center;
        vb.AddChild(nameLbl);

        return card;
    }

    // ── Data Loading ──────────────────────────────────────

    private async Task LoadData()
    {
        _loading = LoadingOverlay.Create("Loading progress...");
        AddChild(_loading);

        var dashTask    = ApiManager.Instance.GetDashboard();
        var historyTask = ApiManager.Instance.GetStudyHistory();

        await System.Threading.Tasks.Task.WhenAll(dashTask, historyTask);

        var dashResp    = dashTask.Result;
        var historyResp = historyTask.Result;

        _loading?.Hide(); _loading = null;

        PopulateSummary(dashResp);
        PopulateWeeklyChart(dashResp);
        PopulateHistory(historyResp);
    }

    private void PopulateSummary(System.Collections.Generic.Dictionary<string, object> resp)
    {
        if (resp == null) return;
        var data = ApiManager.GetData(resp);
        if (data == null) return;

        var stats  = GameManager.Instance.StudyStats;
        var streak = GameManager.Instance.Streak;

        float totalHours = stats.TotalMinutes / 60f;
        _totalHoursLabel.Text    = totalHours >= 1 ? $"{totalHours:F1}h" : $"{stats.TotalMinutes}m";
        _totalSessionsLabel.Text = stats.TotalSessions.ToString();
        _bestStreakLabel.Text    = $"{streak.Longest}d";

        int avgMins = stats.TotalSessions > 0 ? (int)(stats.TotalMinutes / Mathf.Max(1, GetDaysSinceFirst(data))) : 0;
        _avgDailyLabel.Text = $"{avgMins}m";
    }

    private int GetDaysSinceFirst(System.Collections.Generic.Dictionary<string, object> data) => 7; // fallback

    private void PopulateWeeklyChart(System.Collections.Generic.Dictionary<string, object> resp)
    {
        var weekly = GameManager.Instance.WeeklyData;
        if (weekly == null || weekly.Count == 0) return;

        float maxMins = 1f;
        foreach (var d in weekly) if (d.Minutes > maxMins) maxMins = d.Minutes;

        for (int i = 0; i < Mathf.Min(7, weekly.Count); i++)
        {
            _bars[i].MaxValue    = maxMins;
            _bars[i].Value       = weekly[i].Minutes;
            _barDays[i].Text     = weekly[i].DayName;
            _barMins[i].Text     = weekly[i].Minutes > 0 ? $"{(int)weekly[i].Minutes}m" : "";

            // Highlight today (last bar)
            if (i == weekly.Count - 1)
                _bars[i] = UIHelper.MakeProgressBar(UIHelper.Primary, new Color("#EDE9FF"), weekly[i].Minutes, maxMins);
        }
    }

    private void PopulateHistory(System.Collections.Generic.Dictionary<string, object> resp)
    {
        _sessionList.QueueFreeChildren();

        if (resp == null) { _emptyLabel.Visible = true; return; }

        var data = ApiManager.GetData(resp);
        if (data == null || !data.TryGetValue("sessions", out var raw))
        { _emptyLabel.Visible = true; return; }

        List<SessionHistoryItem> sessions = null;
        if (raw is JsonElement el)
            sessions = JsonSerializer.Deserialize<List<SessionHistoryItem>>(el.GetRawText());

        if (sessions == null || sessions.Count == 0)
        { _emptyLabel.Visible = true; return; }

        _emptyLabel.Visible = false;

        foreach (var s in sessions)
            _sessionList.AddChild(BuildSessionCard(s));
    }

    private Panel BuildSessionCard(SessionHistoryItem s)
    {
        var card = new Panel();
        card.CustomMinimumSize = new Vector2(0, 64);
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(UIHelper.CardBg, 10));

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(hbox);

        // Left accent bar
        var bar = new Panel();
        bar.CustomMinimumSize = new Vector2(4, 0);
        var bs = new StyleBoxFlat(); bs.BgColor = UIHelper.Success;
        bs.CornerRadiusTopLeft = bs.CornerRadiusBottomLeft = 8;
        bar.AddThemeStyleboxOverride("panel", bs);
        hbox.AddChild(bar);

        // Info
        var info = new VBoxContainer();
        info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        info.Alignment = BoxContainer.AlignmentMode.Center;
        info.AddChild(UIHelper.MakeLabel(s.SubjectName ?? "Study Session", 15, UIHelper.TextPrimary, true));

        string dateStr = "";
        if (System.DateTime.TryParse(s.CompletedAt ?? s.CreatedAt, out var dt))
            dateStr = dt.ToString("MMM d, HH:mm");
        info.AddChild(UIHelper.MakeLabel($"{dateStr}  •  {s.DurationMinutes} min", 12, UIHelper.TextMuted));
        hbox.AddChild(info);

        // XP badge
        var xpCard = new Panel();
        xpCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(UIHelper.XpBlue.Lightened(0.75f), 8));
        var xpLbl = UIHelper.MakeLabel($"+{s.XpEarned} XP", 12, UIHelper.XpBlue, true);
        xpLbl.HorizontalAlignment = HorizontalAlignment.Center;
        xpCard.AddChild(xpLbl);
        hbox.AddChild(xpCard);

        return card;
    }
}

// ── DTOs ──────────────────────────────────────────────────
public class SessionHistoryItem
{
    public string SubjectName     { get; set; }
    public int    DurationMinutes { get; set; }
    public int    XpEarned        { get; set; }
    public string CompletedAt     { get; set; }
    public string CreatedAt       { get; set; }
    public bool   Completed       { get; set; }
}
