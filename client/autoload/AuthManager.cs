using Godot;
using System;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// AuthManager — Manages JWT token, session state, and user identity.
/// Autoloaded singleton. Access via: AuthManager.Instance
/// </summary>
public partial class AuthManager : Node
{
    public static AuthManager Instance { get; private set; }

    // ── State ─────────────────────────────────────────────
    public string Token     { get; private set; } = "";
    public bool IsLoggedIn  => !string.IsNullOrEmpty(Token);
    public UserData CurrentUser { get; private set; }

    // ── Signals ───────────────────────────────────────────
    [Signal] public delegate void LoggedInEventHandler(string username);
    [Signal] public delegate void LoggedOutEventHandler();
    [Signal] public delegate void AuthErrorEventHandler(string message);

    // ── Config ────────────────────────────────────────────
    private const string CONFIG_PATH = "user://auth.cfg";
    private ConfigFile _cfg = new();

    // ── Lifecycle ─────────────────────────────────────────
    public override void _Ready()
    {
        Instance = this;
        LoadTokenFromDisk();
    }

    // ── Auth Actions ──────────────────────────────────────

    public async Task<bool> Login(string email, string password)
    {
        var resp = await ApiManager.Instance.Login(email, password);
        if (resp == null)
        {
            EmitSignal(SignalName.AuthError, "Login failed. Check your connection.");
            return false;
        }
        return ProcessAuthResponse(resp);
    }

    public async Task<bool> Register(string username, string email, string password)
    {
        var resp = await ApiManager.Instance.Register(username, email, password);
        if (resp == null)
        {
            EmitSignal(SignalName.AuthError, "Registration failed.");
            return false;
        }
        return ProcessAuthResponse(resp);
    }

    public void Logout()
    {
        Token = "";
        CurrentUser = null;
        _cfg.SetValue("session", "token", "");
        _cfg.Save(CONFIG_PATH);
        GameManager.Instance?.ClearState();
        EmitSignal(SignalName.LoggedOut);

        // Navigate to login
        GetTree().ChangeSceneToFile("res://scenes/auth/LoginScene.tscn");
    }

    public async Task<bool> ValidateSession()
    {
        if (!IsLoggedIn) return false;
        var resp = await ApiManager.Instance.GetMe();
        if (resp == null)
        {
            Logout();
            return false;
        }
        var data = ApiManager.GetData(resp);
        if (data != null) ParseUser(data);
        return true;
    }

    // ── Helpers ───────────────────────────────────────────

    private bool ProcessAuthResponse(Dictionary<string, object> resp)
    {
        try
        {
            var data = ApiManager.GetData(resp);
            if (data == null) return false;

            if (data.TryGetValue("token", out var tok))
                Token = tok.ToString();

            if (data.TryGetValue("user", out var userRaw) && userRaw is JsonElement userEl)
            {
                var userDict = JsonSerializer.Deserialize<Dictionary<string, object>>(userEl.GetRawText());
                ParseUser(userDict);
            }

            SaveTokenToDisk();
            EmitSignal(SignalName.LoggedIn, CurrentUser?.Username ?? "");
            return true;
        }
        catch (Exception ex)
        {
            GD.PrintErr("[AuthManager] ParseAuthResponse: ", ex.Message);
            return false;
        }
    }

    private void ParseUser(Dictionary<string, object> userDict)
    {
        if (userDict == null) return;
        CurrentUser = new UserData
        {
            Id       = userDict.TryGetValue("_id",      out var id)  ? id.ToString()       : "",
            Username = userDict.TryGetValue("username", out var un)  ? un.ToString()       : "",
            Email    = userDict.TryGetValue("email",    out var em)  ? em.ToString()       : "",
        };
    }

    private void SaveTokenToDisk()
    {
        _cfg.SetValue("session", "token", Token);
        _cfg.Save(CONFIG_PATH);
    }

    private void LoadTokenFromDisk()
    {
        if (_cfg.Load(CONFIG_PATH) == Error.Ok)
            Token = (string)_cfg.GetValue("session", "token", "");
    }
}

// ── User Data DTO ──────────────────────────────────────
public class UserData
{
    public string Id       { get; set; }
    public string Username { get; set; }
    public string Email    { get; set; }
}
