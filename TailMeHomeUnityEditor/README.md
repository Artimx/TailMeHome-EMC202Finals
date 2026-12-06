# Tail Me Home! — Indie Cozy Game Demo (GP2 Finals)

A short, cozy **3D top-down arena** demo built in **Unity 6 (URP)**. You play a Siamese cat
trying to find its way home — except you don't remember where home is, and your
**mischievous tail has a mind of its own**, constantly sabotaging your journey.

Fits the **"[Something] Hates You!"** theme: in this game, *your tail* hates you.

- **Genre:** exploration / fast-paced movement / comedic hazards
- **Target playtime:** under 30 minutes
- **Goal:** explore the neighborhood, get hints from two friendly NPC cats, dodge
  the tail's trouble, and reach the cat's house.

---

## Current Status

| System | Status | Notes |
|---|---|---|
| Player cat movement (`CatController`) | ✅ Done | Walk, turn, sprint, gravity, animation blending |
| Player stats (`CatStats`) | ✅ Done | Health, stamina (exhaustion loop), hunger |
| Stats UI (`StatsBarUI`) | ✅ Done | Health / Stamina / Hunger bars |
| Camera follow (`CameraTracker`) | ✅ Done | Smooth damping follow cam |
| Tail autonomy brain (`TailBehaviorController`) | ✅ Done | Timed behavior rolls gated by hunger |
| Tail detection (`TailDetector`) | ✅ Done | Trigger sphere around the cat |
| **Tail mechanic 1 — Mud Interference** | ✅ **Done** | Slows cat + drains stamina faster until escape |
| **Tail mechanic 2 — Lamppost Snare** | ❌ Not started | Enum + switch case exist; no gameplay logic yet |
| **Tail mechanic 3 — Dog Taunting** | ❌ Not started | Enum + switch case exist; no dogs exist in the project yet |
| **Tail mechanic 4 — Cat Treat Interference** | ⚠️ Partial | Treats are collectible & restore hunger; the *tail flicking them away* behavior is not started |
| Two NPC hint cats | ❌ Not started | Not present in any scene; design says they **don't move** (static) |
| Dogs (chase/damage) | ❌ Not started | Not present in any scene |
| Reaching home / win condition | ❌ Not started | |
| Damage & game over | ⚠️ API only | `CatStats.TakeDamage()` exists but nothing calls it |
| Extra tail mechanics (ragdoll trip, opposite pull) | ❌ Backlog | Marked *"(If plausible)"* in the design docs — see MECHANICS_STATUS.md §7 |
| Main menu | ⚠️ Placeholder | `MainMenu.unity` is an empty template scene, not in Build Settings |

See [docs/MECHANICS_STATUS.md](docs/MECHANICS_STATUS.md) for detailed per-mechanic
notes, what already exists, and what each pending mechanic needs.

---

## Requirements

- **Unity `6000.3.15f1`** (exact version — see `ProjectSettings/ProjectVersion.txt`).
  Open the project folder via Unity Hub and let it install/switch to this version.
- Render pipeline: **URP 17.3.0** (project was created from the URP Empty Template).
- Input: **Both** input backends are enabled (`activeInputHandler: 2`), so gameplay
  code can use the legacy Input Manager while UI uses the Input System package.

## How to run

1. Open `TailMeHome-GP2Finals` folder in Unity Hub.
2. Open scene **`Assets/Scenes/Level1.unity`** (this is the only scene in Build Settings).
3. Press **Play**.

## Controls

| Action | Input |
|---|---|
| Move | WASD / Arrow keys |
| Sprint (costs stamina) | Left Shift |

---

## Project layout

```
TailMeHome-GP2Finals/
├── Assets/
│   ├── Scenes/
│   │   ├── Level1.unity          ← main (and only built) gameplay scene
│   │   └── MainMenu.unity        ← empty placeholder, not in build
│   ├── Scripts/                  ← ALL gameplay code (see docs/CODEBASE.md)
│   │   ├── CatController.cs, CatStats.cs, CatInput.cs
│   │   ├── TailBehaviorController.cs, TailController.cs, TailDetector.cs,
│   │   │   TailInteractable.cs
│   │   ├── TailEvents/
│   │   │   └── MudHindrance.cs   ← per-mechanic scripts live here
│   │   ├── CatTreats.cs          ← contains class `CatTreat`
│   │   ├── CameraTracker.cs
│   │   └── UI Scripts/
│   │       └── StatsBarUI.cs
│   ├── Assets/                   ← art & animation (yes, nested "Assets/Assets")
│   │   ├── Test.fbx                          ← CURRENT cat model (+ all animation clips)
│   │   ├── PlayerCat - Copy.fbx / CatPlayer1.fbx ← older cat model versions
│   │   ├── CatPlayer Controller.controller   ← the Animator Controller in use
│   │   ├── PlayerCat - Copy.controller       ← unused (no parameters)
│   │   ├── TailAvatarMask.mask               ← Tail animation layer mask
│   │   ├── CatTreat.fbx
│   │   └── Map/                  ← Neighborhood2.fbx + ExtraMapAssets (Lamppost, etc.)
│   ├── Settings/                 ← URP pipeline assets
│   ├── TextMesh Pro/             ← TMP essentials (template)
│   └── TutorialInfo/             ← URP template readme (ignore)
├── ProjectSettings/              ← editor/build settings
├── Packages/                     ← package manifest
├── docs/                         ← this documentation set (reference/ = original design docs)
├── Library/, Logs/, GeneratedAssets/   ← generated, never edit
└── .gitignore                    ← present, but folder is NOT a git repo yet
```

> ⚠️ There are **no `.prefab` files** in this project. Everything in the scene is
> either a plain GameObject or a **model instance** (FBX used directly as a prefab).

---

## Documentation index

| Doc | Purpose |
|---|---|
| [docs/CODEBASE.md](docs/CODEBASE.md) | Every script, how the systems interact, runtime flows, animation contract |
| [docs/SCENE_SETUP.md](docs/SCENE_SETUP.md) | Level1 hierarchy, Inspector values, colliders, UI, how to configure objects |
| [docs/MECHANICS_STATUS.md](docs/MECHANICS_STATUS.md) | The 4 tail mechanics: what's done, what's pending, what each needs |
| [docs/CONTRIBUTING.md](docs/CONTRIBUTING.md) | Working conventions, code style, how to add a new mechanic safely |
| [docs/reference/](docs/reference/) | Original design documents: `EMC202 - ACT 3 Game Pitch.txt` + `Mechanics.txt` |

**Start here if you're new:** `docs/CODEBASE.md` → `docs/SCENE_SETUP.md` →
`docs/MECHANICS_STATUS.md`.
