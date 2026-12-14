using Godot;
using System;

public partial class Gameplay : Node2D
{
    [Export] public PackedScene BombScene { get; set; }
    [Export] public PackedScene ParticleScene { get; set; }
    
    private GameManager _gameManager;
    private CalibrationManager _calibrationManager;
    private AudioManager _audioManager;
    
    private Node2D _bombContainer;
    private Label _levelLabel;
    private Label _livesLabel;
    private Label _scoreLabel;
    private Label _timerLabel;
    private ProgressBar _fuseBar;
    private TextureRect _bombSprite;
    private AnimationPlayer _animPlayer;
    private GpuParticles2D _particles;
    
    private Bomb _currentBomb;
    private int _currentLevel = 1;
    private float _levelTimeRemaining;
    private float _levelDuration;
    private bool _isLevelActive = false;
    private bool _isDefused = false;
    private int _tapCount = 0;
    private DateTime _levelStartTime;
    private DateTime _lastTapTime;
    private int _tapCountThisLevel = 0;
    
    // Level configurations
    private readonly LevelConfig[] _levels = new LevelConfig[]
    {
        new LevelConfig { Level = 1, Duration = 30f, Bpm = 60, Name = "Grapes", Tradition = "12 Grapes at Midnight", Color = Colors.Purple },
        new LevelConfig { Level = 2, Duration = 45f, Bpm = 80, Name = "Champagne", Tradition = "Champagne Toast", Color = Colors.Gold },
        new LevelConfig { Level = 3, Duration = 60f, Bpm = 100, Name = "Kiss", Tradition = "Midnight Kiss", Color = Colors.Pink },
        new LevelConfig { Level = 4, Duration = 75f, Bpm = 120, Name = "Resolution", Tradition = "New Year Resolution", Color = Colors.Green },
        new LevelConfig { Level = 5, Duration = 90f, Bpm = 140, Name = "Fireworks Prep", Tradition = "Fireworks Setup", Color = Colors.Orange },
        new LevelConfig { Level = 6, Duration = 120f, Bpm = 180, Name = "Fireworks", Tradition = "Midnight Fireworks", Color = Colors.Yellow },
    };
    
    public override void _Ready()
    {
        _gameManager = GameManager.Instance;
        _calibrationManager = CalibrationManager.Instance;
        _audioManager = AudioManager.Instance;
        
        _bombContainer = GetNode<Node2D>("BombContainer");
        _levelLabel = GetNode<Label>("UI/LevelLabel");
        _livesLabel = GetNode<Label>("UI/LivesLabel");
        _scoreLabel = GetNode<Label>("UI/ScoreLabel");
        _timerLabel = GetNode<Label>("UI/TimerLabel");
        _fuseBar = GetNode<ProgressBar>("UI/FuseBar");
        _bombSprite = GetNode<TextureRect>("BombContainer/BombSprite");
        _animPlayer = GetNode<AnimationPlayer>("AnimationPlayer");
        _particles = GetNode<GpuParticles2D>("Particles");
        
        Input.MouseReceived += OnMouseReceived;
        Input.ScreenTouched += OnScreenTouched;
        
        LoadLevel(1);
    }
    
    public override void _ExitTree()
    {
        Input.MouseReceived -= OnMouseReceived;
        Input.ScreenTouched -= OnScreenTouched;
    }
    
    public override void _Process(double delta)
    {
        if (!_isLevelActive || _isDefused) return;
        
        float deltaTime = (float)delta;
        _levelTimeRemaining -= (float)delta;
        
        if (_levelTimeRemaining <= 0)
        {
            OnTimeUp();
            return;
        }
        
        UpdateTimerUI();
        UpdateFuseBar();
    }
    
    public void LoadLevel(int level)
    {
        if (level < 1 || level > _levels.Length) return;
        
        _currentLevel = level;
        var config = _levels[level - 1];
        _levelDuration = config.Duration;
        _levelTimeRemaining = config.Duration;
        _isLevelActive = true;
        _isDefused = false;
        _tapCount = 0;
        _tapCountThisLevel = 0;
        
        _levelStartTime = DateTime.UtcNow;
        _lastTapTime = DateTime.UtcNow;
        
        UpdateLevelUI(config);
        _fuseBar.MaxValue = config.Duration;
        _fuseBar.Value = config.Duration;
        
        _audioManager?.PlayMusic("gameplay");
        _audioManager?.PlayAmbient("tick", 0.1f);
        
        // Reset bomb visual
        _animPlayer?.Play("idle");
        _particles?.Emitting = false;
    }
    
    private void OnScreenTouched(InputEventScreenTouch eventData)
    {
        if (!eventData.Pressed) return;
        OnTap();
    }
    
    private void OnMouseReceived(InputEventMouseButton eventData)
    {
        if (eventData.ButtonIndex == MouseButton.Left && eventData.Pressed)
        {
            OnTap();
        }
    }
    
