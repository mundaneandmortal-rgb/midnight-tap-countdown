using Godot;
using System;
using System.Collections.Generic;

public partial class AudioManager : Node
{
    private AudioStreamPlayer _musicPlayer;
    private AudioStreamPlayer _sfxPlayer;
    private AudioStreamPlayer _ambientPlayer;
    
    private Dictionary<string, AudioStream> _sfxLibrary = new();
    private Dictionary<string, AudioStream> _musicLibrary = new();
    
    private float _masterVolume = 1.0f;
    private float _musicVolume = 0.7f;
    private float _sfxVolume = 1.0f;
    
    public override void _Ready()
    {
        _musicPlayer = new AudioStreamPlayer { Name = "MusicPlayer" };
        _sfxPlayer = new AudioStreamPlayer { Name = "SFXPlayer" };
        _ambientPlayer = new AudioStreamPlayer { Name = "AmbientPlayer" };
        
        AddChild(_musicPlayer);
        AddChild(_sfxPlayer);
        AddChild(_ambientPlayer);
        
        _musicPlayer.VolumeDb = Mathf.LinearToDb(_musicVolume);
        _sfxPlayer.VolumeDb = Mathf.LinearToDb(_sfxVolume);
        
        LoadAudioLibrary();
    }
    
    private void LoadAudioLibrary()
    {
        // These would be loaded from Resources/Audio/
        // For now, we'll create placeholder entries
        _sfxLibrary["tap"] = null; // tap.wav
        _sfxLibrary["defuse"] = null; // defuse.wav
        _sfxLibrary["explosion"] = null; // explosion.wav
        _sfxLibrary["tick"] = null; // tick.wav
        _sfxLibrary["countdown"] = null; // countdown.wav
        _sfxLibrary["midnight"] = null; // midnight.wav
        _sfxLibrary["button"] = null; // button.wav
        _sfxLibrary["error"] = null; // error.wav
        _sfxLibrary["success"] = null; // success.wav
        
        _musicLibrary["menu"] = null; // menu_music.ogg
        _musicLibrary["gameplay"] = null; // gameplay_music.ogg
        _musicLibrary["midnight"] = null; // midnight_theme.ogg
    }
    
    public void PlaySFX(string name, float pitchVariance = 0.1f)
    {
        if (_sfxLibrary.TryGetValue(name, out var stream) && stream != null)
        {
            _sfxPlayer.PitchScale = 1.0f + (float)GD.RandRange(-pitchVariance, pitchVariance);
            _sfxPlayer.Stream = stream;
            _sfxPlayer.Play();
        }
    }
    
    public void PlayMusic(string name, float fadeTime = 1.0f)
    {
        if (_musicLibrary.TryGetValue(name, out var stream) && stream != null)
        {
            if (_musicPlayer.Stream == stream) return;
            
            var tween = CreateTween();
            tween.TweenProperty(_musicPlayer, "volume_db", -80.0f, fadeTime * 0.5f);
            tween.TweenCallback(Callable.From(() => {
                _musicPlayer.Stream = stream;
                _musicPlayer.Play();
            }));
            tween.TweenProperty(_musicPlayer, "volume_db", Mathf.LinearToDb(0.7f), fadeTime * 0.5f);
        }
    }
    
    public void PlayAmbient(string name, float volume = 0.3f)
    {
        if (_musicLibrary.TryGetValue(name, out var stream) && stream != null)
        {
            _ambientPlayer.Stream = stream;
            _ambientPlayer.VolumeDb = Mathf.LinearToDb(volume);
            _ambientPlayer.Play();
        }
    }
    
    public void StopMusic(float fadeTime = 1.0f)
    {
        var tween = CreateTween();
        tween.TweenProperty(_musicPlayer, "volume_db", -80.0f, fadeTime);
        tween.TweenCallback(Callable.From(() => _musicPlayer.Stop()));
    }
    
    public void SetMasterVolume(float volume)
    {
        _masterVolume = Mathf.Clamp(volume, 0f, 1f);
        AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(_masterVolume));
    }
    
    public void SetMusicVolume(float volume)
    {
        _musicVolume = Mathf.Clamp(volume, 0f, 1f);
        _musicPlayer.VolumeDb = Mathf.LinearToDb(_musicVolume);
    }
    
    public void SetSFXVolume(float volume)
    {
        _sfxVolume = Mathf.Clamp(volume, 0f, 1f);
        _sfxPlayer.VolumeDb = Mathf.LinearToDb(_sfxVolume);
    }
    
    public void PlayTick(float bpm = 60f)
    {
        PlaySFX("tick");
    }
    
    public void PlayCountdown(int count)
    {
        PlaySFX("countdown");
    }
    
    public void PlayMidnight()
    {
        PlaySFX("midnight");
        // Trigger screen flash, particle burst, etc.
    }
}
