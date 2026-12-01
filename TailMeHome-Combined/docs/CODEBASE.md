# Codebase Architecture

Everything gameplay-related lives in `Assets/Scripts/` and compiles into the default
`Assembly-CSharp` assembly (no custom asmdefs). This document explains **what each
script does, how they talk to each other, and the runtime flows**.

For Inspector values actually configured in the scene, see
[SCENE_SETUP.md](SCENE_SETUP.md).

---

## 1. System overview

```
                        ┌─────────────────────────────────────────────┐
                        │              Cat (root player)              │
                        │  CharacterController + CatStats + CatController
                        └───────┬──────────────────┬──────────────────┘
                                │                  │
              ┌─────────────────▼───┐      ┌───────▼──────────────────┐
              │ Cat model (Test.fbx)│      │ TailSystem (child)       │
              │  Animator           │      │  TailBehaviorController  │──┐
              │  (CatPlayer Ctrl)   │      │  TailController (anims)  │  │ every 2s:
              └─────────▲───────────┘      │  MudHindrance            │  │  hunger gates
                        │ anim triggers     └───────▲──────────────────┘  │  25%→100% roll
              ┌─────────┴───────────┐                │                   │
              │ TailDetection child │──── GetNearbyTarget(type) ─────────┘
              │  SphereCollider     │                │
              │  (trigger, r=11)    │        ┌───────▼──────────────────┐
              └─────────▲───────────┘        │ TailInteractable on props│
                        │ enter/exit         │  type: Mud/Lamppost/Dog  │
              ┌─────────┴───────────┐        │  grabPoint Transform     │
              │ Prop colliders in   │        └──────────────────────────┘
              │ the scene           │
              └─────────────────────┘

  CatStats ◀── StatsBarUI (3 UI Sliders, updated every frame)
  CatStats ◀── CatTreat (trigger pickup → RestoreHunger → Destroy)
  CatStats ◀── CatController (DrainStamina / RegenStamina while sprinting)
  CatController.SetMudStuck(bool) ◀── MudHindrance (only caller today)
```

**The core idea:** props in the world are tagged with `TailInteractable`. The tail
(a child object system under the cat) periodically *notices* nearby tagged props and
*picks one to misbehave with*. Each misbehavior is implemented by a dedicated script
(`TailEvents/` folder — currently only `MudHindrance`).

---

## 2. Script reference

### Player

| Script | Attached to | Responsibility |
|---|---|---|
| `CatController.cs` | `Cat` | Movement: input → rotate → sprint/stamina → gravity → `CharacterController.Move`. Also applies mud slowdown. |
| `CatStats.cs` | `Cat` | Health / stamina / hunger values + `TakeDamage`, `DrainStamina`, `RegenStamina`, `RestoreHunger`. |
| `CatInput.cs` | *(static class, no component)* | Thin wrapper over the **legacy Input Manager**: `Move` (WASD/arrows, clamped) and `Sprint` (Left Shift). |
| `CameraTracker.cs` | `Main Camera` | `LateUpdate` smooth-damp follow of `target` with an offset, always looking at it. |

### Tail system

