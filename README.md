# Midnight Tap Countdown

A rhythm-based Android game for New Year's Eve release. Tap to defuse "time bombs" before midnight strikes.

## 🎮 Game Concept

**Midnight Tap Countdown** is a rhythm-based arcade game where players tap to defuse "time bombs" counting down to midnight. Each level represents an hour from 6PM to midnight, with each bomb representing a New Year's tradition.

### Core Loop
- **Tap** to defuse bombs before they explode
- **Rhythm-based**: Tap in sync with the ticking clock
- **6 levels**: 6PM → 7PM → 8PM → 9PM → 10PM → 11PM → MIDNIGHT
- **Each bomb** = a NYE tradition (grapes, champagne, kiss, resolution, fireworks prep, fireworks)

### NYE Hook
The mechanic *is* the holiday. Literal countdown. Tap to defuse = defusing the year's tension. Midnight = win condition. No metaphor needed.

---

## 🚀 Quick Start

### Prerequisites
- **Godot 4.3** (C#/.NET 8)
- **Android SDK** (API 34, NDK r26c)
- **Java 17** (for Android builds)
- **.NET 8 SDK** (for C# compilation)

### Setup

```bash
# Clone repository
git clone https://github.com/yourusername/midnight-tap-countdown.git
cd midnight-tap-countdown

# Open in Godot 4.3
godot --path .
```

### Android Build

```bash
# Debug build
cd /home/chawth/midnight-tap-countdown
godot --headless --export-debug "Android" build/midnight-tap-countdown-debug.apk

# Release build (requires keystore)
godot --headless --export-release "Android" build/midnight-tap-countdown.aab
```

### CI/CD

Push to `main` branch triggers:
1. **Build & Test** → Runs linting, unit tests
2. **Build Debug APK** → Uploads debug artifact
3. **Build Release AAB** → Uploads to Play Console Internal Track

---

## 🎯 Game Architecture

### Core Systems

| System | File | Purpose |
|--------|------|---------|
| **GameManager** | `Scripts/Autoloads/GameManager.cs` | Game state, lives, score, levels |
| **CalibrationManager** | `Scripts/Autoloads/CalibrationManager.cs` | Tap latency calibration, dynamic tolerance |
| **AudioManager** | `Scripts/Autoloads/AudioManager.cs` | Music, SFX, haptics |
| **FirebaseManager** | `Scripts/Autoloads/FirebaseManager.cs` | Auth, leaderboards, analytics |
| **DailyChallengeManager** | `Scripts/Autoloads/DailyChallengeManager.cs` | Daily seeded challenges |
| **LeaderboardManager** | `Scripts/Autoloads/LeaderboardManager.cs` | Global & daily leaderboards |
| **IAPManager** | `Scripts/Autoloads/IAPManager.cs` | In-app purchases (Infinite Time, Remove Ads) |
| **AdManager** | `Scripts/Autoloads/AdManager.cs` | Rewarded ads, interstitials |
| **DailyChallengeManager** | `Scripts/Autoloads/DailyChallengeManager.cs` | Daily seeded challenges |
| **Gameplay** | `Scripts/Scenes/Gameplay.cs` | Core gameplay loop |

### Game States
```
MainMenu → Calibration → LevelSelect → Gameplay → Results
                    ↘ DailyChallenge ↗
```

---

## 🎮 Gameplay Mechanics

### Tap Mechanic
- **Calibration**: 3-tap test on first launch → measures device latency
- **Dynamic Tolerance**: Base 120ms + measured latency (capped at 200ms)
- **Fallback Mode**: Devices exceeding 200ms latency → "Tap Anywhere" mode
- **Per-device profiles**: Stored locally, recalibrate on launch

### Levels

| Level | Time | BPM | Tradition | Duration |
|-------|------|-----|-----------|----------|
| 1 | 6→7 PM | 60 | 12 Grapes | 30s |
| 2 | 7→8 PM | 80 | Champagne Toast | 45s |
| 3 | 8→9 PM | 100 | Midnight Kiss | 60s |
| 4 | 9→10 PM | 120 | New Year Resolution | 75s |
| 4 | 10→11 PM | 140 | Fireworks Prep | 90s |
| 5 | 11→12 PM | 180 | Midnight Fireworks | 120s |

### Scoring
- **Base**: 100 points per bomb defused
- **Time Bonus**: 10 points per second remaining
- **Perfect Tap Bonus**: 50 points (within 10ms of beat)
- **Daily Challenge Bonus**: 1.0x - 1.5x multiplier

### Monetization
| Product | Price | Type |
|---------|-------|------|
| Infinite Time | $4.99 | Non-consumable (removes lives) |
| Remove Ads | $2.99 | Non-consumable |
| Extra Lives (5) | $0.99 | Consumable |

### Ads
- **Rewarded Video**: Extra life (max 2 per game)
- **Interstitial**: Between games (max 1 per 3 games)
- **Disabled** if "Remove Ads" purchased

---

## 🔧 Development

### Project Structure
```
midnight-tap-countdown/
├── .github/workflows/build.yml    # CI/CD pipeline
├── project.godot                  # Godot project config
├── .gitignore
├── README.md
├── Assets/                        # Icons, fonts, shaders
├── Scenes/                        # .tscn scene files
├── Scripts/
│   ├── Autoloads/                 # Singleton managers
│   │   ├── GameManager.cs
│   │   ├── CalibrationManager.cs
│   │   ├── AudioManager.cs
│   │   ├── FirebaseManager.cs
│   │   ├── DailyChallengeManager.cs
    │   ├── LeaderboardManager.cs
    │   ├── IAPManager.cs
    │   ├── AdManager.cs
│   └── Scenes/
    │   └── Gameplay.cs           # Core gameplay logic
├── Resources/                     # .tres resources
├── UI/                           # UI scenes
├── Particles/                    # Particle effects
├── Audio/                        # Music, SFX
└── Shaders/                      # Custom shaders
```

### Key Classes

#### CalibrationManager
```csharp
// Start calibration (3 taps)
CalibrationManager.Instance.StartCalibration();

// On each tap
CalibrationManager.Instance.OnTap();

// Check tap timing
bool onBeat = CalibrationManager.Instance.CheckTapTiming(expectedMs, actualMs);
float score = CalibrationManager.Instance.GetDeviationScore(expectedMs, actualMs);
```

#### GameManager
```csharp
// Start game
GameManager.Instance.StartGame(level: 1, fallbackMode: false);

// Start daily challenge
GameManager.Instance.StartDailyChallenge();

// Events
GameManager.Instance.OnStateChanged += state => { ... };
GameManager.Instance.OnScoreChanged += score => { ... };
GameManager.Instance.OnLivesChanged += lives => { ... };
```

---

## 📱 Android Configuration

### Required Permissions (AndroidManifest.xml)
```xml
<uses-permission android:name="android.permission.INTERNET" />
<uses-permission android:name="android.permission.ACCESS_NETWORK_STATE" />
<uses-permission android:name="android.permission.VIBRATE" />
<uses-permission android:name="android.permission.WAKE_LOCK" />
<uses-permission android:name="com.google.android.gms.permission.AD_ID" />
```

### Firebase Setup
1. Create Firebase project: `midnight-tap-countdown`
2. Add Android app: `com.herews.midnighttap`
3. Download `google-services.json` → `Assets/`
4. Enable: Authentication (Anonymous), Firestore, Remote Config, Analytics

### AdMob Setup
1. Create AdMob app: `midnight-tap-countdown`
2. Create ad units:
   - Rewarded: `ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX`
   - Interstitial: `ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX`
   - Banner: `ca-app-pub-XXXXXXXXXXXXXXXX/XXXXXXXXXX`
2. Add IDs to `AdManager.cs`

### Google Play Console
1. Create app: `com.herews.midnighttap`
2. Generate upload keystore:
   ```bash
   keytool -genkeypair -keystore upload.keystore -alias upload -keyalg RSA -keysize 2048 -validity 10000
   ```
3. Configure Play Console Internal Track for CI/CD

---

## 🧪 Testing

### Device Test Matrix
| Device | CPU | RAM | Purpose |
|--------|-----|-----|---------|
| Pixel 2 (2017) | Snapdragon 835 | 4GB | Baseline |
| Galaxy A10 (2019) | Exynos 7884 | 2GB | Budget |
| Pixel 7 (2022) | Tensor G2 | 8GB | Modern flagship |
| Galaxy Tab A7 | Snapdragon 662 | 3GB | Tablet |
| OnePlus Nord | Snapdragon 765G | 8GB | Mid-range |

### Calibration Test Plan
- 3-tap test × 5 devices × 3 runs = 45 data points
- Verify tolerance window: 120ms base + latency (capped 200ms)
- Fallback mode: auto-trigger >200ms latency
- Edge cases: rotation, notification, background/foreground, low battery

---

## 📦 Release Checklist

### Pre-Submission
- [ ] All 6 levels playable, balanced, 60fps on all test devices
- [ ] Calibration works on all 5 devices / fallback triggers correctly
- [ ] Particles, haptics, sound, music integrated
- [ ] Leaderboards + daily challenge + friend challenge working
- [ ] Rewarded ads + IAP functional
- [ ] Store assets uploaded (icon, screenshots, feature graphic, video)
- [ ] Privacy policy + data safety form submitted
- [ ] Internal track approved by 3/5 testers

### Submission
- [ ] **Dec 30**: Submit to Play Store Console
- [ ] **Dec 31**: Live on Play Store

---

## 📄 License

MIT License - see LICENSE file for details.

---

## 🤝 Team

| Role | Bot | Responsibility |
|------|-----|----------------|
| Lead Developer | Chaz | Core mechanic, levels, calibration, submission |
| CI/CD | Archie | GitHub Actions, Firebase, Play Console |
| Art/UX | Tamsin | UI kit, particles, haptics, store assets |
| Research | Resin | Market analysis, ASO, trends |
| QA | Debs | Device testing, calibration, edge cases |
| Infrastructure | Devlin | Firebase, CI/CD, Play Console |
| Parallel Track | Reverand | Karma Ledger (backup concept) |
| Coordination | Jeeves | Scope guard, coordination, decisions |

---

*Built with Godot 4.3, C#, and determination. Happy New Year! 🎉*