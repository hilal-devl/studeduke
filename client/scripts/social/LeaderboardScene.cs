using Godot;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;

public partial class LeaderboardScene : Control
{
    private VBoxContainer _list;
    private OptionButton  _typeSelect;
    private LoadingOverlay _loading;

    public override void _Ready() { BuildUI(); _ = LoadLeaderboard("xp"); }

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
        var hdr = new HBoxContainer();
        hdr.AddChild(UIHelper.MakeLabel("🏆 Leaderboard", 22, UIHelper.Primary, true));
        var sp = new Control(); sp.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        hdr.AddChild(sp);
        var back = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 13);
        back.AddThemeColorOverride("font_color", UIHelper.Primary);
        back.Pressed += () => NavigationManager.Instance.GoTo("dashboard");
        hdr.AddChild(back);
        main.AddChild(hdr);

        // Type selector
        _typeSelect = new OptionButton();
        _typeSelect.AddItem("⭐ XP Ranking",      0);
        _typeSelect.AddItem("🔥 Streak Ranking",  1);
        _typeSelect.AddItem("📚 Hours Ranking",   2);
        _typeSelect.CustomMinimumSize = new Vector2(0, 46);
        _typeSelect.ItemSelected += (idx) =>
        {
            string type = idx switch { 1 => "streak", 2 => "hours", _ => "xp" };
            _ = LoadLeaderboard(type);
        };
        main.AddChild(_typeSelect);

        // Top 3 podium hint
        main.AddChild(UIHelper.MakeLabel("Top Studiers of All Time", 15, UIHelper.TextMuted));

        _list = new VBoxContainer();
        _list.AddThemeConstantOverride("separation", 8);
        main.AddChild(_list);
    }

    private async Task LoadLeaderboard(string type)
    {
        _loading = LoadingOverlay.Create("Loading rankings...");
        AddChild(_loading);

        var resp = await ApiManager.Instance.GetLeaderboard(type);
        _loading?.Hide(); _loading = null;

        if (resp == null) { ToastNotification.Show(GetTree(), "Failed to load.", ToastNotification.ToastType.Error); return; }

        var data = ApiManager.GetData(resp);
        _list.QueueFreeChildren();

        if (data == null || !data.TryGetValue("leaderboard", out var raw)) return;

        List<LeaderboardEntry> entries = null;
        if (raw is JsonElement el)
            entries = JsonSerializer.Deserialize<List<LeaderboardEntry>>(el.GetRawText());

        if (entries == null || entries.Count == 0)
        {
            _list.AddChild(UIHelper.MakeLabel("No data yet. Start studying! 🦆", 15, UIHelper.TextMuted));
            return;
        }

        var myUsername = AuthManager.Instance.CurrentUser?.Username ?? "";
        foreach (var e in entries)
            _list.AddChild(BuildEntryCard(e, type, e.Username == myUsername));
    }

    private Panel BuildEntryCard(LeaderboardEntry e, string type, bool isMe)
    {
        var card = new Panel();
        card.CustomMinimumSize = new Vector2(0, 60);
        var bg = isMe ? UIHelper.Primary.Lightened(0.85f) : UIHelper.CardBg;
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(bg, 12));

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(hbox);

        // Rank
        string rankText = e.Rank switch { 1 => "🥇", 2 => "🥈", 3 => "🥉", _ => $"#{e.Rank}" };
        var rankLbl = UIHelper.MakeLabel(rankText, e.Rank <= 3 ? 22 : 15, UIHelper.Primary, true);
        rankLbl.CustomMinimumSize = new Vector2(40, 0);
        rankLbl.HorizontalAlignment = HorizontalAlignment.Center;
        hbox.AddChild(rankLbl);

        // Duck
        var duckLbl = new Label(); duckLbl.Text = StageEmoji(e.DuckStage);
        duckLbl.AddThemeFontSizeOverride("font_size", 24);
        hbox.AddChild(duckLbl);

        // Name
        var info = new VBoxContainer();
        info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        info.Alignment = BoxContainer.AlignmentMode.Center;
        info.AddChild(UIHelper.MakeLabel($"{e.Username}{(isMe ? " (You)" : "")}", 15, isMe ? UIHelper.Primary : UIHelper.TextPrimary, isMe));
        info.AddChild(UIHelper.MakeLabel($"Level {e.DuckLevel} — {e.DuckStage}", 12, UIHelper.TextMuted));
        hbox.AddChild(info);

        // Score
        string scoreText = type switch
        {
            "streak" => $"🔥 {e.Streak}d",
            "hours"  => $"📚 {e.TotalHours}h",
            _        => $"⭐ {e.Xp} XP",
        };
        var score = UIHelper.MakeLabel(scoreText, 15, UIHelper.Primary, true);
        hbox.AddChild(score);

        return card;
    }

    private static string StageEmoji(string s) => s switch
    { "baby" => "🐣", "young" => "🐥", "legendary" => "👑🦆", _ => "🦆" };
}

public class LeaderboardEntry
{
    public int    Rank       { get; set; }
    public string Username   { get; set; }
    public string DuckStage  { get; set; }
    public int    DuckLevel  { get; set; }
    public int    Xp         { get; set; }
    public int    Streak     { get; set; }
    public int    TotalHours { get; set; }
}