| Script | Attached to | Responsibility |
|---|---|---|
| `TailInteractable.cs` | props (currently only `TestCube`) | Marker component: `TailTargetType` enum (`Mud`, `Lamppost`, `Dog`, `Other`) + optional `grabPoint` transform. |
| `TailDetector.cs` | `TailDetection` | Maintains the list of `TailInteractable`s inside its trigger sphere; `GetNearbyTarget(type)` returns the closest one of a type. |
| `TailBehaviorController.cs` | `TailSystem` | **The brain.** Periodically rolls *whether* the tail acts and *which* behavior, based on hunger gates + chance + cooldown; dispatches to the right handler. |
| `TailController.cs` | `TailSystem` | Plays tail animations via Animator triggers (`Grab`, `Pull`, `Release`, `OutOfMud`) and holds `currentGrabPoint`. |
| `MudHindrance.cs` (`TailEvents/`) | `TailSystem` | **Mud mechanic (complete).** Hooks a mud patch, reels the cat in (shared drag), then slows it until it walks `escapeRange` away. |
| `LamppostSnare.cs` (`TailEvents/`) | `TailSystem` | **Lamppost snare (v1, play-tested).** 3-phase state machine: Hooked (0.5 s) → Dragging (shared tug-of-war) → Snared (roots the cat; TEMP 4 s auto-release). `IsActive` guards event overlap. |
| `TreatFlick.cs` (`TailEvents/`) | `CatTreat` model instance | **Treat interference (complete).** Distance zone (16) → tail wind-up (0.3 s) → scripted arc flick (12 u / 0.4 s + 4 arc) → 0.3 s grab window. Auto-finds the cat; `IsFlicking` (static) blocks other tail events. |

### Collectibles & UI

| Script | Attached to | Responsibility |
|---|---|---|
| `CatTreats.cs` → class **`CatTreat`** | `CatTreat` model instance | Trigger pickup: restores `hungerRestore` hunger, then destroys itself. |
| `StatsBarUI.cs` | `PlayerStatsUI` | Binds 3 UI `Slider`s to `CatStats` and refreshes them every frame. |

> Note: file is named `CatTreats.cs` but the class inside is `CatTreat` — search for
> the class name, not the file name.

---

## 3. Detailed script notes

### `CatController` (player movement)

- `[RequireComponent]` guarantees `CharacterController` + `CatStats`.
- `Awake` caches `CharacterController`, `CatStats`, and `Animator`
  (`GetComponentInChildren` — finds the Animator on the cat model child).
- `Update` pipeline, in order:
  1. Read `CatInput.Move` → direction vector (XZ plane).
  2. Rotate toward movement direction (`turnSpeed` deg/s).
  3. Sprint logic: sprinting drains stamina via `stats.DrainStamina(multiplier)`
     (multiplier ×1.6 while mud-stuck), otherwise `stats.RegenStamina()`.
     Sprint is blocked while `stats.isExhausted`.
  4. Speed = `walkSpeed` (× `sprintMultiplier` if sprinting, × `mudSpeedMultiplier`
     if `isMudStuck`).
  5. Animator float `Speed` = `0` idle / `0.5` walk / `1` sprint (smoothed).
  6. Gravity + `controller.Move(...)`.
- **`SetMudStuck(bool)`** is the public entry point used by `MudHindrance`. It only
  flips `isMudStuck`; speed/stamina effects are applied in `Update`.

### `CatStats`

- `Awake` sets `health/stamina/hunger` to their max values (serialized scene values
  of `0` for current stats are therefore harmless).
- `Update` drains hunger by `hungerDrainPerSecond` (⚠️ **currently `0` in the scene**
  — a temporary test value; intended: `maxHunger = 100` with drain `> 0`, see
  MECHANICS_STATUS.md §2).
- `DrainStamina` sets `isExhausted` at 0; `RegenStamina` clears it at
  `recoverThreshold` (25). Sprint is gated on `isExhausted`.
- `TakeDamage(float)` exists for future dog attacks — **nothing calls it yet**.
- `RestoreHunger(float)` clamps to `[0, maxHunger]` — called by `CatTreat`.

### `TailInteractable` (target marker)

- `TailTargetType` enum: `Mud`, `Lamppost`, `Dog`, `Other` (value `0..3`).
- `grabPoint`: where the tail visually reaches. `GetGrabPosition()` falls back to
  `transform.position` when no grab point is set.
- Warns in `Awake` if `grabPoint` is unassigned (non-fatal).

### `TailDetector` (trigger tracking)

- Uses `OnTriggerEnter/Exit` on its own GameObject (the `TailDetection` child with a
  **trigger SphereCollider, radius 11**).
