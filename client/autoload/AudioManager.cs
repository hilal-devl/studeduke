using Godot;
using System.Collections.Generic;

/// <summary>
/// AudioManager — Centralised audio: UI sounds, music, and feedback effects.
/// Autoloaded singleton. Access via: AudioManager.Instance
/// </summary>
public partial class AudioManager : Node
{
    public static AudioManager Instance { get; private set; }

    // ── Players ───────────────────────────────────────────
    private AudioStreamPlayer _musicPlayer;
    private AudioStreamPlayer _sfxPlayer;
    private AudioStreamPlayer _duckPlayer;

    // ── Settings ──────────────────────────────────────────
    private float _masterVolume = 1.0f;
    private float _musicVolume  = 0.6f;
    private float _sfxVolume    = 1.0f;
    private bool  _muted        = false;

    // ── Sound asset paths ─────────────────────────────────
    private readonly Dictionary<string, string> _sounds = new()
    {
        ["click"]       = "res://assets/sounds/click.wav",
        ["success"]     = "res://assets/sounds/success.wav",
        ["level_up"]    = "res://assets/sounds/level_up.wav",
        ["duck_happy"]  = "res://assets/sounds/duck_happy.wav",
        ["duck_quack"]  = "res://assets/sounds/duck_quack.wav",
        ["timer_tick"]  = "res://assets/sounds/timer_tick.wav",
        ["complete"]    = "res://assets/sounds/complete.wav",
        ["error"]       = "res://assets/sounds/error.wav",
    };

    private readonly Dictionary<string, string> _music = new()
    {
        ["ambient"]   = "res://assets/sounds/music_ambient.ogg",
        ["study"]     = "res://assets/sounds/music_study.ogg",
        ["celebrate"] = "res://assets/sounds/music_celebrate.ogg",
    };

    // ── Lifecycle ─────────────────────────────────────────
    public override void _Ready()
    {
        Instance = this;

        _musicPlayer = new AudioStreamPlayer(); _musicPlayer.Bus = "Music";
        _sfxPlayer   = new AudioStreamPlayer(); _sfxPlayer.Bus   = "SFX";
        _duckPlayer  = new AudioStreamPlayer(); _duckPlayer.Bus  = "SFX";

        AddChild(_musicPlayer);
        AddChild(_sfxPlayer);
        AddChild(_duckPlayer);

        LoadSettings();
        PlayMusic("ambient");
    }

    // ── Public API ────────────────────────────────────────

    public void PlaySound(string name)
    {
        if (_muted) return;
        if (!_sounds.TryGetValue(name, out var path)) return;
        if (!ResourceLoader.Exists(path)) return; // graceful: asset may not exist yet

        var stream = ResourceLoader.Load<AudioStream>(path);
        if (stream == null) return;

        _sfxPlayer.Stream = stream;
        _sfxPlayer.VolumeDb = LinearToDb(_sfxVolume * _masterVolume);
        _sfxPlayer.Play();
    }

    public void PlayMusic(string track, bool loop = true)
    {
        if (!_music.TryGetValue(track, out var path)) return;
        if (!ResourceLoader.Exists(path)) return;

        var stream = ResourceLoader.Load<AudioStream>(path);
        if (stream == null) return;

        _musicPlayer.Stream = stream;
        _musicPlayer.VolumeDb = LinearToDb(_musicVolume * _masterVolume);
        _musicPlayer.Play();
    }

    public void StopMusic() => _musicPlayer.Stop();

    public void PlayDuckSound(string name = "duck_quack")
    {
        if (_muted) return;
        if (!_sounds.TryGetValue(name, out var path)) return;
        if (!ResourceLoader.Exists(path)) return;

        var stream = ResourceLoader.Load<AudioStream>(path);
        if (stream == null) return;
        _duckPlayer.Stream = stream;
        _duckPlayer.Play();
    }

    public void SetMasterVolume(float vol)
    {
        _masterVolume = Mathf.Clamp(vol, 0f, 1f);
        SaveSettings();
    }

    public void SetMusicVolume(float vol)
    {
        _musicVolume = Mathf.Clamp(vol, 0f, 1f);
        _musicPlayer.VolumeDb = LinearToDb(_musicVolume * _masterVolume);
        SaveSettings();
    }

    public void SetMuted(bool muted)
    {
        _muted = muted;
        if (muted) _musicPlayer.Stop();
        else PlayMusic("ambient");
        SaveSettings();
    }

    public bool IsMuted => _muted;

    // ── Persistence ───────────────────────────────────────

    private void SaveSettings()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("audio", "master", _masterVolume);
        cfg.SetValue("audio", "music",  _musicVolume);
        cfg.SetValue("audio", "sfx",    _sfxVolume);
        cfg.SetValue("audio", "muted",  _muted);
        cfg.Save("user://settings.cfg");
    }

    private void LoadSettings()
    {
        var cfg = new ConfigFile();
        if (cfg.Load("user://settings.cfg") != Error.Ok) return;
        _masterVolume = (float)cfg.GetValue("audio", "master", 1.0f);
        _musicVolume  = (float)cfg.GetValue("audio", "music",  0.6f);
        _sfxVolume    = (float)cfg.GetValue("audio", "sfx",    1.0f);
        _muted        = (bool)cfg.GetValue("audio",  "muted",  false);
    }

    private static float LinearToDb(float linear) =>
        linear <= 0 ? -80f : 20f * Mathf.Log(linear) / Mathf.Log(10f);
}
