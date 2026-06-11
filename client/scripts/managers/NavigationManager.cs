using Godot;
using System.Collections.Generic;

/// <summary>
/// NavigationManager — Scene router with history stack and transition animations.
/// Call NavigationManager.Instance.GoTo("dashboard") etc.
/// </summary>
public partial class NavigationManager : Node
{
    public static NavigationManager Instance { get; private set; }

    private readonly Dictionary<string, string> _scenes = new()
    {
        ["login"]       = "res://scenes/auth/LoginScene.tscn",
        ["register"]    = "res://scenes/auth/RegisterScene.tscn",
        ["dashboard"]   = "res://scenes/dashboard/DashboardScene.tscn",
        ["duck"]        = "res://scenes/duck/DuckScene.tscn",
        ["subjects"]    = "res://scenes/subjects/SubjectsScene.tscn",
        ["study_plan"]  = "res://scenes/study/StudyPlanScene.tscn",
        ["study"]       = "res://scenes/study/StudySessionScene.tscn",
        ["progress"]    = "res://scenes/study/ProgressScene.tscn",
        ["leaderboard"] = "res://scenes/social/LeaderboardScene.tscn",
        ["friends"]     = "res://scenes/social/FriendsScene.tscn",
        ["settings"]    = "res://scenes/settings/SettingsScene.tscn",
    };

    private readonly Stack<string> _history = new();
    private string _current = "";

    [Signal] public delegate void SceneChangedEventHandler(string sceneName);

    public override void _Ready() => Instance = this;

    public void GoTo(string sceneName, bool addToHistory = true)
    {
        if (!_scenes.TryGetValue(sceneName, out var path))
        {
            GD.PrintErr($"[Nav] Unknown scene: {sceneName}");
            return;
        }
        if (addToHistory && !string.IsNullOrEmpty(_current))
            _history.Push(_current);

        _current = sceneName;
        AudioManager.Instance?.PlaySound("click");
        GetTree().ChangeSceneToFile(path);
        EmitSignal(SignalName.SceneChanged, sceneName);
    }

    public void GoBack()
    {
        if (_history.Count == 0) { GoTo("dashboard", false); return; }
        var prev = _history.Pop();
        _current = prev;
        if (_scenes.TryGetValue(prev, out var path))
            GetTree().ChangeSceneToFile(path);
    }

    public bool CanGoBack => _history.Count > 0;
    public string Current => _current;
}
