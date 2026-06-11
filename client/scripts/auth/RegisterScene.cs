using Godot;
using System.Threading.Tasks;

public partial class RegisterScene : Control
{
    private LineEdit _usernameInput, _emailInput, _passwordInput, _confirmInput;
    private Button   _registerBtn, _backBtn;
    private Label    _errorLabel;
    private LoadingOverlay _loading;

    public override void _Ready() => BuildUI();

    private void BuildUI()
    {
        var bg = new Panel();
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        var s = new StyleBoxFlat(); s.BgColor = UIHelper.Background;
        bg.AddThemeStyleboxOverride("panel", s);
        AddChild(bg);

        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        bg.AddChild(scroll);

        var vbox = new VBoxContainer();
        vbox.CustomMinimumSize = new Vector2(0, 700);
        vbox.OffsetLeft = 28; vbox.OffsetRight = -28; vbox.OffsetTop = 50;
        vbox.AddThemeConstantOverride("separation", 14);
        scroll.AddChild(vbox);

        // Back button
        _backBtn = UIHelper.MakeButton("← Back", new Color("#F3F4FF"), 14);
        _backBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        _backBtn.Pressed += () => NavigationManager.Instance.GoBack();
        vbox.AddChild(_backBtn);

        // Header
        var header = UIHelper.MakeLabel("🐣  Create Account", 26, UIHelper.Primary, true);
        header.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(header);

        var sub = UIHelper.MakeLabel("Start your duck's journey!", 14, UIHelper.TextMuted);
        sub.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(sub);

        // Card
        var card = new Panel();
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        vbox.AddChild(card);

        var cvbox = new VBoxContainer();
        cvbox.SetAnchorsPreset(LayoutPreset.FullRect);
        cvbox.AddThemeConstantOverride("separation", 12);
        card.AddChild(cvbox);

        _usernameInput = AddField(cvbox, "Username", "e.g. StudyHero");
        _emailInput    = AddField(cvbox, "Email",    "you@example.com");
        _passwordInput = AddField(cvbox, "Password", "Min. 6 characters", secret: true);
        _confirmInput  = AddField(cvbox, "Confirm Password", "Repeat password", secret: true);

        _errorLabel = UIHelper.MakeLabel("", 13, UIHelper.Danger);
        _errorLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _errorLabel.Visible = false;
        cvbox.AddChild(_errorLabel);

        _registerBtn = UIHelper.MakeButton("Create My Duck 🐣", UIHelper.Success, 16);
        _registerBtn.CustomMinimumSize = new Vector2(0, 52);
        _registerBtn.Pressed += () => _ = OnRegisterPressed();
        cvbox.AddChild(_registerBtn);
    }

    private LineEdit AddField(VBoxContainer parent, string label, string placeholder, bool secret = false)
    {
        parent.AddChild(UIHelper.MakeLabel(label, 13, UIHelper.TextMuted));
        var input = new LineEdit();
        input.PlaceholderText = placeholder;
        input.Secret = secret;
        input.CustomMinimumSize = new Vector2(0, 48);
        input.AddThemeStyleboxOverride("normal", UIHelper.InputStyle());
        input.AddThemeStyleboxOverride("focus",  UIHelper.InputStyle(true));
        input.AddThemeFontSizeOverride("font_size", 15);
        parent.AddChild(input);
        return input;
    }

    private async Task OnRegisterPressed()
    {
        var username = _usernameInput.Text.Trim();
        var email    = _emailInput.Text.Trim();
        var password = _passwordInput.Text;
        var confirm  = _confirmInput.Text;

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) ||
            string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirm))
        { ShowError("Please fill in all fields."); return; }

        if (username.Length < 3)
        { ShowError("Username must be at least 3 characters."); return; }

        if (!email.Contains('@'))
        { ShowError("Please enter a valid email."); return; }

        if (password.Length < 6)
        { ShowError("Password must be at least 6 characters."); return; }

        if (password != confirm)
        { ShowError("Passwords do not match."); return; }

        SetLoading(true);
        bool ok = await AuthManager.Instance.Register(username, email, password);
        SetLoading(false);

        if (ok)
        {
            AudioManager.Instance?.PlaySound("success");
            AudioManager.Instance?.PlayDuckSound("duck_happy");
            ToastNotification.Show(GetTree(), "Welcome! Your duck is ready! 🐣", ToastNotification.ToastType.Success);
            NavigationManager.Instance.GoTo("dashboard", false);
        }
        else
        {
            ShowError("Registration failed. Email or username may already exist.");
            AudioManager.Instance?.PlaySound("error");
        }
    }

    private void ShowError(string msg) { _errorLabel.Text = msg; _errorLabel.Visible = true; }

    private void SetLoading(bool on)
    {
        _registerBtn.Disabled = on;
        _registerBtn.Text = on ? "Creating..." : "Create My Duck 🐣";
        if (on) { _loading = LoadingOverlay.Create("Creating your duck..."); AddChild(_loading); }
        else { _loading?.Hide(); _loading = null; }
    }
}
