using Godot;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Text.Json;

/// <summary>
/// FriendsScene — Add friends by username, view friend ducks, and compare progress.
/// </summary>
public partial class FriendsScene : Control
{
    private VBoxContainer _friendList;
    private LineEdit      _searchInput;
    private Button        _addBtn;
    private Label         _emptyLabel;
    private LoadingOverlay _loading;

    public override void _Ready()
    {
        BuildUI();
        _ = LoadFriends();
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

        // ── Header ────────────────────────────────────────
        var hdr = new HBoxContainer();
        hdr.AddChild(UIHelper.MakeLabel("👥 Friends", 22, UIHelper.Primary, true));
        var sp = new Control(); sp.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        hdr.AddChild(sp);
        var back = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 13);
        back.AddThemeColorOverride("font_color", UIHelper.Primary);
        back.Pressed += () => NavigationManager.Instance.GoBack();
        hdr.AddChild(back);
        main.AddChild(hdr);

        // ── Add friend card ───────────────────────────────
        var addCard = new Panel();
        addCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#EDE9FF")));
        main.AddChild(addCard);

        var addVbox = new VBoxContainer();
        addVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        addVbox.AddThemeConstantOverride("separation", 10);
        addCard.AddChild(addVbox);

        addVbox.AddChild(UIHelper.MakeLabel("Add a Friend 🦆", 15, UIHelper.Primary, true));
        addVbox.AddChild(UIHelper.MakeLabel("Enter their username to connect", 13, UIHelper.TextMuted));

        var inputRow = new HBoxContainer();
        inputRow.AddThemeConstantOverride("separation", 8);
        addVbox.AddChild(inputRow);

        _searchInput = new LineEdit();
        _searchInput.PlaceholderText = "Username...";
        _searchInput.CustomMinimumSize = new Vector2(0, 46);
        _searchInput.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _searchInput.AddThemeStyleboxOverride("normal", UIHelper.InputStyle());
        _searchInput.AddThemeStyleboxOverride("focus",  UIHelper.InputStyle(true));
        _searchInput.AddThemeFontSizeOverride("font_size", 15);
        _searchInput.TextSubmitted += (_) => _ = AddFriend();
        inputRow.AddChild(_searchInput);

        _addBtn = UIHelper.MakeButton("Add", UIHelper.Primary, 14);
        _addBtn.CustomMinimumSize = new Vector2(72, 46);
        _addBtn.Pressed += () => _ = AddFriend();
        inputRow.AddChild(_addBtn);

        // ── Leaderboard shortcut ──────────────────────────
        var lbBtn = UIHelper.MakeButton("🏆 View Leaderboard", new Color("#F3F4FF"), 14);
        lbBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        lbBtn.Pressed += () => NavigationManager.Instance.GoTo("leaderboard");
        main.AddChild(lbBtn);

        // ── Friends list ──────────────────────────────────
        main.AddChild(UIHelper.MakeLabel("Your Study Buddies", 16, UIHelper.Primary, true));

        _emptyLabel = UIHelper.MakeLabel(
            "No friends yet! Add someone by username to compare progress. 🦆",
            14, UIHelper.TextMuted);
        _emptyLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _emptyLabel.AutowrapMode = TextServer.AutowrapMode.Word;
        _emptyLabel.Visible = false;
        main.AddChild(_emptyLabel);

        _friendList = new VBoxContainer();
        _friendList.AddThemeConstantOverride("separation", 10);
        main.AddChild(_friendList);

