# Tail Mechanics — Status & Design Notes

The game's defining feature: **the tail is the antagonist**. Four mechanics are
planned. One is complete; three remain. This document records what exists today,
how the shared systems gate each mechanic, and what each pending mechanic needs.

---

## 1. Status summary

| # | Mechanic | Status | What exists already | What's missing |
|---|---|---|---|---|
| 1 | **Mud Interference** | ✅ Complete | Full `MudHindrance` script, mud target (`TestCube`), animations wired | Nothing — reference implementation |
| 2 | **Lamppost Snare** | ✅ ~75% | `LamppostSnare.cs` (3-phase: Hooked → Dragging → Snared), `CatController.SetSnared`/`StartDrag`, `TailInteractable` + GrabPoint wired on test lamppost, TEMP auto-release 4 s | **Step 5** pose snap; **Step 6** choose real escape (wait-timer vs. struggle/mash) to replace the TEMP 4 s timer; revert TEMP hunger gate to 60 |
| 3 | **Dog Taunting** | ❌ Not started | `TailTargetType.Dog` enum value; `case` in `TailBehaviorController`; `CatStats.TakeDamage()` API | Dogs don't exist anywhere in the project (no model, script, or scene object), the taunt handler, chase behavior, damage/death handling, UI feedback |
| 4 | **Cat Treat Interference** | ✅ ~90% | `CatTreat` pickup works (trigger → `RestoreHunger(25)` → destroy); `TreatFlick.cs` implemented: distance zone → wind-up → scripted arc → cooldown grab window (race-the-cooldown design) | Playtest feel/tuning of the public fields; optional sound/particle feedback |

---

## 2. How behaviors unlock — the hunger gate (shared system)

`TailBehaviorController.CheckAutonomousBehavior()` decides which mechanics can fire:

| Behavior | Unlocks when hunger ≤ |
|---|---|
| Mud | 80 |
| Lamppost | 60 |
| Dog | 40 |

**Design intent:** hunger slowly drains → the tail gets progressively more
mischievous; eating treats raises hunger → the tail calms down (fewer/unlocked
mechanics). This is the intended role of treats *and* the reason mechanic 4 matters.

### ⚠️ Current scene tuning (important)

**Intended values (per design): `maxHealth = 100`, `maxStamina = 100`,
`maxHunger = 100`.** The current scene values are **deliberate test overrides**
(set to test functions) — not the final tuning.

In `Level1`, `CatStats` is configured as **`maxHunger = 70`,
`hungerDrainPerSecond = 0`**:

- Hunger sits at 70 forever → **only Mud (≤80) can ever unlock**. Lamppost and Dog
  behaviors are currently unreachable — not because their code is missing, but
  because the gate never opens.
- Treats do nothing meaningful (hunger is already at max 70).

Before implementing mechanics 2–4, decide:

- **Option A (intended):** restore the designed values — `maxHunger = 100` and
  `hungerDrainPerSecond > 0` (script default 1/s → from full: Mud unlocks at
  ~20 s, Lamppost at ~40 s, Dog at ~60 s).
- **Option B:** keep the test values but lower the unlock thresholds in
  `TailBehaviorController` (e.g. 65 / 50 / 35) to match `maxHunger = 70` —
  only useful temporarily while testing.

Also note `behaviorChance` is set to **1** (100 %) and `behaviorCheckInterval` to
**2 s** in the scene — clearly testing values. The script defaults (0.25 / 5 s)
are more demo-appropriate. Re-tune before release.

---

## 3. Mechanic 1 — Mud Interference ✅ (reference implementation)

**Player-visible effect:** the tail hooks a mud patch → reels the cat in tail-first
(tug-of-war) → the cat moves at half speed and burns stamina faster until it walks
far enough away.

**Flow** (all pieces verified in scene):

1. Mud patches carry `TailInteractable(type=Mud)` + `grabPoint` child
   (currently `TestCube` — being replaced/scattered with real mud patches).
