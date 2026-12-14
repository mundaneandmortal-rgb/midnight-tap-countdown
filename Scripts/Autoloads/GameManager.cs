using Godot;
using System;
using System.Collections.Generic;

public partial class GameManager : Node
{
    public enum GameState { MainMenu, Calibration, LevelSelect, Gameplay, Paused, Results, DailyChallenge }
    
    public GameState CurrentState { get; private set; } = GameState.MainMenu;
    public int CurrentLevel { get; private set; } = 1;
    public int Lives { get; private set; } = 3;
    public int Score { get; private set; } = 0;
    public int HighScore { get; private set; } = 0;
    public bool IsFallbackMode { get; private set; } = false;
    
    public event Action<GameState> OnStateChanged;
    public event Action<int> OnLivesChanged;
    public event Action<int> OnScoreChanged;
    public event Action<int> OnLevelChanged;
    public event Action<bool> OnFallbackModeChanged;
    
    private const string HIGH_SCORE_KEY = "high_score";
    private const string FALLBACK_MODE_KEY = "fallback_mode";
    private const string LEVEL_KEY = "current_level";
    
    public override void _Ready()
    {
        LoadData();
        SetState(GameState.MainMenu);
    }
    
    public void SetState(GameState newState)
    {
        if (CurrentState == newState) return;
        
        CurrentState = newState;
        OnStateChanged?.Invoke(newState);
        GD.Print($"GameState changed to: {newState}");
    }
    
    public void StartGame(int level = 1, bool fallbackMode = false)
    {
        CurrentLevel = level;
        Lives = 3;
        Score = 0;
        IsFallbackMode = fallbackMode;
        
        OnLevelChanged?.Invoke(CurrentLevel);
        OnLivesChanged?.Invoke(Lives);
        OnScoreChanged?.Invoke(Score);
        OnFallbackModeChanged?.Invoke(IsFallbackMode);
        
        SetState(GameState.Gameplay);
    }
    
    public void StartDailyChallenge()
    {
        CurrentLevel = DailyChallengeManager.Instance?.GetTodaysLevel() ?? 1;
        Lives = 3;
        Score = 0;
        IsFallbackMode = false;
        
        OnLevelChanged?.Invoke(CurrentLevel);
        OnLivesChanged?.Invoke(Lives);
        OnScoreChanged?.Invoke(Score);
        OnFallbackModeChanged?.Invoke(IsFallbackMode);
        
        SetState(GameState.DailyChallenge);
    }
    
    public void OnBombDefused(int level, int timeRemaining)
    {
        int levelScore = 100 + (timeRemaining * 10);
        Score += levelScore;
        OnScoreChanged?.Invoke(Score);
        
        if (level >= 6)
        {
            OnGameWon();
        }
        else
        {
            CurrentLevel = level + 1;
            OnLevelChanged?.Invoke(CurrentLevel);
        }
    }
    
    public void OnBombExploded()
    {
        Lives--;
        OnLivesChanged?.Invoke(Lives);
        
        if (Lives <= 0)
        {
            OnGameOver();
        }
    }
    
    public void OnGameWon()
    {
        if (Score > HighScore)
        {
            HighScore = Score;
            SaveData();
        }
        
        LeaderboardManager.Instance?.SubmitScore(Score);
        SetState(GameState.Results);
    }
    
    public void OnGameOver()
    {
        if (Score > HighScore)
        {
            HighScore = Score;
            SaveData();
        }
        
        LeaderboardManager.Instance?.SubmitScore(Score);
        SetState(GameState.Results);
    }
    
    public void OnCalibrationComplete(float latencyMs, bool fallbackMode)
    {
        IsFallbackMode = fallbackMode;
        OnFallbackModeChanged?.Invoke(fallbackMode);
        
        if (!fallbackMode)
        {
            CalibrationManager.Instance?.SaveCalibrationProfile();
        }
    }
    
    public void SetFallbackMode(bool enabled)
    {
        IsFallbackMode = enabled;
        OnFallbackModeChanged?.Invoke(enabled);
        SaveData();
    }
    
    public void AddScore(int amount)
    {
        Score += amount;
        OnScoreChanged?.Invoke(Score);
    }
    
    public void LoadData()
    {
        HighScore = (int)ProjectSettings.GetSetting("application/high_score", 0);
        IsFallbackMode = (bool)ProjectSettings.GetSetting("application/fallback_mode", false);
        CurrentLevel = (int)ProjectSettings.GetSetting("application/current_level", 1);
    }
    
    public void SaveData()
    {
        ProjectSettings.SetSetting("application/high_score", HighScore);
        ProjectSettings.SetSetting("application/fallback_mode", IsFallbackMode);
        ProjectSettings.SetSetting("application/current_level", CurrentLevel);
        ProjectSettings.Save();
    }
    
    public void QuitGame()
    {
        SaveData();
        GetTree().Quit();
    }
}