- Uses `GetComponentInParent<TailInteractable>()`, so colliders on children of a
  tagged object still count.
- `GetNearbyTarget(type)` → closest interactable of that type (squared-distance).
- `nearbyObject` (public, visible in Inspector) = closest of *any* type — kept for
  debugging.

### `TailBehaviorController` (the troublemaker brain)

Runs `CheckAutonomousBehavior()` every frame, which internally is gated:

1. **Hard blocks:** missing references, or `catController.isMudStuck`
   (no new events while already stuck in mud).
2. **Timer:** first check after `behaviorCheckInterval`, then every interval.
3. **Hunger gates** — which behaviors are *unlocked*:

   | Behavior | Unlocks when |
   |---|---|
   | Mud | `hunger <= 80` |
   | Lamppost | `hunger <= 60` |
   | Dog | `hunger <= 40` |

   Design intent: hunger slowly falls → the tail gets progressively meaner; eating
   treats raises hunger → tail calms down.
4. **Chance roll:** `Random.value > behaviorChance` → abort. *(Scene sets
   `behaviorChance = 1`, i.e. always proceeds — used for testing.)*
5. **Target query:** for each unlocked type, ask `TailDetector.GetNearbyTarget(type)`.
   Keep only types that actually have a nearby target.
6. **Pick** one available target at random, then `PerformBehavior(target)`:
   - sets `tailController.currentGrabPoint` to the target's grab point,
   - starts the behavior cooldown (`behaviorCooldown` seconds),
   - `switch (target.targetType)`:
     - `Mud` → `mudHindrance.StartMudHindrance(target)`
     - `Lamppost` → `tailController.GrabObject()` — **placeholder, animation only**
     - `Dog` → `tailController.GrabObject()` — **placeholder, animation only**

   ➡️ **This switch is the extension point for the three pending mechanics.**

### `TailController` (animation driver)

- Holds a reference to the cat model's `Animator` (assigned in scene).
- Methods just fire Animator triggers and log:
  `GrabObject()`, `ReleaseObject()`, `StartMudPull()`, `EscapeMud()`.
- `Update()` is intentionally empty (reserved).
- The trailing comment in the file lists planned future actions (flick treats,
  taunt dogs, grab other objects).

### `MudHindrance` (reference implementation for new mechanics)

Lifecycle (three phases — same shape as `LamppostSnare`):

1. `StartMudHindrance(TailInteractable mud)` — called by `TailBehaviorController`.
   - Refuses if an event is already active (`State != Idle`).
   - Enters **Hooked**: `tailController.StartMudPull()` → `Pull` trigger;
     the cat is still free to run during `hookDuration` (0.5 s).
2. **Dragging** (`BeginDrag`): `catController.StartDrag(grabPosition, dragSpeed,
   dragResistance)` — shared tug-of-war reel (same code path as the lamppost).
   Ends when within `arrivalDistance` (12, horizontal) or `maxDragSeconds` (5)
   forces arrival with a warning.
3. **Stuck** (`EnterMud`): `StopDrag()` + `SetMudStuck(true)` +
   `mudSpeedMultiplier = movementMultiplier` → speed ×`mudSpeedMultiplier`,
   stamina drain ×`mudStaminaDrainMultiplier`.
4. Every frame `CheckMudEscape()` — distance cat ↔ mud grab position ≥ `escapeRange`
   *(scene value **30**)* → `EscapeMud()`.
5. `EscapeMud()` — `StopDrag()`, `SetMudStuck(false)`, `tailController.EscapeMud()`
   (`OutOfMud` trigger), clears `currentMud`. Also the abort path if the mud
   patch disappears mid-event.

> New tail mechanics should follow this pattern: a script in `TailEvents/`, a public
> `Start...()` entry point, per-frame checks, and cleanup that restores cat state.

### `LamppostSnare`

Lifecycle (three phases — same shape as `MudHindrance`):

