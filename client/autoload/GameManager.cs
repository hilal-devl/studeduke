using Godot;
using System;
using System.Text.Json;
using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// GameManager — Global game state: duck, study stats, streak, subjects cache.
/// Autoloaded singleton. Access via: GameManager.Instance
/// </summary>
public partial class GameManager : Node
{
    public static GameManager Instance { get; private set; }

    // ── Duck State ────────────────────────────────────────
    public DuckStats Duck { get; private set; } = new();

    // ── Study Stats ───────────────────────────────────────
    public StudyStatsData StudyStats { get; private set; } = new();
    public StreakData Streak { get; private set; } = new();

    // ── Subjects cache ────────────────────────────────────
    public List<SubjectData> Subjects { get; private set; } = new();

    // ── Weekly chart data (last 7 days) ───────────────────
    public List<WeeklyDayData> WeeklyData { get; private set; } = new();

    // ── Motivational message from server ─────────────────
    public string MotivationalMessage { get; private set; } = "Every minute counts! 🦆";

    // ── Signals ───────────────────────────────────────────
    [Signal] public delegate void DuckUpdatedEventHandler();
    [Signal] public delegate void LevelUpEventHandler(int newLevel, string newStage);
    [Signal] public delegate void SessionCompletedEventHandler(int xpEarned);
    [Signal] public delegate void DataRefreshedEventHandler();

    // ── Lifecycle ─────────────────────────────────────────
    public override void _Ready() => Instance = this;

    // ── Load from backend ─────────────────────────────────

    public async Task LoadDashboard()
    {
        var resp = await ApiManager.Instance.GetDashboard();
        if (resp == null) return;

        var data = ApiManager.GetData(resp);
        if (data == null) return;

        ParseDuck(data);
        ParseStudyStats(data);
        ParseStreak(data);
        ParseWeeklyData(data);
        ParseMotivation(data);
        EmitSignal(SignalName.DataRefreshed);
    }

    public async Task LoadSubjects()
    {
        var resp = await ApiManager.Instance.GetSubjects();
        if (resp == null) return;

        var data = ApiManager.GetData(resp);
        if (data == null || !data.TryGetValue("subjects", out var subjRaw)) return;

        if (subjRaw is JsonElement el)
        {
            Subjects = JsonSerializer.Deserialize<List<SubjectData>>(el.GetRawText())
                       ?? new List<SubjectData>();
        }
    }

    public async Task CompleteSession(string subjectId, int durationMinutes, string notes = "")
    {
        var resp = await ApiManager.Instance.CompleteSession(subjectId, durationMinutes, notes);
        if (resp == null) return;

        var data = ApiManager.GetData(resp);
        if (data == null) return;

        int xpEarned = 0;
        bool didLevelUp = false;
        int newLevel = Duck.Level;
        string newStage = Duck.Stage;

        if (data.TryGetValue("xpEarned",    out var x) && x is JsonElement xe) xpEarned  = xe.GetInt32();
        if (data.TryGetValue("didLevelUp",  out var l) && l is JsonElement le) didLevelUp = le.GetBoolean();
        if (data.TryGetValue("newLevel",    out var nl) && nl is JsonElement nle) newLevel = nle.GetInt32();
        if (data.TryGetValue("newStage",    out var ns) && ns is JsonElement nse) newStage = nse.GetString();

        ParseDuck(data);
        ParseStreak(data);

        EmitSignal(SignalName.SessionCompleted, xpEarned);
        if (didLevelUp) EmitSignal(SignalName.LevelUp, newLevel, newStage);
        EmitSignal(SignalName.DuckUpdated);
    }

    public void ClearState()
    {
        Duck = new DuckStats();
        StudyStats = new StudyStatsData();
        Streak = new StreakData();
        Subjects.Clear();
        WeeklyData.Clear();
        MotivationalMessage = "Every minute counts! 🦆";
    }

    // ── Helpers ───────────────────────────────────────────

    private void ParseWeeklyData(Dictionary<string, object> data)
    {
        if (!data.TryGetValue("weeklyData", out var raw)) return;
        if (raw is JsonElement el)
            WeeklyData = JsonSerializer.Deserialize<List<WeeklyDayData>>(el.GetRawText()) ?? new();
    }

    private void ParseMotivation(Dictionary<string, object> data)
    {
        if (data.TryGetValue("motivationalMessage", out var raw) && raw is JsonElement el)
            MotivationalMessage = el.GetString() ?? MotivationalMessage;
    }

    private void ParseDuck(Dictionary<string, object> data)
    {
        if (!data.TryGetValue("duck", out var duckRaw)) return;
        if (duckRaw is JsonElement el)
            Duck = JsonSerializer.Deserialize<DuckStats>(el.GetRawText()) ?? new DuckStats();
        EmitSignal(SignalName.DuckUpdated);
    }

    private void ParseStudyStats(Dictionary<string, object> data)
    {
        if (!data.TryGetValue("studyStats", out var raw)) return;
        if (raw is JsonElement el)
            StudyStats = JsonSerializer.Deserialize<StudyStatsData>(el.GetRawText()) ?? new StudyStatsData();
    }

    private void ParseStreak(Dictionary<string, object> data)
    {
        if (!data.TryGetValue("streak", out var raw)) return;
        if (raw is JsonElement el)
            Streak = JsonSerializer.Deserialize<StreakData>(el.GetRawText()) ?? new StreakData();
    }

    // ── Duck stage label ──────────────────────────────────
    public static string GetStageLabel(string stage) => stage switch
    {
        "baby"      => "Baby Duck 🐣",
        "young"     => "Young Duck 🐥",
        "teen"      => "Teen Duck 🦆",
        "adult"     => "Adult Duck 🦆✨",
        "legendary" => "Legendary Duck 👑",
        _           => "Duck 🦆",
    };
}

// ── DTOs ──────────────────────────────────────────────────

public class DuckStats
{
    public int    Level           { get; set; } = 1;
    public int    Xp              { get; set; } = 0;
    public float  TotalStudyHours { get; set; } = 0;
    public int    Happiness       { get; set; } = 100;
    public int    Energy          { get; set; } = 100;
    public int    StreakDays       { get; set; } = 0;
    public string Stage           { get; set; } = "baby";
}

public class StudyStatsData
{
    public int TotalSessions  { get; set; }
    public int TotalMinutes   { get; set; }
    public int TodaySessions  { get; set; }
    public int TodayMinutes   { get; set; }
    public int WeeklyMinutes  { get; set; }
}

public class StreakData
{
    public int Current { get; set; }
    public int Longest { get; set; }
}

public class SubjectData
{
    public string Id           { get; set; }
    public string Name         { get; set; }
    public string Difficulty   { get; set; }
    public string Preference   { get; set; }
    public float  WeeklyHours  { get; set; }
    public string Color        { get; set; } = "#7EC8E3";
    public string Icon         { get; set; } = "📚";
}

public class WeeklyDayData
{
    public string Date     { get; set; }
    public string DayName  { get; set; }
    public float  Minutes  { get; set; }
    public int    Sessions { get; set; }
}