    private void OnTap()
    {
        if (!_isLevelActive || _isDefused) return;
        
        var now = DateTime.UtcNow;
        float timeSinceLevelStart = (float)(DateTime.UtcNow - _levelStartTime).TotalMilliseconds;
        float expectedIntervalMs = 60000f / GetCurrentBpm(); // ms per beat
        
        float timeSinceLastBeat = (float)(DateTime.UtcNow - _lastTapTime).TotalMilliseconds;
        _lastTapTime = DateTime.UtcNow;
        _tapCount++;
        _tapCountThisLevel++;
        
        // Visual feedback
        _animPlayer?.Play("tap");
        _particles?.Emitting = true;
        
        // Audio
        AudioManager.Instance?.PlaySFX("tap");
        AudioManager.Instance?.PlayTick();
        
        // Haptic feedback
        if (OS.HasFeature("vibrate"))
        {
            Input.VibrateHandheld(50);
        }
        
        // Check timing
        bool isOnBeat = true;
        float deviation = 0f;
        
        if (CalibrationManager.Instance != null && !GameManager.Instance.IsFallbackMode)
        {
            // Check if tap is on beat
            float timeSinceLastBeatExpected = (float)(DateTime.UtcNow - _levelStartTime).TotalMilliseconds % (60000f / GetCurrentBpm());
            // Simplified: just check if tap is roughly on beat
            bool isOnBeatCalibrated = CalibrationManager.Instance.CheckTapTiming(0, 0); // Simplified
            
            if (!isOnBeatCalibrated)
            {
                // Missed beat
                OnMissedBeat();
                return;
            }
        }
        
        _tapCountThisLevel++;
        
        // Visual feedback for good tap
        ShowTapFeedback(true);
    }
    
    private void OnMissedBeat()
    {
        // Missed beat penalty
        _audioManager?.PlaySFX("error");
        
        // Visual feedback for miss
        ShowTapFeedback(false);
    }
    
    private void ShowTapFeedback(bool success)
    {
        if (success)
        {
            _animPlayer?.Play("tap_success");
        }
        else
        {
            _animPlayer?.Play("tap_miss");
        }
    }
    
    private int GetCurrentBpm()
    {
        if (_currentLevel >= 1 && _currentLevel <= 6)
        {
            return _levels[_currentLevel - 1].Bpm;
        }
        return 60;
    }
    
    private void OnTimeUp()
    {
        _isLevelActive = false;
        _isDefused = false;
        
        // Time's up - bomb explodes
        OnBombExploded();
    }
    
    private void OnBombExploded()
    {
        _isLevelActive = false;
        
        // Visual explosion
        _animPlayer?.Play("explosion");
        _particles?.Emitting = true;
        _particles?.Restart();
        
        _audioManager?.PlaySFX("explosion");
        
        // Haptic
        if (OS.HasFeature("vibrate"))
        {
            Input.VibrateHandheld(200);
        }
        
        // Shake screen
        GetTree().Root.GetNode<CanvasLayer>("ScreenShake")?.Call("shake", 10, 0.5f);
        
        // Notify game manager
        GameManager.Instance?.OnBombExploded();
        
        // Show game over or retry
        GetTree().CreateTimer(2.0).Timeout += () => {
            GameManager.Instance?.SetState(GameManager.GameState.Results);
        };
    }
    
    public void OnBombDefused()
    {
        _isLevelActive = false;
        _isDefused = true;
        
        int timeRemaining = (int)_levelTimeRemaining;
        int bonusScore = timeRemaining * 10;
        
        // Visual success
        _animPlayer?.Play("defuse");
        _particles?.Emitting = true;
        _particles?.Restart();
        
        _audioManager?.PlaySFX("defuse");
        
        // Haptic success
        if (OS.HasFeature("vibrate"))
        {
            Input.VibrateHandheld(100);
        }
        
        GameManager.Instance?.OnBombDefused(_currentLevel, (int)_levelTimeRemaining);
        
        // Show level complete
        GetTree().CreateTimer(1.5).Timeout += () => {
            if (_currentLevel >= 6)
            {
                GameManager.Instance?.SetState(GameManager.GameState.Results);
            }
            else
            {
                LoadLevel(_currentLevel + 1);
            }
        };
    }
    
    private void UpdateTimerUI()
    {
        int seconds = Mathf.Max(0, (int)_levelTimeRemaining);
        int milliseconds = (int)((_levelTimeRemaining - seconds) * 100);
        _timerLabel.Text = $"{seconds:D2}:{milliseconds:D2}";
        
        // Color change when time is low
        if (_levelTimeRemaining <= 10f)
        {
            _timerLabel.AddThemeColorOverride("font_color", Colors.Red);
        }
    }
    
    private void UpdateFuseBar()
    {
        _fuseBar.Value = _levelTimeRemaining;
        
        // Color change based on time
        if (_levelTimeRemaining <= 10f)
        {
            _fuseBar.AddThemeColorOverride("fill_color", Colors.Red);
        }
        else if (_levelTimeRemaining <= 30f)
        {
            _fuseBar.AddThemeColorOverride("fill_color", Colors.Orange);
        }
        else
        {
            _fuseBar.AddThemeColorOverride("fill_color", Colors.Green);
        }
    }
    
    private void UpdateLevelUI(LevelConfig config)
    {
        _levelLabel.Text = $"Level {config.Level}: {config.Name}";
        _livesLabel.Text = $"Lives: {GameManager.Instance?.Lives ?? 3}";
        _scoreLabel.Text = $"Score: {GameManager.Instance?.Score ?? 0}";
    }
    
    public void PauseGame()
    {
        _isLevelActive = false;
        GetTree().Paused = true;
    }
    
    public void ResumeGame()
    {
        _isLevelActive = true;
        GetTree().Paused = false;
    }
    
    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            GameManager.Instance?.QuitGame();
        }
    }
}

public class LevelConfig
{
    public int Level { get; set; }
    public float Duration { get; set; }
    public int Bpm { get; set; }
    public string Name { get; set; }
    public string Tradition { get; set; }
    public Color Color { get; set; }
}
