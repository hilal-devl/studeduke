using Godot;
using System;
using System.Text;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// ApiManager — Handles all HTTP communication with the StudyDuck backend.
/// Autoloaded singleton. Access via: ApiManager.Instance
/// </summary>
public partial class ApiManager : Node
{
    public static ApiManager Instance { get; private set; }

    // ── Config ────────────────────────────────────────────
    private string _baseUrl = "http://localhost:3000/api";

    // Expose for runtime override (e.g. settings screen)
    public string BaseUrl
    {
        get => _baseUrl;
        set => _baseUrl = value.TrimEnd('/');
    }

    // ── Signals ───────────────────────────────────────────
    [Signal] public delegate void RequestFailedEventHandler(string endpoint, string message);
    [Signal] public delegate void NetworkErrorEventHandler(string message);

    // ── Lifecycle ─────────────────────────────────────────
    public override void _Ready()
    {
        Instance = this;
        // Load saved base URL from config
        var cfg = new ConfigFile();
        if (cfg.Load("user://settings.cfg") == Error.Ok)
        {
            string saved = (string)cfg.GetValue("api", "base_url", _baseUrl);
            if (!string.IsNullOrEmpty(saved)) _baseUrl = saved;
        }
        GD.Print($"[ApiManager] Base URL: {_baseUrl}");
    }

    // ── Core Request ──────────────────────────────────────

    /// <summary>
    /// Perform an authenticated HTTP request and return parsed JSON data.
    /// Returns null on failure.
    /// </summary>
    public async Task<Dictionary<string, object>> RequestAsync(
        string method,
        string endpoint,
        Dictionary<string, object> body = null,
        bool requiresAuth = true)
    {
        var http = new HttpRequest();
        AddChild(http);

        try
        {
            string url = $"{_baseUrl}{endpoint}";
            string[] headers = BuildHeaders(requiresAuth);
            string bodyJson = body != null ? JsonSerializer.Serialize(body) : "";

            var httpMethod = method.ToUpper() switch
            {
                "POST"   => HttpClient.Method.Post,
                "PUT"    => HttpClient.Method.Put,
                "DELETE" => HttpClient.Method.Delete,
                _        => HttpClient.Method.Get,
            };

            Error err = http.Request(url, headers, httpMethod, bodyJson);
            if (err != Error.Ok)
            {
                EmitSignal(SignalName.NetworkError, $"Request error: {err}");
                return null;
            }

            // Await response
            var result = await ToSignal(http, HttpRequest.SignalName.RequestCompleted);
            long statusCode = (long)result[1];
            byte[] responseBody = (byte[])result[3];
            string responseText = Encoding.UTF8.GetString(responseBody);

            var parsed = JsonSerializer.Deserialize<Dictionary<string, object>>(responseText);

            if (statusCode >= 400)
            {
                string msg = GetErrorMessage(parsed);
                GD.PrintErr($"[ApiManager] {method} {endpoint} → {statusCode}: {msg}");
                EmitSignal(SignalName.RequestFailed, endpoint, msg);
                return null;
            }

            return parsed;
        }
        catch (Exception ex)
        {
            GD.PrintErr($"[ApiManager] Exception on {endpoint}: {ex.Message}");
            EmitSignal(SignalName.NetworkError, ex.Message);
            return null;
        }
        finally
        {
            http.QueueFree();
        }
    }

    // ── Convenience Methods ───────────────────────────────

    public Task<Dictionary<string, object>> GetAsync(string endpoint, bool auth = true)
        => RequestAsync("GET", endpoint, null, auth);

    public Task<Dictionary<string, object>> PostAsync(string endpoint, Dictionary<string, object> body, bool auth = true)
        => RequestAsync("POST", endpoint, body, auth);

    public Task<Dictionary<string, object>> PutAsync(string endpoint, Dictionary<string, object> body)
        => RequestAsync("PUT", endpoint, body);

    public Task<Dictionary<string, object>> DeleteAsync(string endpoint)
        => RequestAsync("DELETE", endpoint);

    // ── Auth Endpoints ────────────────────────────────────

    public Task<Dictionary<string, object>> Login(string email, string password)
        => PostAsync("/auth/login", new Dictionary<string, object> { ["email"] = email, ["password"] = password }, false);

    public Task<Dictionary<string, object>> Register(string username, string email, string password)
        => PostAsync("/auth/register", new Dictionary<string, object> { ["username"] = username, ["email"] = email, ["password"] = password }, false);

    public Task<Dictionary<string, object>> GetMe()
        => GetAsync("/auth/me");

    // ── Dashboard ─────────────────────────────────────────
    public Task<Dictionary<string, object>> GetDashboard()
        => GetAsync("/dashboard");

    // ── Subjects ──────────────────────────────────────────
    public Task<Dictionary<string, object>> GetSubjects()
        => GetAsync("/subjects");

    public Task<Dictionary<string, object>> CreateSubject(string name, string difficulty, string preference, float weeklyHours, string color = "#7EC8E3", string icon = "📚")
        => PostAsync("/subjects", new Dictionary<string, object>
        {
            ["name"] = name, ["difficulty"] = difficulty, ["preference"] = preference,
            ["weeklyHours"] = weeklyHours, ["color"] = color, ["icon"] = icon
        });

    public Task<Dictionary<string, object>> DeleteSubject(string id)
        => DeleteAsync($"/subjects/{id}");

    // ── Study ─────────────────────────────────────────────
    public Task<Dictionary<string, object>> CompleteSession(string subjectId, int durationMinutes, string notes = "")
        => PostAsync("/study/complete", new Dictionary<string, object>
        {
            ["subjectId"] = subjectId, ["durationMinutes"] = durationMinutes, ["notes"] = notes
        });

    public Task<Dictionary<string, object>> GetStudyHistory()
        => GetAsync("/study/history");

    public Task<Dictionary<string, object>> GetTodayPlan()
        => GetAsync("/study/today");

    // ── Duck ──────────────────────────────────────────────
    public Task<Dictionary<string, object>> GetDuck()
        => GetAsync("/duck");

    // ── Social ────────────────────────────────────────────
    public Task<Dictionary<string, object>> GetLeaderboard(string type = "xp")
        => GetAsync($"/leaderboard?type={type}");

    public Task<Dictionary<string, object>> AddFriend(string username)
        => PostAsync("/friends/add", new Dictionary<string, object> { ["username"] = username });

    // ── Helpers ───────────────────────────────────────────

    private string[] BuildHeaders(bool includeAuth)
    {
        var headers = new List<string> { "Content-Type: application/json" };
        if (includeAuth)
        {
            string token = AuthManager.Instance?.Token ?? "";
            if (!string.IsNullOrEmpty(token))
                headers.Add($"Authorization: Bearer {token}");
        }
        return headers.ToArray();
    }

    private string GetErrorMessage(Dictionary<string, object> parsed)
    {
        if (parsed != null && parsed.TryGetValue("message", out var msg))
            return msg?.ToString() ?? "Unknown error";
        return "Request failed";
    }

    /// <summary>
    /// Extract the "data" sub-dictionary from a response.
    /// </summary>
    public static Dictionary<string, object> GetData(Dictionary<string, object> response)
    {
        if (response == null) return null;
        if (response.TryGetValue("data", out var data) && data is JsonElement el && el.ValueKind == JsonValueKind.Object)
            return JsonSerializer.Deserialize<Dictionary<string, object>>(el.GetRawText());
        return null;
    }
}
