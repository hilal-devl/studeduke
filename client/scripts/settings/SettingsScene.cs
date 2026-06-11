using Godot;

public partial class SettingsScene : Control
{
    private HSlider  _masterSlider, _musicSlider;
    private CheckBox _muteToggle;
    private LineEdit _serverUrlInput;
    private Label    _versionLabel;

    public override void _Ready() => BuildUI();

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

        // Header
        var hdr = new HBoxContainer();
        hdr.AddChild(UIHelper.MakeLabel("⚙️ Settings", 22, UIHelper.Primary, true));
        var sp = new Control(); sp.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        hdr.AddChild(sp);
        var back = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 13);
        back.AddThemeColorOverride("font_color", UIHelper.Primary);
        back.Pressed += () => NavigationManager.Instance.GoBack();
        hdr.AddChild(back);
        main.AddChild(hdr);

        // ── Audio Card ────────────────────────────────────
        var audioCard = new Panel();
        audioCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        main.AddChild(audioCard);

        var audioVbox = new VBoxContainer();
        audioVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        audioVbox.AddThemeConstantOverride("separation", 14);
        audioCard.AddChild(audioVbox);

        audioVbox.AddChild(UIHelper.MakeLabel("🔊 Audio", 17, UIHelper.Primary, true));

        _muteToggle = new CheckBox(); _muteToggle.Text = "Mute all sounds";
        _muteToggle.ButtonPressed = AudioManager.Instance?.IsMuted ?? false;
        _muteToggle.Toggled += (on) => { AudioManager.Instance?.SetMuted(on); };
        audioVbox.AddChild(_muteToggle);

        audioVbox.AddChild(UIHelper.MakeLabel("Music Volume", 13, UIHelper.TextMuted));
        _musicSlider = new HSlider(); _musicSlider.MinValue = 0; _musicSlider.MaxValue = 1; _musicSlider.Step = 0.05;
        _musicSlider.Value = 0.6;
        _musicSlider.CustomMinimumSize = new Vector2(0, 32);
        _musicSlider.ValueChanged += (v) => AudioManager.Instance?.SetMusicVolume((float)v);
        audioVbox.AddChild(_musicSlider);

        // ── Server Card ───────────────────────────────────
        var serverCard = new Panel();
        serverCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        main.AddChild(serverCard);

        var serverVbox = new VBoxContainer();
        serverVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        serverVbox.AddThemeConstantOverride("separation", 12);
        serverCard.AddChild(serverVbox);

        serverVbox.AddChild(UIHelper.MakeLabel("🌐 Server", 17, UIHelper.Primary, true));
        serverVbox.AddChild(UIHelper.MakeLabel("API Base URL", 13, UIHelper.TextMuted));

        _serverUrlInput = new LineEdit();
        _serverUrlInput.Text = ApiManager.Instance?.BaseUrl ?? "http://localhost:3000/api";
        _serverUrlInput.CustomMinimumSize = new Vector2(0, 46);
        _serverUrlInput.AddThemeStyleboxOverride("normal", UIHelper.InputStyle());
        _serverUrlInput.AddThemeStyleboxOverride("focus",  UIHelper.InputStyle(true));
        serverVbox.AddChild(_serverUrlInput);

        var saveUrlBtn = UIHelper.MakeButton("Save URL", UIHelper.Primary, 14);
        saveUrlBtn.Pressed += () =>
        {
            if (ApiManager.Instance != null)
                ApiManager.Instance.BaseUrl = _serverUrlInput.Text.Trim();
            ToastNotification.Show(GetTree(), "Server URL saved!", ToastNotification.ToastType.Success);
        };
        serverVbox.AddChild(saveUrlBtn);

        // ── Account Card ──────────────────────────────────
        var accountCard = new Panel();
        accountCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        main.AddChild(accountCard);

        var accountVbox = new VBoxContainer();
        accountVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        accountVbox.AddThemeConstantOverride("separation", 12);
        accountCard.AddChild(accountVbox);

        accountVbox.AddChild(UIHelper.MakeLabel("👤 Account", 17, UIHelper.Primary, true));

        var user = AuthManager.Instance.CurrentUser;
        if (user != null)
        {
            accountVbox.AddChild(UIHelper.MakeLabel($"Username: {user.Username}", 14, UIHelper.TextPrimary));
            accountVbox.AddChild(UIHelper.MakeLabel($"Email: {user.Email}", 14, UIHelper.TextMuted));
        }

        var logoutBtn = UIHelper.MakeButton("🚪 Logout", UIHelper.Danger, 15);
        logoutBtn.CustomMinimumSize = new Vector2(0, 50);
        logoutBtn.Pressed += () => AuthManager.Instance.Logout();
        accountVbox.AddChild(logoutBtn);

        // ── Version ───────────────────────────────────────
        _versionLabel = UIHelper.MakeLabel("StudyDuck v1.0.0 — Made with 🦆 & ❤️", 12, UIHelper.TextMuted);
        _versionLabel.HorizontalAlignment = HorizontalAlignment.Center;
        main.AddChild(_versionLabel);
    }
}
