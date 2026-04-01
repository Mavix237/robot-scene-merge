# CLAUDE.md — OuO Project Master Plan

## Project Overview

A Mixed Reality (MR) to Virtual Reality (VR) experience built for Meta Quest 3.
The player interacts with a small stranded robot named OuO in their physical room,
helps it return home through a portal, defeats aliens in VR, and returns to the
human world with a badge artifact.

---

## Tech Stack

| Layer | Tool | Notes |
|---|---|---|
| Engine | Unity 2022 LTS | Android build target |
| Headset | Meta Quest 3 | MR passthrough + VR |
| Input | Meta XR Core SDK 85.0.0 | OVRInput for controllers |
| STT | OpenAI Whisper (whisper-1) | Voice to text |
| LLM | OpenAI GPT-4o-mini | NPC conversation |
| TTS | OpenAI TTS (tts-1, echo voice) | Robot voice output |
| JSON | Newtonsoft.Json | API response parsing |
| UI Text | TextMeshPro (world space) | Status display |

---

## Player Settings Requirements

| Setting | Value |
|---|---|
| Api Compatibility Level | .NET Framework |
| Active Input Handling | Both |
| Microphone Usage Description | "Used for robot communication" |
| Internet Access | Require |
| Scripting Backend | IL2CPP |
| Target Architecture | ARM64 |

## AndroidManifest.xml Permissions Required

```xml
<uses-permission android:name="android.permission.RECORD_AUDIO"/>
<uses-permission android:name="android.permission.INTERNET"/>
```

Location: `Assets/Plugins/Android/AndroidManifest.xml`

---

## Game Phases

The entire experience is driven by a single enum in GameManager.cs:

```csharp
public enum GamePhase {
    Phase1_BatterySearch,    // MR: Player searches for battery among debris
    Phase2_VRExploration,    // VR: Player enters robot home, discovers aliens
    Phase3_WeaponSearch,     // MR: Player returns to find laser shooter
    Phase4_Combat,           // VR: Player shoots all aliens
    Phase5_Victory           // VR: Aliens cleared, badge awarded, farewell
}
```

Every script branches on this enum. Never hardcode phase numbers.

---

## Scene Architecture

### Option Selected: Two Scenes
- `MRScene` — physical room with passthrough enabled
- `VRScene` — robot home world, fully virtual

Transition: player walks into portal trigger → fade to black → load next scene.
Game state is preserved across scenes using `DontDestroyOnLoad` on GameManager.

### MRScene Objects
- OuO robot (the NPC, stationary until battery found)
- 5–6 debris items scattered around room (battery + decoys in Phase 1, laser shooter + decoys in Phase 3)
- Portal painting anchored to a real wall (inactive until battery given)
- World-space status text
- OVRCameraRig

### VRScene Objects
- Robot home world environment (geometric, luminous)
- 3–5 alien enemies (static or simple patrol)
- Portal back to MR (always active in VR)
- Badge/artifact object (spawns after last alien cleared)
- OuO robot (appears alongside player)

---

## Scripts

### GameManager.cs
- Singleton with `DontDestroyOnLoad`
- Holds `currentPhase`
- `SetPhase(GamePhase newPhase)` — changes phase, notifies NPCConversation
- Tracks alien kill count
- Triggers badge spawn when kill count reaches total

### NPCConversation.cs
- Handles all OuO voice interactions
- Two modes that run in parallel:
  - **Fixed hints** — pre-written lines fired by triggers, bypass GPT, go straight to Speak()
  - **Free conversation** — player speech → Whisper STT → GPT-4o-mini → TTS
- `GetSystemPrompt()` returns different personality context per phase
- `GiveNextHint()` — fires next hint in current phase's sequence
- `TriggerHint()` — called externally by other scripts
- `ReactToItem(DebrisItem item)` — OuO reacts when player picks up any debris
- `isSpeaking` flag prevents interruption mid-speech
- Conversation history capped at 12 messages (6 exchanges) to control token cost

### DebrisItem.cs
- Attached to every debris object in MRScene
- Fields:
  - `isCorrectItem` (bool)
  - `correctForPhase` (GamePhase) — which phase this item is relevant to
  - `inspectionReaction` (string) — what OuO says when picked up
  - `itemType` (string) — "battery", "laser_shooter", "remote", etc.
- On pickup: calls `NPCConversation.ReactToItem(this)`
- If correct item for current phase: calls `GameManager.SetPhase(nextPhase)`

### ProximityDetector.cs
- Attached to correct debris items only
- Fires directional hints as player approaches:
  - > 3m: vague hint
  - 1–3m: warmer hint
  - < 1m: direct hint
- Prevents hint spam with cooldown timer
- Calls `NPCConversation.TriggerHint()`

