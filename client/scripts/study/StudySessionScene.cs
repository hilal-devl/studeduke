using Godot;
using System.Threading.Tasks;

/// <summary>
/// StudySessionScene — Core study timer with standard and Pomodoro modes.
/// Full session lifecycle: countdown → pause/resume → complete → XP reward.
/// </summary>
public partial class StudySessionScene : Control
{
    // ── Timer state ───────────────────────────────────────
    private enum SessionState { Idle, Running, Paused, Break, Completed }
    private SessionState _state = SessionState.Idle;

    private float  _totalSeconds;
    private float  _remainingSeconds;
    private float  _elapsedSeconds;
    private int    _pomodoroCount;
    private bool   _isPomodoroMode;

    // Pomodoro defaults
    private const float POMODORO_WORK_SECS   = 25 * 60f;
    private const float POMODORO_BREAK_SECS  =  5 * 60f;
    private const float POMODORO_LONG_BREAK  = 15 * 60f;

    // ── Subject data ──────────────────────────────────────
    private string _subjectId;
    private string _subjectName;
    private string _difficulty;
    private int    _targetMinutes;

    // ── UI refs ───────────────────────────────────────────
    private Label       _subjectLabel, _timerLabel, _statusLabel, _pomodoroLabel;
    private ProgressBar _sessionBar;
    private Button      _startPauseBtn, _completeBtn, _abandonBtn;
    private Panel       _pomodoroPanel;
    private CheckBox    _pomodoroToggle;
    private Label       _duckMoodLabel;

    private LoadingOverlay _loading;

    public override void _Ready()
    {
        // Load params from launcher
        var p = StudySessionLauncher.Pending;
        if (p != null)
        {
            _subjectId      = p.SubjectId;
            _subjectName    = p.SubjectName;
            _targetMinutes  = p.DurationMinutes;
            _difficulty     = p.Difficulty;
            StudySessionLauncher.Pending = null;
        }
        else
        {
            // Fallback: pick first available subject
            var subj = GameManager.Instance.Subjects;
            if (subj.Count > 0)
            {
                _subjectId     = subj[0].Id;
                _subjectName   = subj[0].Name;
                _difficulty    = subj[0].Difficulty;
                _targetMinutes = 45;
            }
            else
            {
                _subjectName   = "Free Study";
                _targetMinutes = 45;
                _difficulty    = "medium";
            }
        }

        _totalSeconds     = _targetMinutes * 60f;
        _remainingSeconds = _totalSeconds;

        BuildUI();
        UpdateTimerDisplay();
    }

    public override void _Process(double delta)
    {
        if (_state != SessionState.Running && _state != SessionState.Break) return;

        _remainingSeconds -= (float)delta;
        _elapsedSeconds   += (float)delta;

        if (_remainingSeconds <= 0)
        {
            _remainingSeconds = 0;
            OnTimerFinished();
            return;
        }

        UpdateTimerDisplay();

        // Tick sound every minute
        if ((int)_elapsedSeconds % 60 == 0 && (int)_elapsedSeconds > 0)
            AudioManager.Instance?.PlaySound("timer_tick");
    }

