using Godot;
using System;
using System.Collections.Generic;

public partial class CalibrationManager : Node
{
    [Signal] public delegate void CalibrationProgressEventHandler(int currentTap, int totalTaps);
    [Signal] public delegate void CalibrationCompleteEventHandler(float latencyMs, bool fallbackMode);
    [Signal] public delegate void CalibrationFailedEventHandler(string reason);
    
    private const int CALIBRATION_TAPS = 3;
    private const float MIN_LATENCY_MS = 10f;
    private const float MAX_LATENCY_MS = 200f;
    private const float BASE_TOLERANCE_MS = 120f;
    private const float FALLBACK_THRESHOLD_MS = 200f;
    private const int CALIBRATION_ATTEMPTS = 3;
    
    private List<float> _tapTimes = new();
    private DateTime _lastTapTime;
    private int _currentTap = 0;
    private bool _isCalibrating = false;
    private int _calibrationAttempts = 0;
    
    private const string CALIBRATION_LATENCY_KEY = "calibration_latency_ms";
    private const string CALIBRATION_DEVICE_KEY = "calibration_device_profile";
    private const string FALLBACK_MODE_KEY = "fallback_mode";
    
    public float CurrentLatencyMs { get; private set; } = 0f;
    public float ToleranceWindowMs { get; private set; } = 120f;
    public bool IsFallbackMode { get; private set; } = false;
    public bool IsCalibrated => CurrentLatencyMs > 0f;
    
    public override void _Ready()
    {
        LoadCalibration();
    }
    
    public void StartCalibration()
    {
        if (_isCalibrating) return;
        
        _tapTimes.Clear();
        _currentTap = 0;
        _isCalibrating = true;
        _calibrationAttempts++;
        
        GD.Print($"Starting calibration attempt {_calibrationAttempts}/{CALIBRATION_ATTEMPTS}");
        EmitSignal(SignalName.CalibrationProgress, 0, CALIBRATION_TAPS);
    }
    
    public void OnTap()
    {
        if (!_isCalibrating) return;
        
        var now = DateTime.UtcNow;
        
        if (_currentTap > 0)
        {
            float intervalMs = (float)(now - _lastTapTime).TotalMilliseconds;
            _tapTimes.Add(intervalMs);
            GD.Print($"Tap {_currentTap}: {intervalMs:F1}ms");
        }
        
        _lastTapTime = now;
        _currentTap++;
        
        EmitSignal(SignalName.CalibrationProgress, _currentTap, CALIBRATION_TAPS);
        
        if (_currentTap >= CALIBRATION_TAPS)
        {
            CompleteCalibration();
        }
    }
    
    private void CompleteCalibration()
    {
        _isCalibrating = false;
        
        if (_tapTimes.Count < 2)
        {
            OnCalibrationFailed("Not enough taps recorded");
            return;
        }
        
        // Calculate average interval
        float sum = 0f;
        foreach (float t in _tapTimes)
        {
            sum += t;
        }
        float avgInterval = sum / _tapTimes.Count;
        
        // Calculate latency (deviation from expected rhythm)
        // Expected interval for 60bpm = 1000ms, 120bpm = 500ms
        // We measure consistency, not absolute BPM
        float variance = 0f;
        foreach (float t in _tapTimes)
        {
            variance += Math.Abs(t - avgInterval);
        }
        float avgDeviation = variance / _tapTimes.Count;
        
        // Latency estimate = average deviation from perfect rhythm
        float estimatedLatency = Math.Max(MIN_LATENCY_MS, avgDeviation);
        estimatedLatency = Math.Min(estimatedLatency, MAX_LATENCY_MS);
        
        CurrentLatencyMs = estimatedLatency;
        ToleranceWindowMs = BASE_TOLERANCE_MS + CurrentLatencyMs;
        ToleranceWindowMs = Math.Min(ToleranceWindowMs, FALLBACK_THRESHOLD_MS);
        
        bool needsFallback = CurrentLatencyMs >= FALLBACK_THRESHOLD_MS;
        
        GD.Print($"Calibration complete: Latency={CurrentLatencyMs:F1}ms, Tolerance={ToleranceWindowMs:F1}ms, Fallback={needsFallback}");
        
        if (needsFallback)
        {
            SetFallbackMode(true);
            EmitSignal(SignalName.CalibrationFailed, "Device latency too high. Falling back to Tap Anywhere mode.");
        }
        else
        {
            SaveCalibration();
            EmitSignal(SignalName.CalibrationComplete, CurrentLatencyMs, false);
        }
    }
    
