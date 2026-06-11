using Godot;
using System.Threading.Tasks;

/// <summary>
/// LoginScene — Handles user login with validation and loading state.
/// </summary>
public partial class LoginScene : Control
{
    private LineEdit _emailInput;
    private LineEdit _passwordInput;
    private Button _loginBtn;
    private Button _registerBtn;
    private Label  _errorLabel;
    private LoadingOverlay _loading;

    public override void _Ready()
    {
        BuildUI();
        // Auto-validate session if token exists
        if (AuthManager.Instance.IsLoggedIn)
            _ = TryAutoLogin();
    }

    private void BuildUI()
    {
        // ── Root background ───────────────────────────────
        var bg = new Panel();
        bg.SetAnchorsPreset(LayoutPreset.FullRect);
        var bgStyle = new StyleBoxFlat();
        bgStyle.BgColor = UIHelper.Background;
        bg.AddThemeStyleboxOverride("panel", bgStyle);
        AddChild(bg);

        // ── Scroll container for mobile ───────────────────
        var scroll = new ScrollContainer();
        scroll.SetAnchorsPreset(LayoutPreset.FullRect);
        scroll.HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled;
        bg.AddChild(scroll);

        var vbox = new VBoxContainer();
        vbox.SetAnchorsPreset(LayoutPreset.TopWide);
        vbox.CustomMinimumSize = new Vector2(0, 600);
        vbox.OffsetLeft = 28; vbox.OffsetRight = -28;
        vbox.OffsetTop  = 60;
        vbox.AddThemeConstantOverride("separation", 16);
        scroll.AddChild(vbox);

        // ── Duck Header ───────────────────────────────────
        var duckLbl = new Label();
        duckLbl.Text = "🦆";
        duckLbl.AddThemeFontSizeOverride("font_size", 72);
        duckLbl.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(duckLbl);

        var titleLbl = UIHelper.MakeLabel("StudyDuck", 30, UIHelper.Primary, true);
        titleLbl.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(titleLbl);

        var tagLbl = UIHelper.MakeLabel("Study. Level up. Evolve. 🎓", 14, UIHelper.TextMuted);
        tagLbl.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(tagLbl);

        // ── Spacer ────────────────────────────────────────
        var spacer = new Control(); spacer.CustomMinimumSize = new Vector2(0, 20);
        vbox.AddChild(spacer);

        // ── Card ──────────────────────────────────────────
        var card = new Panel();
        card.AddThemeStyleboxOverride("panel", UIHelper.CardStyle());
        vbox.AddChild(card);

        var cardVbox = new VBoxContainer();
        cardVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        cardVbox.AddThemeConstantOverride("separation", 14);
        card.AddChild(cardVbox);

        cardVbox.AddChild(UIHelper.MakeLabel("Email", 13, UIHelper.TextMuted));
        _emailInput = new LineEdit();
        _emailInput.PlaceholderText = "you@example.com";
        _emailInput.CustomMinimumSize = new Vector2(0, 48);
        _emailInput.AddThemeStyleboxOverride("normal",  UIHelper.InputStyle(false));
        _emailInput.AddThemeStyleboxOverride("focus",   UIHelper.InputStyle(true));
        _emailInput.AddThemeFontSizeOverride("font_size", 15);
        cardVbox.AddChild(_emailInput);

        cardVbox.AddChild(UIHelper.MakeLabel("Password", 13, UIHelper.TextMuted));
        _passwordInput = new LineEdit();
        _passwordInput.PlaceholderText = "••••••••";
        _passwordInput.Secret = true;
        _passwordInput.CustomMinimumSize = new Vector2(0, 48);
        _passwordInput.AddThemeStyleboxOverride("normal", UIHelper.InputStyle(false));
        _passwordInput.AddThemeStyleboxOverride("focus",  UIHelper.InputStyle(true));
        _passwordInput.AddThemeFontSizeOverride("font_size", 15);
        cardVbox.AddChild(_passwordInput);

        // Error label
        _errorLabel = UIHelper.MakeLabel("", 13, UIHelper.Danger);
        _errorLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _errorLabel.Visible = false;
        cardVbox.AddChild(_errorLabel);

        // Login button
        _loginBtn = UIHelper.MakeButton("Login 🦆", UIHelper.Primary, 16);
        _loginBtn.CustomMinimumSize = new Vector2(0, 52);
        _loginBtn.Pressed += () => _ = OnLoginPressed();
        cardVbox.AddChild(_loginBtn);

        // Register link
        _registerBtn = UIHelper.MakeButton("Don't have an account? Register", new Color("#F3F4FF"), 14);
        _registerBtn.AddThemeColorOverride("font_color", UIHelper.Primary);
        _registerBtn.Pressed += () => NavigationManager.Instance.GoTo("register");
        vbox.AddChild(_registerBtn);

        // Enter key triggers login
        _passwordInput.TextSubmitted += (_) => _ = OnLoginPressed();
    }

    // ── Actions ───────────────────────────────────────────

    private async Task OnLoginPressed()
    {
        var email    = _emailInput.Text.Trim();
        var password = _passwordInput.Text;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            ShowError("Please fill in all fields.");
            return;
        }
        if (!email.Contains('@'))
        {
            ShowError("Please enter a valid email.");
            return;
        }

        SetLoading(true);
        bool ok = await AuthManager.Instance.Login(email, password);
        SetLoading(false);

        if (ok)
        {
            AudioManager.Instance?.PlaySound("success");
            NavigationManager.Instance.GoTo("dashboard", false);
        }
        else
        {
            ShowError("Invalid email or password.");
            AudioManager.Instance?.PlaySound("error");
        }
    }

    private async Task TryAutoLogin()
    {
        SetLoading(true);
        bool valid = await AuthManager.Instance.ValidateSession();
        SetLoading(false);
        if (valid)
            NavigationManager.Instance.GoTo("dashboard", false);
    }

    private void ShowError(string msg)
    {
        _errorLabel.Text = msg;
        _errorLabel.Visible = true;
    }

    private void SetLoading(bool loading)
    {
        _loginBtn.Disabled = loading;
        _loginBtn.Text = loading ? "Logging in..." : "Login 🦆";
        if (loading) { _loading = LoadingOverlay.Create(); AddChild(_loading); }
        else { _loading?.Hide(); _loading = null; }
    }
}