    private void BuildUI()
    {
        var root = new Panel();
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        var rs = new StyleBoxFlat(); rs.BgColor = UIHelper.Background;
        root.AddThemeStyleboxOverride("panel", rs);
        AddChild(root);

        var vbox = new VBoxContainer();
        vbox.SetAnchorsPreset(LayoutPreset.FullRect);
        vbox.OffsetLeft = 24; vbox.OffsetRight = -24;
        vbox.OffsetTop = 20; vbox.OffsetBottom = -20;
        vbox.AddThemeConstantOverride("separation", 16);
        root.AddChild(vbox);

        // Back/Abandon
        var topRow = new HBoxContainer();
        _abandonBtn = UIHelper.MakeButton("✕ Abandon", UIHelper.Danger, 13);
        _abandonBtn.Pressed += OnAbandon;
        topRow.AddChild(_abandonBtn);
        var sp = new Control(); sp.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        topRow.AddChild(sp);

        // Pomodoro toggle
        _pomodoroToggle = new CheckBox();
        _pomodoroToggle.Text = "🍅 Pomodoro";
        _pomodoroToggle.AddThemeFontSizeOverride("font_size", 14);
        _pomodoroToggle.Toggled += OnPomodoroToggled;
        topRow.AddChild(_pomodoroToggle);
        vbox.AddChild(topRow);

        // Subject name
        _subjectLabel = UIHelper.MakeLabel(_subjectName, 22, UIHelper.Primary, true);
        _subjectLabel.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(_subjectLabel);

        // Duck mood display
        _duckMoodLabel = new Label(); _duckMoodLabel.Text = "🦆";
        _duckMoodLabel.AddThemeFontSizeOverride("font_size", 64);
        _duckMoodLabel.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(_duckMoodLabel);

        // Status label
        _statusLabel = UIHelper.MakeLabel("Ready to study?", 15, UIHelper.TextMuted);
        _statusLabel.HorizontalAlignment = HorizontalAlignment.Center;
        vbox.AddChild(_statusLabel);

        // Timer card
        var timerCard = new Panel();
        timerCard.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#EDE9FF"), 20));
        timerCard.CustomMinimumSize = new Vector2(0, 130);
        vbox.AddChild(timerCard);

        var timerVbox = new VBoxContainer();
        timerVbox.SetAnchorsPreset(LayoutPreset.FullRect);
        timerVbox.Alignment = BoxContainer.AlignmentMode.Center;
        timerVbox.AddThemeConstantOverride("separation", 10);
        timerCard.AddChild(timerVbox);

        _timerLabel = new Label();
        _timerLabel.Text = FormatTime(_totalSeconds);
        _timerLabel.AddThemeFontSizeOverride("font_size", 56);
        _timerLabel.AddThemeColorOverride("font_color", UIHelper.Primary);
        _timerLabel.HorizontalAlignment = HorizontalAlignment.Center;
        timerVbox.AddChild(_timerLabel);

        _sessionBar = UIHelper.MakeProgressBar(UIHelper.Primary, new Color("#C4B5FD"), 0, _totalSeconds);
        _sessionBar.CustomMinimumSize = new Vector2(0, 10);
        timerVbox.AddChild(_sessionBar);

        // Pomodoro info panel
        _pomodoroPanel = new Panel();
        _pomodoroPanel.AddThemeStyleboxOverride("panel", UIHelper.CardStyle(new Color("#FFF8E7"), 10));
        _pomodoroPanel.Visible = false;
        _pomodoroLabel = UIHelper.MakeLabel("🍅 Pomodoro 1/4 — Work session", 14, new Color("#92400E"));
        _pomodoroLabel.SetAnchorsPreset(LayoutPreset.FullRect);
        _pomodoroLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _pomodoroPanel.AddChild(_pomodoroLabel);
        vbox.AddChild(_pomodoroPanel);

        // Control buttons
        var btnRow = new HBoxContainer();
        btnRow.AddThemeConstantOverride("separation", 12);
        vbox.AddChild(btnRow);

        _startPauseBtn = UIHelper.MakeButton("▶ Start", UIHelper.Primary, 18);
        _startPauseBtn.CustomMinimumSize = new Vector2(0, 60);
        _startPauseBtn.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _startPauseBtn.Pressed += OnStartPause;
        btnRow.AddChild(_startPauseBtn);

        _completeBtn = UIHelper.MakeButton("✓ Complete", UIHelper.Success, 16);
        _completeBtn.CustomMinimumSize = new Vector2(0, 60);
        _completeBtn.SizeFlagsHorizontal = Control.SizeFlags.Expand;
        _completeBtn.Pressed += () => _ = OnComplete();
        btnRow.AddChild(_completeBtn);

        // Spacer
        var spacer = new Control(); spacer.SizeFlagsVertical = Control.SizeFlags.Expand;
        vbox.AddChild(spacer);
    }

    // ── Timer Controls ────────────────────────────────────

    private void OnStartPause()
    {
        AudioManager.Instance?.PlaySound("click");
        switch (_state)
        {
            case SessionState.Idle:
                _state = SessionState.Running;
                _startPauseBtn.Text = "⏸ Pause";
                _statusLabel.Text   = "Focus mode ON 🔥";
                _duckMoodLabel.Text = "📖";
                AudioManager.Instance?.PlayMusic("study");
                break;

            case SessionState.Running:
                _state = SessionState.Paused;
                _startPauseBtn.Text = "▶ Resume";
                _statusLabel.Text   = "Paused — take a breath!";
                _duckMoodLabel.Text = "😴";
                break;

            case SessionState.Paused:
                _state = SessionState.Running;
                _startPauseBtn.Text = "⏸ Pause";
                _statusLabel.Text   = "Welcome back! Keep going 💪";
                _duckMoodLabel.Text = "📖";
                break;
        }
    }

