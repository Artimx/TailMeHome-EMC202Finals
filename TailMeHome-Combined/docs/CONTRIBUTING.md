# Contributing / Working Conventions

This project is a **short indie demo with limited time**. The rules below keep the
codebase small, consistent, and easy for any developer (or AI agent) to pick up.
They mirror how the existing code was written — follow the established patterns.

---

## 1. Collaboration rules

1. **Inspect before implementing.** Read the relevant scripts, GameObjects, and
   components first. Understand the current system before proposing changes.
   The docs in `docs/` are your starting point — but **re-verify against the
   actual files**, they can drift.
2. **Build upon existing systems.** Reuse scripts, fields, and components
   (`TailInteractable`, `TailDetector`, `TailBehaviorController`'s switch,
   `CatStats`, `SetMudStuck`-style flags) instead of creating parallel machinery.
   Avoid duplicate functionality.
3. **Keep it manageable.** Clean, modular, beginner-friendly code. Prefer several
   small single-purpose scripts over one long one — but don't fragment so far that
   maintainability suffers. `MudHindrance` (~100 lines) is the size target.
4. **Guide step by step.** Break work into small tasks: what to create, which
   GameObjects to modify, what to attach, how to configure the Inspector.
5. **Explain the code.** When writing or modifying C#, explain the important
   sections. Prefer delivering the **complete updated script** over snippets.
6. **Test before proceeding.** After each major step, verify in Unity Play mode
   (checklist in §5). Don't stack untested changes.
7. **Respect the scope.** Functionality, player experience, and reliability over
   features. No speculative systems (no save system, no config frameworks, no
   dependency injection, etc.).
8. **Never assume.** If something about the existing implementation is unclear,
   inspect the file or ask. Don't assume a system exists "because Unity projects
   usually have one" — this project has **no prefabs, no asmdefs, no event bus,
   no scriptable-object config**, for example.

---

## 2. Code style (match the existing scripts)

Observed conventions — follow them:

```csharp
using UnityEngine;

// Short class-level comment explaining what this does (1-3 lines).
public class Example : MonoBehaviour
{
    [Header("Required References")]
    public CatController catController;      // public = wired in Inspector

    [Header("Settings")]
    [Range(0.1f, 1f)]
    public float multiplier = 0.5f;

    [Tooltip("Plain-English explanation shown in the Inspector.")]
    public float escapeRange = 12f;

    private bool isStuck;                   // private runtime state

    // Awake runs once when the object loads.
    void Awake()
    {
        // Auto-wire with fallback so scenes keep working if a field is empty.
        if (catController == null)
            catController = GetComponentInParent<CatController>();
    }

    // Update runs every frame.
    void Update()
    {
        CheckEscape();
    }

    // ---- 1. SECTION NAME ----
    // One-line explanation of WHY this exists.
    void CheckEscape() { /* ... */ }
}
```

Key points:

- **`[Header]` groups** separate References / Settings / runtime state.
- **Public fields** for anything Inspector-wired; **private** for runtime state.
- **`Awake` auto-wiring** with null-checks (`GetComponent` /
  `GetComponentInParent` / `GetComponentInChildren`) — Inspector assignment is a
  convenience, not a hard requirement.
- **Numbered section comments** `// ---- 1. NAME ----` inside methods/classes.
- **Lifecycle comments** (`// Awake runs once...`, `// Update runs every frame...`).
- **`Debug.Log` at every state transition** (start/escape/damage/behavior chosen)
  — this project relies on the Console for testing.
- **Defensive null checks** with `Debug.LogWarning/Error` for missing wiring.
- No LINQ, no coroutines unless necessary, no design patterns beyond what's
  already here. Plain Unity idioms only.
- Animator parameter names live as `private readonly string` fields in
  `TailController` — keep that pattern for new triggers.

---

## 3. Where things go