    public void SetFallbackMode(bool enabled)
    {
        if (IsFallbackMode == enabled) return;
        
        bool wasEnabled = IsFallbackMode;
        IsFallbackMode = enabled;
        
        if (enabled)
        {
            ToleranceWindowMs = 500f; // Very generous window for fallback mode
        }
        else if (CurrentLatencyMs > 0f)
        {
            ToleranceWindowMs = BASE_TOLERANCE_MS + CurrentLatencyMs;
        }
        
        ProjectSettings.SetSetting("application/fallback_mode", IsFallbackMode);
        ProjectSettings.Save();
        
        GD.Print($"Fallback mode: {IsFallbackMode}");
    }
    
    public bool CheckTapTiming(float expectedTimeMs, float actualTimeMs)
    {
        if (IsFallbackMode) return true; // Always succeed in fallback mode
        
        float diff = Math.Abs(actualTimeMs - expectedTimeMs);
        return diff <= ToleranceWindowMs;
    }
    
    public float GetDeviationScore(float expectedTimeMs, float actualTimeMs)
    {
        if (IsFallbackMode) return 1f;
        
        float diff = Math.Abs(actualTimeMs - expectedTimeMs);
        if (diff > ToleranceWindowMs) return 0f;
        
        // Score from 1.0 (perfect) to 0.5 (at tolerance edge)
        return 1f - (diff / ToleranceWindowMs) * 0.5f;
    }
    
    private void LoadCalibration()
    {
        CurrentLatencyMs = (float)ProjectSettings.GetSetting("application/calibration_latency_ms", 0f);
        IsFallbackMode = (bool)ProjectSettings.GetSetting("application/fallback_mode", false);
        
        if (CurrentLatencyMs > 0f && !IsFallbackMode)
        {
            ToleranceWindowMs = BASE_TOLERANCE_MS + CurrentLatencyMs;
            ToleranceWindowMs = Math.Min(ToleranceWindowMs, FALLBACK_THRESHOLD_MS);
        }
        else if (IsFallbackMode)
        {
            ToleranceWindowMs = 500f;
        }
        else
        {
            ToleranceWindowMs = BASE_TOLERANCE_MS;
        }
        
        GD.Print($"Loaded calibration: Latency={CurrentLatencyMs:F1}ms, Fallback={IsFallbackMode}, Tolerance={ToleranceWindowMs:F1}ms");
    }
    
    public void SaveCalibration()
    {
        ProjectSettings.SetSetting("application/calibration_latency_ms", CurrentLatencyMs);
        ProjectSettings.SetSetting("application/fallback_mode", IsFallbackMode);
        ProjectSettings.Save();
        
        GD.Print($"Saved calibration: Latency={CurrentLatencyMs:F1}ms, Fallback={IsFallbackMode}");
    }
    
    public void ResetCalibration()
    {
        CurrentLatencyMs = 0f;
        IsFallbackMode = false;
        ToleranceWindowMs = BASE_TOLERANCE_MS;
        
        ProjectSettings.SetSetting("application/calibration_latency_ms", 0f);
        ProjectSettings.SetSetting("application/fallback_mode", false);
        ProjectSettings.Save();
        
        GD.Print("Calibration reset");
    }
    
    public float GetToleranceWindow() => ToleranceWindowMs;
    public float GetLatency() => CurrentLatencyMs;
    public bool GetFallbackMode() => IsFallbackMode;
}
