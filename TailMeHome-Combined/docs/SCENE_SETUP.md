# Level1 Scene Setup

Verified against `Assets/Scenes/Level1.unity` (the only scene in Build Settings).
Inspector values below are the **actual serialized scene values**, which sometimes
differ from script defaults — always trust this table when reasoning about behavior.

---

## 1. Hierarchy

```
Level1
├── Main Camera                 [CameraTracker, UniversalAdditionalCameraData]
├── Directional Light           [UniversalAdditionalLightData]
├── Global Volume               [Volume — URP post-processing]
├── EventSystem                 [InputSystemUIInputModule]
├── Canvas                      [Canvas, CanvasScaler, GraphicRaycaster]
│   ├── BarBorder               [HorizontalLayoutGroup]
│   │   ├── Health
│   │   │   ├── HealthBar       [Slider] → Background, Fill Area/Fill
│   │   │   └── Icon            [Image]
│   │   ├── HungerBar           [Slider] → Background, Fill Area/Fill
│   │   └── StaminaBar          [Slider] → Background, Fill Area/Fill
│   ├── Button                  [Button, Image]
│   └── GUI                     [Image, alpha 0 — invisible full-screen layer]
├── PlayerStatsUI               [StatsBarUI → catStats + 3 sliders]
├── Cat                         [CharacterController, CatStats, CatController]
│   ├── Test                    ← cat MODEL instance (Test.fbx), scale (5, 5, 3)
│   │                            [Animator → CatPlayer Controller.controller]
│   ├── TailSystem              [TailController, TailBehaviorController, MudHindrance]
│   └── TailDetection           [SphereCollider (trigger, r=11), TailDetector]
├── TestCube                    ← MUD stand-in
│   │   [MeshFilter, MeshRenderer, BoxCollider, Rigidbody,
│   │    TailInteractable (type=Mud, grabPoint=GrabPoint)]
│   └── GrabPoint               (empty Transform — where the tail reaches)
│
├── Neighborhood2               (map model instance + ~171 scene MeshColliders)
├── Lamppost × 12               (model instances, ~2 MeshColliders each —
│                                NO TailInteractable yet)
├── flower_bush × 7             (MeshCollider each)
├── fallen_log × 4              (MeshCollider each)
├── rock_cluster × 7            (NO colliders)
└── CatTreat × 1                [CatTreat script, BoxCollider (trigger)]
```

Notes:

- The cat's **visual model + Animator** come from **`Test.fbx`** — per the
  developer this is the **latest, updated** cat model (`PlayerCat - Copy.fbx` and
  `CatPlayer1.fbx` are older versions). Instanced under `Cat`, scaled `(5, 5, 3)`.
  It also contains all current animation clips (locomotion + tail states).
- There are **no `.prefab` assets** in the project — everything above is either a
  plain GameObject or a directly-instanced FBX model.
- The cat model instance's **`m_Controller` is overridden in the scene** to
  `Assets/Assets/CatPlayer Controller.controller`.

---

## 2. Inspector values (scene-serialized)

### `Cat` — CatController

| Field | Scene value | Script default |
|---|---|---|
| walkSpeed | 20 | 20 |
| turnSpeed | 720 | 720 |
| gravity | -20 | -20 |
| sprintMultiplier | 1.6 | 1.6 |
| mudSpeedMultiplier | 0.5 | 0.5 |
| mudStaminaDrainMultiplier | 1.6 | 1.6 |
| isMudStuck | false (runtime flag) | false |

### `Cat` — CatStats

| Field | Scene value | Notes |
|---|---|---|
| maxHealth | 100 | |
| maxStamina | 100 | |
| drainPerSecond | 25 | sprint drain |
| regenPerSecond | 15 | |
| recoverThreshold | 25 | sprint unlocks again here |
| **maxHunger** | **70** | *(default is 100)* |
| **hungerDrainPerSecond** | **0** | ⚠️ *(default is 1)* — hunger never drops right now |
| health / stamina / hunger | 0 | overwritten by `Awake()` at runtime |

> ⚠️ **The max values above are temporary test overrides.** Per design, all three
> max stats are **100** (health / stamina / hunger) in the final demo;
> `maxHunger = 70` and `hungerDrainPerSecond = 0` were set manually to test
> functions. Restoring `100` / drain `> 0` also re-opens the lamppost & dog
> hunger gates (see MECHANICS_STATUS.md §2).

### `TailSystem` — TailBehaviorController

| Field | Scene value | Notes |
|---|---|---|
| stats, tailDetector, tailController, catController, mudHindrance | all assigned | |
| **behaviorChance** | **1** | *(default 0.25)* — always rolls; used for testing |
| **behaviorCheckInterval** | **2** | *(default 5)* seconds |
| behaviorCooldown | 8 | seconds between events |

### `TailSystem` — MudHindrance

| Field | Scene value | Notes |
|---|---|---|
| catController, tailController | assigned | |
| movementMultiplier | 0.5 | |
| **escapeRange** | **30** | *(default 12)* distance to walk free |
| currentMud | none | runtime |

### `TailSystem` — TailController