1. `StartSnare(TailInteractable pole)` — called by `TailBehaviorController`.
   - Refuses if already active or if `mudHindrance.IsActive`.
   - Enters **Hooked**: `tailController.GrabObject()` → `Grab` trigger; cat free
     for `hookDuration` (0.5 s).
2. **Dragging** (`BeginDrag`): `catController.StartDrag(grabPosition, dragSpeed,
   dragResistance)` — shared tug-of-war reel. Ends within `snareDistance` (10) or
   `maxDragSeconds` (5) forces it with a warning.
3. **Snared** (`EnterSnare`): `catController.SetSnared(true)` → cat rooted,
   input zeroed. TEMP auto-release after `autoReleaseSeconds` (4) — **placeholder
   for the Step 6 escape choice**.
4. `ReleaseSnare()` — `SetSnared(false)`, `tailController.ReleaseObject()`
   (`Release` → `Release_Tail` → idle), clears `currentSnare`.
- `IsActive` (public) → checked by `TailBehaviorController` **and**
  `TreatFlick`, so mud/snare/treat events never overlap.

### `TreatFlick`

Attached to the **treat** (same GameObject as `CatTreat`) — no extra collider,
no Inspector wiring.

1. `Start()`: `FindFirstObjectByType<CatController>()` (one cat), then caches
   `TailController`/`MudHindrance`/`LamppostSnare` from the cat. Disables itself
   with a warning if no cat found.
2. **Idle** (`CheckForFlick`, every frame): fires only if no other flick is
   active (`IsFlicking`, static), grab window closed (`flickCooldown` since last
   landing), no mud/snare event, and horizontal cat distance ≤
   `flickZoneRadius` (16).
3. **WindUp** (`windUpDuration` 0.3 s): `tailController.GrabObject()` → `Grab`.
   If the cat touches the treat, `CatTreat` destroys it and the flick fizzles
   (safe mid-flick).
4. **Flying** (`flyDuration` 0.4 s): `ReleaseObject()` → `Release`, then the
   treat is lerped along `flickDistance` (12) with a parabola of `arcHeight` (4).
5. **Landed**: back to Idle, `cooldownEndTime = now + flickCooldown` (0.3 s) —
   the cat's grab window.
6. `OnDestroy()` clears `IsFlicking` if this flick was mid-flight, so an
   eaten-mid-air treat can't block the tail forever.

> Balance knobs (all public, tune in Inspector): `flickZoneRadius`,
> `windUpDuration` (the sprint-vs-walk race), `flickDistance`/`flyDuration`
> (flick speed vs. walk 20 / sprint 32), `flickCooldown` (grab window).

### `CatTreat`

- `OnTriggerEnter` → `GetComponentInParent<CatStats>()` on the other object →
  `RestoreHunger(hungerRestore)` → `Destroy(gameObject)`.
- Works because the treat has a **trigger BoxCollider** and the cat has a
  `CharacterController` (which generates trigger callbacks).
- Scene value: `hungerRestore = 25`.
- **Paired with `TreatFlick`** (same GameObject): the flick's distance check
  (zone 16) fires long before the pickup trigger (~8), so the tail always gets
  first refusal. Eating mid-wind-up or mid-flight just destroys the treat — the
  flick code handles it via `OnDestroy`.

### `StatsBarUI`

- `Start`: configures slider min/max from `CatStats` max values.
- `Update`: copies current values into the sliders. Null-safe (logs once if
  `catStats` missing).

---

## 4. Runtime flows

### 4.1 Movement (every frame)

```
CatInput.Move ─► dir
dir ─► rotate model (turnSpeed)
Sprint held & !exhausted ? ─► DrainStamina (×1.6 if mud) : RegenStamina
speed = walkSpeed × (sprint? ×1.6) × (mudStuck? ×0.5)
animator.SetFloat("Speed", 0 / 0.5 / 1)
gravity integration ─► CharacterController.Move
```

