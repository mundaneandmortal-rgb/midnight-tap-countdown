using Godot;
using System;
using System.Collections.Generic;

public partial class DailyChallengeManager : Node
{
    public static DailyChallengeManager Instance { get; private set; }
    
    [Signal] public delegate void DailyChallengeLoadedEventHandler(DailyChallenge challenge);
    
    private DailyChallenge _todaysChallenge;
    private Dictionary<DateTime, DailyChallenge> _challengeCache = new();
    
    public override void _Ready()
    {
        Instance = this;
        LoadTodaysChallenge();
    }
    
    private void LoadTodaysChallenge()
    {
        var today = DateTime.UtcNow.Date;
        
        if (_challengeCache.TryGetValue(today, out var cached))
        {
            _todaysChallenge = cached;
            EmitSignal(SignalName.DailyChallengeLoaded, _todaysChallenge);
            return;
        }
        
        // Generate deterministic daily challenge based on date
        var seed = today.Ticks;
        var random = new Random((int)(seed % int.MaxValue));
        
        var challenge = new DailyChallenge
        {
            Date = today,
            Level = (today.Day % 6) + 1,
            Seed = today.Ticks,
            Description = GetDailyDescription(today.DayOfWeek),
            BonusMultiplier = 1.0f + (today.Day % 5) * 0.1f,
            ExpiresAt = today.AddDays(1).AddHours(6) // Expires 6am next day
        };
        
        _todaysChallenge = challenge;
        _challengeCache[today] = challenge;
        
        EmitSignal(SignalName.DailyChallengeLoaded, _todaysChallenge);
    }
    
    private string GetDailyDescription(DayOfWeek dayOfWeek)
    {
        return dayOfWeek switch
        {
            DayOfWeek.Monday => "Monday motivation: Start the week with a bang!",
            DayOfWeek.Tuesday => "Two for Tuesday: Double the taps, double the fun!",
            DayOfWeek.Wednesday => "Hump day rhythm: Keep the beat alive!",
            DayOfWeek.Thursday => "Throwback Thursday: Classic countdown vibes!",
            DayOfWeek.Friday => "Friday fever: End the week with a bang!",
            DayOfWeek.Saturday => "Saturday sparkle: Weekend warrior mode!",
            DayOfWeek.Sunday => "Sunday chill: Relaxed rhythm for the soul.",
            _ => "New day, new challenge!"
        };
    }
    
    public DailyChallenge GetTodaysChallenge()
    {
        if (_todaysChallenge == null || _todaysChallenge.Date != DateTime.UtcNow.Date)
        {
            LoadTodaysChallenge();
        }
        return _todaysChallenge;
    }
    
    public int GetTodaysLevel() => GetTodaysChallenge().Level;
    public long GetTodaysSeed() => GetTodaysChallenge().Seed;
    public string GetTodaysDescription() => GetTodaysChallenge().Description;
    public float GetBonusMultiplier() => GetTodaysChallenge().BonusMultiplier;
    
    public bool IsChallengeExpired() => _todaysChallenge?.ExpiresAt < DateTime.UtcNow;
}

public class DailyChallenge
{
    public DateTime Date { get; set; }
    public int Level { get; set; }
    public long Seed { get; set; }
    public string Description { get; set; }
    public float BonusMultiplier { get; set; }
    public DateTime ExpiresAt { get; set; }
}