2. `TailBehaviorController` (hunger ≤ 80, chance roll, proximity-weighted pick)
   → `MudHindrance.StartMudHindrance(target)`.
3. `MudHindrance` runs three phases (same shape as `LamppostSnare`):
   - **Hooked** (0.5 s): `tailController.StartMudPull()` → trigger `Pull`;
     the cat is still free — reaction window.
   - **Dragging**: `catController.StartDrag()` reels the cat tail-first toward
     the grab point (tug-of-war: input fights the pull at `dragResistance` 0.35).
   - **Stuck**: `catController.SetMudStuck(true)` → `CatController` applies
     `speed × mudSpeedMultiplier (0.5)` and `staminaDrain × 1.6`.
     While any phase is active, `TailBehaviorController` refuses to start
     other events.
4. Per-frame distance check: cat ↔ mud ≥ **30** (`escapeRange`) →
   `SetMudStuck(false)` + `tailController.EscapeMud()` → trigger `OutOfMud`.

**Reusable pattern for mechanics 2–4:** a script in `Assets/Scripts/TailEvents/`
with a public `Start...(TailInteractable target)` entry point, per-frame checks,
cleanup restoring cat state, and `Debug.Log` feedback at each transition.

---

## 4. Mechanic 2 — Lamppost Snare (pending)

> *The tail wraps around a lamppost, restricting the cat's movement. The player
> must wait or perform a specific action to get free.*

**Implemented (`LamppostSnare.cs` in `TailEvents/`, play-tested):**

- Entry point `StartSnare(TailInteractable)` called from the
  `TailBehaviorController` switch (replaced the bare `GrabObject()` call).
- **Three-phase state machine** (mirrors `MudHindrance`):
  1. **Hooked** (0.5 s): `Grab` trigger plays; the cat is still free —
     reaction window.
  2. **Dragging**: `catController.StartDrag()` reels the cat tail-first with
     tug-of-war resistance (`dragSpeed` 14, `dragResistance` 0.35).
  3. **Snared**: `catController.SetSnared(true)` **roots the cat** (v1 hard
     stop), input zeroed — structured behind `leashRadius`-style fields so the
     free-roam leash upgrade can be enabled later (see below).
- Escape v1: TEMP auto-release after 4 s (`autoReleaseSeconds`) —
  **placeholder** until Step 6.
- `IsActive` property guards `TailBehaviorController` so events never overlap.

**Still needed:**

1. **Step 5 — pose snap:** snap the cat to a canonical pose/offset relative to
   the grab point when the snare starts (see "Animation & IK" below).
2. **Step 6 — real escape:** choose wait-it-out timer vs. struggle/mash action
   (design says "wait or perform a specific action"), then remove the TEMP
   4 s auto-release.
3. Tag the remaining lampposts with `TailInteractable(type=Lamppost)` +
   `GrabPoint` children (recipe: SCENE_SETUP.md §5) — note: the scene file on
   disk currently only shows the test lamppost tagged (re-verify + save).
4. Player-facing feedback: animation exists; add UI/prompt if needed.
5. ⚠️ Physics check **passed** for the test lamppost (plain collider, no
   Rigidbody — detection worked in play tests).
6. Revert the TEMP hunger gate in `TailBehaviorController` from ≤100 back to
   ≤60 before release.

### Animation & IK — not required (the "no IK bones" concern)

The cat model was authored in Blender **without IK bones**, which raises the
question of how the tail could grab poles at varying positions. **IK is only
needed if the tail must track a target while the body moves freely.** During a
snare the cat is rooted in place, so a **canned animation + pose snap** is fully
sufficient:

- **The needed clips already exist in `Test.fbx`:** `Cat_Armature|Reaching_Tail`,
  `Cat_Armature|Release_Tail`, `Cat_Armature|Pulled_Tail`,
  `Cat_Armature|Idle_Tail` — already wired to the `Grab` / `Release` / `Pull`
  triggers on the Tail layer of `CatPlayer Controller.controller`.