| Field | Scene value |
|---|---|
| animator | assigned → Animator on the `Test` cat model |
| currentGrabPoint | none (runtime) |

### `TailDetection` — colliders & TailDetector

| Component | Setting |
|---|---|
| SphereCollider | **Is Trigger = true**, Radius = **11**, center (0,0,0) |
| TailDetector | no serialized fields (list is runtime-only) |

### `TestCube` — the mud target (template for new targets)

| Component | Setting |
|---|---|
| BoxCollider | Is Trigger = **false** (physical cube) |
| Rigidbody | present (needed so trigger events fire — see §4) |
| TailInteractable | `targetType = Mud (0)`, `grabPoint → child GrabPoint` |

### `Main Camera` — CameraTracker

| Field | Scene value | Script default |
|---|---|---|
| target | `Cat` transform | — |
| **offset** | **(0, 55, -40)** | *(default (0, 12, -7))* — high over-the-shoulder view |
| smoothTime | 0.15 | 0.15 |

### `PlayerStatsUI` — StatsBarUI

| Field | Scene value |
|---|---|
| catStats | assigned → `Cat`'s CatStats |
| healthSlider / hungerSlider / staminaSlider | assigned → the three sliders under `Canvas/BarBorder` |

### `CatTreat` (model instance)

| Field | Scene value |
|---|---|
| hungerRestore | 25 |
| BoxCollider | Is Trigger = **true** (added in scene) |
| `TreatFlick` component | add to the **same GameObject** — no fields to wire (`Start()` finds the cat itself) |

---

## 3. Environment inventory

| Model | Count in scene | Colliders | TailInteractable? |
|---|---|---|---|
| `Neighborhood2.fbx` (map) | 1 | ~171 MeshColliders (added in scene) | no |
| `Lamppost.fbx` | 12 (`Lamppost`, `Lamppost (1)`…`(22)`) | 23 MeshColliders total | **no — needs one for the Lamppost Snare** |
| `flower_bush.fbx` | 7 | 1 each | no |
| `fallen_log.fbx` | 4 | 1 each | no |
| `rock_cluster.fbx` | 7 | **none** (walk-through) | no |
| `CatTreat.fbx` | 1 | trigger BoxCollider + `CatTreat` | n/a (own pickup script) |
| `Test.fbx` (cat model) | 1 (under `Cat`) | — | n/a |

All prop colliders are **non-trigger scene components added on top of model
instances** (there are no prefab assets to edit — changes must be made per scene
instance or via a new script).

---

## 4. Physics & trigger rules (read before adding interactables)

`TailDetector` receives `OnTriggerEnter` when **at least one of the two objects
involved has a Rigidbody or a CharacterController**:

- ✅ Works today: the cat has a **CharacterController**, so detection fires
  against plain static colliders too — **verified in play tests with a
  Rigidbody-less lamppost**. Props do *not* need their own Rigidbody.
- ✅ `TestCube` also has a (kinematic) Rigidbody + `TailInteractable`.
- The treat pickup works via the cat's `CharacterController` (already proven).
- `TreatFlick` needs **no collider at all** — it uses a distance check in
  `Update`.

---

## 5. Recipe: adding a new tail target (e.g. a lamppost)

1. Select the prop (e.g. `Lamppost (5)`).
2. **Add Component → `TailInteractable`.**
3. Set **Target Type** (`Lamppost` / `Dog` / …).
4. Create an empty child GameObject named `GrabPoint`, position it where the tail
   should visibly attach (e.g. base of the pole), then drag it into the
   **Grab Point** field. *(Leave empty only if grabbing at the object's origin is
   fine — a warning will be logged.)*
5. Ensure §4 (Rigidbody/trigger) is satisfied — test in Play mode.
6. The tail will now be able to pick this target once its hunger gate unlocks
   (see MECHANICS_STATUS.md §2).
7. The actual *gameplay effect* still needs a handler script — see
   CONTRIBUTING.md §"Adding a new tail mechanic".

---

## 6. UI structure details

- `Canvas` — Screen Space Overlay with `CanvasScaler` + `GraphicRaycaster`.
- `BarBorder` — `HorizontalLayoutGroup` laying out the three stat bars.
- Each bar: `Slider` with `Background` + `Fill Area/Fill`; Health also has `Icon`.
- `PlayerStatsUI` (separate root object) holds `StatsBarUI`, which drives the
  sliders — the sliders themselves have no scripts.
- `Canvas/Button` and `Canvas/GUI` exist (template/placeholder UI); no behavior
  scripts are attached.
- `EventSystem` uses **`InputSystemUIInputModule`** (new Input System) while
  gameplay uses legacy input — both enabled (`activeInputHandler: 2`).

---

## 7. Other scenes & build

| Scene | In Build Settings? | Contents |
|---|---|---|
| `Assets/Scenes/Level1.unity` | ✅ yes (index 0, only entry) | full gameplay scene |
| `Assets/Scenes/MainMenu.unity` | ❌ no | placeholder: Main Camera + Directional Light only |

To add a scene to the build: **File → Build Settings → Add Open Scenes**.