### 4.2 Tail autonomy (the "tail hates you" loop)

```
every behaviorCheckInterval (scene: 2s):
    if mud-stuck or cooldown active → return
    unlocked = [Mud if hunger≤80, Lamppost if hunger≤60, Dog if hunger≤40]
    roll behaviorChance (scene: 1.0) → maybe abort
    targets = [nearest nearby TailInteractable for each unlocked type]
    pick random target → PerformBehavior:
        currentGrabPoint = target.grabPoint
        cooldown = behaviorCooldown (scene: 8s)
        switch(type):
            Mud      → MudHindrance.StartMudHindrance  ✅ full mechanic
            Lamppost → TailController.GrabObject()     ⚠️ animation only
            Dog      → TailController.GrabObject()     ⚠️ animation only
```

### 4.3 Mud event (only complete mechanic today)

```
start:  SetMudStuck(true) → speed×0.5, stamina drain×1.6, anim "Pull"
        (tail can't start other events while stuck)
escape: distance(cat, mud) ≥ 30 → SetMudStuck(false), anim "OutOfMud"
```

---

## 5. Animation contract

The Animator on the cat model (`Test.fbx` child under `Cat`) uses
**`Assets/Assets/CatPlayer Controller.controller`** (assigned as a scene override on
the model instance). The code and controller agree on these parameters:

| Parameter | Type | Set by | Purpose |
|---|---|---|---|
| `Speed` | Float | `CatController` | 0 idle / 0.5 walk / 1 run (damped) |
| `Pull` | Trigger | `TailController.StartMudPull` | Tail yanked toward mud |
| `Grab` | Trigger | `TailController.GrabObject` | Tail grabs an object (lamppost/dog) |
| `Release` | Trigger | `TailController.ReleaseObject` | Let go of the object |
| `OutOfMud` | Trigger | `TailController.EscapeMud` | Tail pops out of mud |

Controller structure: **Base Layer** (locomotion: Idle/Walking, driven by `Speed`)
+ **Tail layer** (Idle_Tail / Reaching_Tail / Pulled_Tail / Release_Tail) masked by
`TailAvatarMask.mask` so tail poses blend over locomotion.

> ⚠️ `Assets/Assets/PlayerCat - Copy.controller` is a **different, unused**
> controller (it has *no* parameters). Don't wire anything to it.

**If you add a new tail mechanic with its own animation**, add a trigger parameter
here, to `TailController` (follow the existing `readonly string` pattern), and to
the controller asset — then document it in this table.

---

## 6. Input notes

- **Gameplay** uses the **legacy Input Manager** through static class `CatInput`
  (`Input.GetAxisRaw`, `Input.GetKey(KeyCode.LeftShift)`).
- Project setting `activeInputHandler: 2` = **Both**, so legacy input works even
  though the Input System package is installed.
- **UI** (`EventSystem`) uses `InputSystemUIInputModule` (new Input System) — this
  mix is intentional and currently works.
- `Assets/InputSystem_Actions.inputactions` exists (template leftover) but gameplay
  does **not** use it. If you migrate input later, do it through `CatInput` only —
  everything reads input from that one class.

---

## 7. Physics / trigger prerequisites (important for new mechanics)

For `TailDetector.OnTriggerEnter` to fire between the tail's trigger sphere and a
prop, **at least one side needs a Rigidbody** (Unity trigger rule):

- ✅ `TestCube` (mud stand-in) has a **Rigidbody** → detection works today.
- ⚠️ Lampposts are static MeshColliders with **no Rigidbody**. When adding
  `TailInteractable` to lampposts, **verify detection in Play mode**; if it doesn't
  fire, add a *kinematic* Rigidbody to `TailDetection` (or to each lamppost).
- The cat's `CharacterController` generates trigger callbacks for the treat pickup
  (that path already works).

Marked "verify in testing" wherever it matters — see
[MECHANICS_STATUS.md](MECHANICS_STATUS.md).