- The game pitch explicitly scopes tail visuals as "**simple animations** and
  randomized or timed events" — no IK is promised by the design.

**Recommended approach:**

1. Build the snare *logic* first (restrict movement + escape) — it works with the
   existing `Grab` animation as-is.
2. When the snare starts, **snap the cat into a canonical pose relative to the
   lamppost** (fixed offset + facing the grab point). The baked animation then
   lines up with the pole every time — and stays aligned, because the cat cannot
   move while snared.
3. Only if the alignment looks wrong in Play mode: re-author **one** wrap clip in
   Blender against a *proxy pole* matching the real lamppost's dimensions (still
   no IK — the proxy is fixed relative to the cat's origin), or as a last resort
   add Unity's Animation Rigging (`ChainIKConstraint` on the tail chain).
   The far top-down camera (`offset (0, 55, -40)`) hides small inaccuracies
   anyway.

### Future: free-roam leash upgrade (design's "tied to the lamp" version)

The original design idea is that the cat **can move freely but is tied to the
lamppost**. v1 ships rooted instead, but is structured for this upgrade:

1. Raise `LamppostSnare.leashRadius` above `0` and clamp the cat's position to
   that radius around the grab point (~15 lines — no rope physics needed).
2. Add a `LineRenderer` from the cat's tail base to the grab point so the
   "tie" is visible while roaming.
3. Play the baked `Reaching_Tail` clip only at the grab/release moments — while
   roaming, the baked pose can't stay glued to the pole (no IK), which is
   exactly why the visible line replaces it.

Cost: moderate, no IK required. Defer until the four core mechanics are done.

**Suggested first step:** place `TailInteractable` on one lamppost, log detection
in Play mode, *then* build the handler — this de-risks the physics question before
any code is written.

---

## 5. Mechanic 3 — Dog Taunting (pending)

> *The tail taunts nearby NPC dogs, provoking them into chasing the cat. The cat
> can take damage.*

**Already in place:**

- `TailTargetType.Dog` enum value + `case` → `GrabObject()` placeholder.
- `CatStats.TakeDamage(float)` — ready to receive damage.
- Health bar UI already displays health (`StatsBarUI`).
- `CatStats.maxHealth = 100` configured.

**Missing entirely (largest work item):**

1. **Dogs don't exist** — no dog model, script, scene object, or AI anywhere in
   the project. This mechanic needs a dog NPC system first:
   - dog model/placeholder in the scene,
   - `TailInteractable(type=Dog)` so the tail can target it (or the dog can be
     *reacted to* — decide whether the tail targets the dog or provokes it
     differently),
   - simple AI: idle → provoked (chase cat) → attack (contact → `TakeDamage`) →
     give up / return.
2. `TailTaunt` handler in `TailEvents/` (provocation trigger + any cooldown).
3. Damage feedback: hit reaction, invulnerability window, faint/game-over at
   `health <= 0` (nothing handles death yet), UI flash.
4. Hunger gate: Dog unlocks at ≤ 40 (§2).

**Dependency note:** this mechanic has by far the most prerequisites. If time is
short, implementing 2 and 4 first (both only need existing systems) is the lower
risk order.

---

## 6. Mechanic 4 — Cat Treat Interference (implemented — needs playtest)

> *Treats calm the tail, but the tail sometimes flicks them away when the cat
> approaches.*

**Already in place:**

- `CatTreat` (file `CatTreats.cs`) on `CatTreat.fbx` instance: trigger BoxCollider
  → `RestoreHunger(25)` → `Destroy(gameObject)`. Works today.
- Hunger system + gates: raising hunger via treats is what *calms* the tail (§2).
- Treats placed in the scene (more can be added freely — see recipe below).

**Implemented (`TreatFlick.cs` in `TailEvents/`):**

- Distance-based detection (`flickZoneRadius`, default **16**, horizontal only) —
  no extra collider, no `TailInteractable` on treats.