    private void OnTimerFinished()
    {
        AudioManager.Instance?.PlaySound("complete");

        if (_isPomodoroMode && _state == SessionState.Running)
        {
            // Trigger break
            _pomodoroCount++;
            bool isLongBreak = _pomodoroCount % 4 == 0;
            _remainingSeconds = isLongBreak ? POMODORO_LONG_BREAK : POMODORO_BREAK_SECS;
            _totalSeconds     = _remainingSeconds;
            _state            = SessionState.Break;
            _statusLabel.Text = isLongBreak ? "☕ Long break! Well done!" : "🌿 Short break!";
            _duckMoodLabel.Text = "😊";
            _pomodoroLabel.Text = $"🍅 Pomodoro {_pomodoroCount}/4 — {(isLongBreak ? "Long Break" : "Break")}";
            _startPauseBtn.Text = "▶ Continue";
            ToastNotification.Show(GetTree(), $"Pomodoro {_pomodoroCount} done! 🍅 Take a break.", ToastNotification.ToastType.Success);
            return;
        }

        if (_isPomodoroMode && _state == SessionState.Break)
        {
            // Start next pomodoro
            _remainingSeconds = POMODORO_WORK_SECS;
            _totalSeconds     = _remainingSeconds;
            _sessionBar.MaxValue = _totalSeconds;
            _state            = SessionState.Idle;
            _statusLabel.Text = "Break over — ready for next round?";
            _duckMoodLabel.Text = "🦆";
            _startPauseBtn.Text = "▶ Start";
            _pomodoroLabel.Text = $"🍅 Pomodoro {_pomodoroCount + 1}/4 — Work";
            return;
        }

        // Non-pomodoro: timer ended naturally
        _state = SessionState.Completed;
        _statusLabel.Text = "⏱ Time's up! Great work! 🦆";
        _duckMoodLabel.Text = "🎉";
        _startPauseBtn.Disabled = true;
        _ = OnComplete();
    }

    private async Task OnComplete()
    {
        if (_state == SessionState.Idle) return;

        int minutesStudied = Mathf.Max(1, (int)(_elapsedSeconds / 60));
        _state = SessionState.Completed;
        _startPauseBtn.Disabled = true;
        _completeBtn.Disabled   = true;

        _loading = LoadingOverlay.Create("Saving session...");
        AddChild(_loading);

        // Try live sync; fall back to offline queue
        try
        {
            await GameManager.Instance.CompleteSession(
                _subjectId ?? "",
                minutesStudied,
                _isPomodoroMode ? $"Pomodoro session ({_pomodoroCount} rounds)" : ""
            );
        }
        catch
        {
            // Server unreachable — queue for later
            OfflineCacheManager.Instance?.Enqueue(
                _subjectId ?? "", _subjectName, minutesStudied, _difficulty);
            ToastNotification.Show(GetTree(),
                "Offline — session saved locally! 🦆", ToastNotification.ToastType.Info);
        }

        _loading?.Hide(); _loading = null;

        AudioManager.Instance?.PlaySound("success");
        AudioManager.Instance?.PlayMusic("ambient");

        // Brief celebration
        _duckMoodLabel.Text = "🎉🦆🎉";
        _statusLabel.Text   = $"Amazing! {minutesStudied} minutes studied!";

        await ToSignal(GetTree().CreateTimer(1.8f), SceneTreeTimer.SignalName.Timeout);
        NavigationManager.Instance.GoTo("dashboard");
    }

    private void OnAbandon()
    {
        AudioManager.Instance?.PlaySound("click");
        AudioManager.Instance?.PlayMusic("ambient");
        NavigationManager.Instance.GoTo("study_plan");
    }

    private void OnPomodoroToggled(bool enabled)
    {
        _isPomodoroMode = enabled;
        _pomodoroPanel.Visible = enabled;

        if (enabled)
        {
            _remainingSeconds = POMODORO_WORK_SECS;
            _totalSeconds     = POMODORO_WORK_SECS;
            _pomodoroCount    = 0;
            _pomodoroLabel.Text = "🍅 Pomodoro 1/4 — Work session";
        }
        else
        {
            _remainingSeconds = _targetMinutes * 60f;
            _totalSeconds     = _remainingSeconds;
        }

        _sessionBar.MaxValue = _totalSeconds;
        _state = SessionState.Idle;
        _startPauseBtn.Text = "▶ Start";
        _startPauseBtn.Disabled = false;
        UpdateTimerDisplay();
    }

    // ── Helpers ───────────────────────────────────────────

    private void UpdateTimerDisplay()
    {
        _timerLabel.Text = FormatTime(_remainingSeconds);
        float progress = _totalSeconds > 0 ? (_totalSeconds - _remainingSeconds) : 0;
        _sessionBar.MaxValue = _totalSeconds;
        _sessionBar.Value    = progress;

        // Color shifts as time goes down
        if (_remainingSeconds < 60)
            _timerLabel.AddThemeColorOverride("font_color", UIHelper.Danger);
        else if (_remainingSeconds < 300)
            _timerLabel.AddThemeColorOverride("font_color", UIHelper.Accent);
        else
            _timerLabel.AddThemeColorOverride("font_color", UIHelper.Primary);
    }

    private static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, (int)seconds);
        int m = total / 60;
        int s = total % 60;
        return $"{m:D2}:{s:D2}";
    }
}
