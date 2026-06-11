using Godot;
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// OfflineCacheManager — Stores failed study sessions locally and syncs when online.
/// Autoload this or call from GameManager. Persists queue in user:// storage.
/// </summary>
public partial class OfflineCacheManager : Node
{
    public static OfflineCacheManager Instance { get; private set; }

    private const string CACHE_PATH = "user://offline_queue.json";
    private const int    MAX_QUEUE  = 100;
    private const float  SYNC_INTERVAL_SECS = 60f;

    private List<OfflineSession> _queue = new();
    private float _syncTimer = 0f;
    private bool  _isSyncing = false;

    [Signal] public delegate void SyncStartedEventHandler(int count);
    [Signal] public delegate void SyncCompleteEventHandler(int synced, int failed);

    public int QueuedCount => _queue.Count;
    public bool HasQueued  => _queue.Count > 0;

    // ── Lifecycle ─────────────────────────────────────────
    public override void _Ready()
    {
        Instance = this;
        LoadQueue();
        GD.Print($"[OfflineCache] Loaded {_queue.Count} queued sessions.");
    }

    public override void _Process(double delta)
    {
        if (!HasQueued || _isSyncing) return;
        _syncTimer += (float)delta;
        if (_syncTimer >= SYNC_INTERVAL_SECS)
        {
            _syncTimer = 0f;
            _ = TrySyncAll();
        }
    }

    // ── Public API ────────────────────────────────────────

    /// <summary>
    /// Queue a session for later sync (called when server is unreachable).
    /// </summary>
    public void Enqueue(string subjectId, string subjectName, int durationMinutes,
                        string difficulty = "medium", string notes = "")
    {
        if (_queue.Count >= MAX_QUEUE)
        {
            GD.PrintErr("[OfflineCache] Queue full — dropping oldest entry.");
            _queue.RemoveAt(0);
        }

        _queue.Add(new OfflineSession
        {
            Id              = Guid.NewGuid().ToString(),
            SubjectId       = subjectId,
            SubjectName     = subjectName,
            DurationMinutes = durationMinutes,
            Difficulty      = difficulty,
            Notes           = notes,
            QueuedAt        = DateTime.UtcNow.ToString("O"),
        });

        SaveQueue();
        GD.Print($"[OfflineCache] Queued session for '{subjectName}'. Total: {_queue.Count}");
    }

    /// <summary>
    /// Attempt to sync all queued sessions with the backend.
    /// </summary>
    public async Task TrySyncAll()
    {
        if (_isSyncing || !HasQueued) return;
        if (!AuthManager.Instance.IsLoggedIn) return;

        _isSyncing = true;
        int synced = 0, failed = 0;
        EmitSignal(SignalName.SyncStarted, _queue.Count);

        var toProcess = new List<OfflineSession>(_queue);

        foreach (var session in toProcess)
        {
            try
            {
                var resp = await ApiManager.Instance.CompleteSession(
                    session.SubjectId,
                    session.DurationMinutes,
                    $"[Offline] {session.Notes}".Trim()
                );

                if (resp != null)
                {
                    _queue.Remove(session);
                    synced++;
                }
                else
                {
                    failed++;
                    break; // Stop if server still unreachable
                }
            }
            catch
            {
                failed++;
                break;
            }
        }

        SaveQueue();
        _isSyncing = false;

        EmitSignal(SignalName.SyncComplete, synced, failed);

        if (synced > 0)
            GD.Print($"[OfflineCache] Synced {synced} sessions. {_queue.Count} remaining.");
    }

    /// <summary>
    /// Clear the entire offline queue (e.g., on logout).
    /// </summary>
    public void ClearQueue()
    {
        _queue.Clear();
        SaveQueue();
    }

    // ── Persistence ───────────────────────────────────────

    private void SaveQueue()
    {
        try
        {
            string json = JsonSerializer.Serialize(_queue);
            using var file = FileAccess.Open(CACHE_PATH, FileAccess.ModeFlags.Write);
            if (file != null) { file.StoreString(json); }
        }
        catch (Exception ex)
        {
            GD.PrintErr("[OfflineCache] Save failed: ", ex.Message);
        }
    }

    private void LoadQueue()
    {
        try
        {
            if (!FileAccess.FileExists(CACHE_PATH)) return;
            using var file = FileAccess.Open(CACHE_PATH, FileAccess.ModeFlags.Read);
            if (file == null) return;
            string json = file.GetAsText();
            if (!string.IsNullOrWhiteSpace(json))
                _queue = JsonSerializer.Deserialize<List<OfflineSession>>(json) ?? new();
        }
        catch (Exception ex)
        {
            GD.PrintErr("[OfflineCache] Load failed: ", ex.Message);
            _queue = new();
        }
    }
}

// ── DTO ───────────────────────────────────────────────────
public class OfflineSession
{
    public string Id              { get; set; }
    public string SubjectId       { get; set; }
    public string SubjectName     { get; set; }
    public int    DurationMinutes { get; set; }
    public string Difficulty      { get; set; }
    public string Notes           { get; set; }
    public string QueuedAt        { get; set; }
}