- **Race-the-cooldown** design (user decision): the tail needs `windUpDuration`
  (0.3 s) to rear back — from the zone edge a **sprint beats it, a walk doesn't**.
  If the cat reaches the treat during wind-up, `CatTreat` destroys it and the
  flick fizzles (mid-flick eat is safe).
- **Scripted arc** (user decision): treat flies `flickDistance` (12) over
  `flyDuration` (0.4 s ≈ 30 u/s — faster than walk 20, just under sprint 32)
  with an `arcHeight` (4) parabola. No Rigidbody.
- After landing, `flickCooldown` (0.3 s) is the cat's grab window before the
  tail can flick again.
- Guards both ways: won't interrupt mud/lamppost events, and
  `TreatFlick.IsFlicking` (static) blocks `TailBehaviorController` from starting
  events mid-flick. One flick at a time across all treats (one tail).
- References auto-resolve in `Start()` (`FindFirstObjectByType<CatController>`)
  — **no Inspector wiring needed**.

**Still open / to verify in playtest:**

1. Feel of the numbers above — all are public Inspector fields; tune without
   touching code (see "balance knobs" in `CONTRIBUTING.md`).
2. Feedback: currently logs only — sound/particle on flick is optional polish.
3. Interaction with pickup: flick fires from `Update` distance check *before*
   the pickup trigger can fire (zone 16 ≫ pickup radius), so no race.
4. Does a *collected* treat still calm the tail? Yes — unchanged (`CatTreat`).

**Adding more treats:** instance `Assets/Assets/CatTreat.fbx` into the scene, add
a trigger BoxCollider + the `CatTreat` component + the `TreatFlick` component
(no wiring — it finds the cat itself).

---

## 7. Backlog tail mechanics (from the design documents)

Listed in `docs/reference/Mechanics.txt` as *"(If plausible)"* — explicitly
optional; decide after the four core mechanics:

| Mechanic | Idea | Rough cost |
|---|---|---|
| Ragdoll trip | Ragdoll physics for the cat; the tail trips it occasionally | **High** — ragdoll + get-up logic; only if time allows |
| Opposite pull | Tail pulls the player against their movement direction | **Low-medium** — a directional offset in `CatController` while active; reuses the mud-style flag pattern |

Scope notes from the design documents:

- **Friendly cat NPCs don't move** (static interactables that deliver text) —
  much cheaper than dogs.
- **Hostile dog NPCs do move** — they need chase AI (§5).
- Treats *"temporarily calm the tail and reduce the **frequency** of its unwanted
  movements"* — exactly what the hunger gate does (§2); keep that coupling when
  tuning.

---

## 8. Other missing systems (outside the four mechanics)

Needed for a "fully playable demo" but not yet started:

| System | Status | Notes |
|---|---|---|
| NPC hint cats (×2) | ❌ | Give clues/directions; nothing exists yet |
| The cat's house / win condition | ❌ | `mainHouse` materials exist in `Assets/Assets/Map/Materials/` — a house model may exist in the map; no trigger/script |
| Damage consequences | ⚠️ | `TakeDamage` exists; no death/faint/game-over handling |
| Main menu | ⚠️ | `MainMenu.unity` empty, not in build |
| Treat placement/balance | ⚠️ | 1 treat in scene; hunger drain is off (§2) |
| Feedback polish (sounds, particles) | ❌ | No audio in project yet |

---

## 9. Suggested implementation order

Given dependencies and risk (for discussion — not a commitment):

1. **Fix hunger gating/tuning first** (§2) — otherwise mechanics 2–4 can never
   trigger in play.
2. **Lamppost Snare** — reuses the complete Mud pattern; environment already
   placed; only physics verification is uncertain.
3. **Cat Treat Interference** — mostly self-contained; only needs treats + one
   handler; also exercises the hunger system.
4. **Dog Taunting** — biggest scope (new NPC + AI + damage loop); do last or scope
   it down (e.g. one dog, one corridor).