        var bottomSpacer = new Control(); bottomSpacer.CustomMinimumSize = new Vector2(0, 24);
        main.AddChild(bottomSpacer);
    }

    // ── Actions ───────────────────────────────────────────

    private async Task AddFriend()
    {
        var username = _searchInput.Text.Trim();
        if (string.IsNullOrEmpty(username))
        {
            ToastNotification.Show(GetTree(), "Enter a username.", ToastNotification.ToastType.Error);
            return;
        }

        _addBtn.Disabled = true; _addBtn.Text = "Adding...";
        var resp = await ApiManager.Instance.AddFriend(username);
        _addBtn.Disabled = false; _addBtn.Text = "Add";

        if (resp != null)
        {
            _searchInput.Text = "";
            AudioManager.Instance?.PlaySound("success");
            ToastNotification.Show(GetTree(), $"🦆 {username} is now your study buddy!", ToastNotification.ToastType.Success);
            await LoadFriends();
        }
        else
        {
            ToastNotification.Show(GetTree(), "Could not add friend. Check the username.", ToastNotification.ToastType.Error);
        }
    }

    private async Task LoadFriends()
    {
        _loading = LoadingOverlay.Create("Loading friends...");
        AddChild(_loading);

        var resp = await ApiManager.Instance.GetFriends();
        _loading?.Hide(); _loading = null;

        _friendList.QueueFreeChildren();

        if (resp == null)
        {
            _emptyLabel.Visible = true;
            return;
        }

        var data = ApiManager.GetData(resp);
        if (data == null || !data.TryGetValue("friends", out var raw))
        {
            _emptyLabel.Visible = true;
            return;
        }

        List<FriendEntry> friends = null;
        if (raw is JsonElement el)
            friends = JsonSerializer.Deserialize<List<FriendEntry>>(el.GetRawText());

        if (friends == null || friends.Count == 0)
        {
            _emptyLabel.Visible = true;
            return;
        }

        _emptyLabel.Visible = false;
        foreach (var f in friends)
            _friendList.AddChild(BuildFriendCard(f));
    }

    private Panel BuildFriendCard(FriendEntry f)
    {
        var card = new Panel();
        card.CustomMinimumSize = new Vector2(0, 80);
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());

        var hbox = new HBoxContainer();
        hbox.SetAnchorsPreset(LayoutPreset.FullRect);
        hbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(hbox);

        // Duck emoji
        string emoji = f.Duck?.Stage switch
        {
            "baby"      => "🐣",
            "young"     => "🐥",
            "legendary" => "👑🦆",
            _           => "🦆",
        };
        var duckLbl = new Label(); duckLbl.Text = emoji;
        duckLbl.AddThemeFontSizeOverride("font_size", 36);
        hbox.AddChild(duckLbl);

        // Info
        var info = new VBoxContainer();
        info.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        info.Alignment = BoxContainer.AlignmentMode.Center;
        info.AddChild(UIHelper.MakeLabel(f.Username, 16, UIHelper.TextPrimary, true));

        var duckLevel = f.Duck?.Level ?? 1;
        var stage     = f.Duck?.Stage ?? "baby";
        float hours   = f.TotalMinutes / 60f;
        info.AddChild(UIHelper.MakeLabel(
            $"Level {duckLevel} {stage} • {hours:F1}h studied",
            12, UIHelper.TextMuted));
        hbox.AddChild(info);

        // Streak
        var streakCol = new VBoxContainer();
        streakCol.Alignment = BoxContainer.AlignmentMode.Center;
        var streakLbl = UIHelper.MakeLabel($"🔥 {f.Streak?.Current ?? 0}", 16, new Color("#F59E0B"), true);
        streakLbl.HorizontalAlignment = HorizontalAlignment.Center;
        streakCol.AddChild(streakLbl);
        var streakSub = UIHelper.MakeLabel("streak", 10, UIHelper.TextMuted);
        streakSub.HorizontalAlignment = HorizontalAlignment.Center;
        streakCol.AddChild(streakSub);
        hbox.AddChild(streakCol);

        return card;
    }
}

// ── DTOs ──────────────────────────────────────────────────
public class FriendEntry
{
    public string       Id           { get; set; }
    public string       Username     { get; set; }
    public DuckStats    Duck         { get; set; }
    public StreakData   Streak       { get; set; }
    public float        TotalMinutes { get; set; }
}