### PortalTrigger.cs
- Attached to portal painting object
- Inactive until GameManager reaches Phase2 or Phase4
- `OnTriggerEnter` → fade to black → `SceneManager.LoadScene()`
- Passes current phase to determine which scene to load:
  - Phase2: load VRScene
  - Phase3: load MRScene
  - Phase4: load VRScene

### LaserShooter.cs
- Attached to laser shooter object when picked up
- Right trigger fires raycast forward from controller
- Raycast hits `AlienTarget` layer → calls `AlienTarget.Hit()`
- Visual: line renderer for laser beam, brief flash on fire

### AlienTarget.cs
- Attached to each alien
- `Hit()` — plays death effect, despawns, notifies GameManager
- GameManager tracks remaining count
- When count = 0: triggers Phase5_Victory

### BadgeSpawner.cs
- Listens for Phase5_Victory
- Spawns badge artifact at fixed position in VRScene
- Badge is a glowing geometric object clearly from OuO's world
- Player can pick it up and carry it back through portal to MRScene

---

## NPC Hint Sequences

### Phase 1 — Battery Search (MR)

**Auto hints (time-gated, 60s interval):**
- TBD by team

**Proximity hints (fire as player approaches battery):**
- TBD by team

**Item reaction lines:**
- Battery (correct): TBD
- Decoy items (wrong): TBD

### Phase 2 — VR Exploration

**On arrival:**
- TBD by team

**On alien discovery:**
- TBD by team

### Phase 3 — Weapon Search (MR)

**Auto hints:**
- TBD by team

**Proximity hints (fire as player approaches laser shooter):**
- TBD by team

### Phase 4 — Combat

**During combat:**
- TBD by team

**On each alien kill:**
- TBD by team

### Phase 5 — Victory

**Farewell sequence:**
- TBD by team

---

## OuO Personality Brief (System Prompt Base)

```
You are OuO, a small robot accidentally stranded in the human world.
You are scared but warming up to this human who is helping you.
Keep all replies under 2 sentences. Never break character.
Speak with quiet emotion — you are not dramatic, just genuinely feeling things.
```

Per-phase additions are appended to this base in GetSystemPrompt().

---

## OuO Emotional Arc

| Phase | Emotional State | Tone |
|---|---|---|
| Battery search | Anxious, hopeful | Quietly desperate |
| Battery received | Relieved, energized | Warm gratitude |
| VR arrival | Pride showing player home | Excited, vulnerable |
| Alien discovery | Panic, shame | "I should have warned you" |
| Weapon search | Determined, urgent | Focused |
| Combat | Encouraging, scared | Cheering player on |
| Victory | Overwhelmed, grateful | Genuinely emotional |
| Farewell | Bittersweet | "I won't forget you" |

---

## Items Reference

### MR Debris Items

| Item | Correct | Phase | Visual |
|---|---|---|---|
| Battery | YES | Phase1 | Small glowing cell |
| Laser shooter | YES | Phase3 | Sleek sci-fi gun |
| TV remote | No | — | Black rectangle |
| Phone charger | No | — | Cable + brick |
| Flashlight | No | — | Cylindrical |
| Toy robot | No | — | Plastic figure |

### VR Objects

| Object | Purpose |
|---|---|
| Alien x3–5 | Enemies, defeated by laser |
| Portal painting | Return to MR |
| Badge artifact | End game reward |

---

## Input Mapping

| Button | Action |
|---|---|
| A button (right) | Hold to record voice, release to send |
| Right trigger | Fire laser shooter (Phase4 only) |
| Left trigger | Pick up / interact with debris |

---

## Known Issues / Watch Points

- API key is hardcoded for prototype — remove before any public build
- `isSpeaking` flag must be checked before any hint fires to prevent overlap
- `DontDestroyOnLoad` on GameManager — ensure only one instance exists across scenes
- Conversation history resets on phase change to keep context relevant
- Android mic permission must be requested at runtime, not just in manifest
- Meta XR Core SDK version must match across all team members' machines (85.0.0)
- Input System set to "Both" — do not change or OVRInput breaks

---

## Build Checklist

- [ ] API key added to NPCConversation.cs
- [ ] AndroidManifest.xml has RECORD_AUDIO and INTERNET permissions
- [ ] Active Input Handling set to Both
- [ ] Api Compatibility Level set to .NET Framework
- [ ] Meta XR Core SDK 85.0.0 installed
- [ ] OVRManager in MRScene with Passthrough enabled
- [ ] OVRManager in MRScene with Scene API enabled
- [ ] Both scenes added to Build Settings
- [ ] Quest connected via USB with developer mode on
- [ ] At least 15GB free disk space before building