| What | Where |
|---|---|
| New tail-mechanic handler (e.g. `LamppostSnare`, `TreatFlick`, `TailTaunt`) | `Assets/Scripts/TailEvents/` — one script per mechanic, mirroring `MudHindrance` |
| New player/stat/UI logic | `Assets/Scripts/` (or `Assets/Scripts/UI Scripts/` for UI) |
| Wiring a new mechanic into the brain | Add a `case` in `TailBehaviorController.PerformBehavior()` — **replace the placeholder `GrabObject()` call** for that type |
| New interactable props | Scene objects with `TailInteractable` (recipe: SCENE_SETUP.md §5) — there are no prefabs to edit |
| New animation parameters | `TailController` (readonly string) + `CatPlayer Controller.controller` + table in CODEBASE.md §5 |
| Art/models/controllers | `Assets/Assets/` (note the nested name) |

Never edit: `Library/`, `Logs/`, `GeneratedAssets/`, `Packages/` lockfiles,
`UserSettings/`.

---

## 4. Adding a new tail mechanic — checklist

The established pattern (mud is the template):

1. **Confirm the gate:** the mechanic's `TailTargetType` exists in
   `TailInteractable.cs` (add to the enum if it's a brand-new type).
2. **Scene targets:** add `TailInteractable` + `GrabPoint` to props (and verify
   trigger detection — CODEBASE.md §7 / SCENE_SETUP.md §4).
3. **Handler script** in `TailEvents/`:
   - `public void Start...(TailInteractable target)` entry point,
   - applies the effect to the cat (flag on `CatController`, or direct
     `CatStats` calls),
   - per-frame escape/progress check,
   - cleanup restoring all state + `Debug.Log` on start/end,
   - references auto-wired in `Awake`.
4. **Brain wiring:** add/replace the `case` in `TailBehaviorController` to call
   your handler (keep the existing cooldown/`currentGrabPoint` behavior).
5. **Animation (optional):** new trigger via `TailController` + controller asset.
6. **Feedback:** log lines, UI, sound — whatever the mechanic needs to feel
   intentional rather than random.
7. **Test (§5) before moving on.**
8. **Update docs:** status table in README, `docs/MECHANICS_STATUS.md`, and any
   new Inspector values in `docs/SCENE_SETUP.md`.

---

## 5. Test checklist (per mechanic)

Run in Unity Play mode on `Level1`:

- [ ] Console has **no errors** (warnings reviewed).
- [ ] Behavior **triggers** under the right conditions (hunger gate! see
      MECHANICS_STATUS.md §2 — several mechanics are currently gate-locked).
- [ ] Behavior **cannot re-trigger** during its cooldown / while another event
      runs.
- [ ] Player-facing effect matches design (slow/root/damage/flick…).
- [ ] Mechanic **ends cleanly** — movement, stamina, and flags fully restored.
- [ ] Animator triggers fire (Console logs from `TailController`).
- [ ] UI still updates (health/stamina/hunger bars).
- [ ] Repeated triggering (10×) doesn't leak state or spam errors.

Tip: for fast testing of gates/chances, temporarily set
`TailBehaviorController.behaviorChance = 1` and a short `behaviorCheckInterval`
(the scene is already configured this way) — **revert to sane values for the
demo** before release.

---

## 6. Known landmines (don't regress these)

- **`CatTreats.cs` contains class `CatTreat`** — file ≠ class name.
- **`PlayerCat - Copy.controller` is unused** (no parameters). The live controller
  is **`CatPlayer Controller.controller`** (scene-assigned override on the cat
  model).
- **The cat model is `Test.fbx`** (the **latest** version — `PlayerCat - Copy.fbx`
  and `CatPlayer1.fbx` are older), instanced under `Cat` — renaming/replacing it
  breaks the Animator reference `TailController` uses and orphans the clips.
- **Hunger tuning in scene** (`maxHunger 70`, drain `0`) is a **temporary test
  override** — intended values are 100/100/100 with drain `> 0`; the test values
  currently lock out the lamppost/dog gates (MECHANICS_STATUS.md §2).
- **Trigger detection needs a Rigidbody on one side** — `TestCube` has one;
  lampposts don't (CODEBASE.md §7).
- **Two input systems coexist** (legacy for gameplay, Input System package for
  UI); `activeInputHandler: 2` must stay **Both** while `CatInput` uses legacy API.
- **No prefab assets** — per-instance scene edits are normal here; don't "fix"
  this by creating prefabs unless the user asks.
- **`MainMenu.unity` is empty and not in Build Settings** — don't reference it
  from gameplay code without confirming.
