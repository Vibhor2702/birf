# Reference analysis (Phase 0.5)

Studied 2026-12-20 from shallow clones in `C:\Users\versu\_refs\` (outside the Unity project, git-ignored).
Method: searched for the mechanisms named in the spec and read those parts. This is not a full read of any repo.
Nothing is copied: no code, data, models, textures or audio. Every design below is our own C#.

"Read" means I read the source or document. "Names only" means I saw the function list, not the body.

---

## 1. gta-reversed (pedestrians, traffic, cameras, handling)

**Studied**
- Read: `source/game_sa/tHandlingData.h`, `Enums/eCamMode.h`, `PathFind.h` (node and link classes), first 230 lines of `Tasks/TaskTypes/TaskComplexWander.cpp`.
- Names only: `CarCtrl.cpp`, `Cam.cpp`, `Camera.cpp`, `PathFind.cpp`. Many `CarCtrl` bodies are very short in this checkout, so the traffic logic is mostly **not** recovered here.
- Not studied: `Streaming.cpp` and `Wanted.cpp`. Our hub is one scene and has no wanted level.

**How it works**
- *Path graph:* nodes hold position, width, link count and flags (dead end, switched off, don't wander, spawn probability). Car links also store direction and lanes each way, and a car's lane offset comes from the lane count. Pedestrian and car nodes are separate sets.
- *Pedestrians:* behaviour is a task that owns one sub-task at a time. Wander picks the next node roughly in the current heading (mostly straight on, sometimes a turn at junctions with 3+ links), walks there, then picks again. If every node is blocked it plays a "scratch head" idle and changes direction.
- *Handling:* one plain record per vehicle: mass, drag, centre of mass, traction, brake force, steering lock, suspension.
- *Camera:* one camera with a mode number and a separate process function per mode.

**Pros:** small data, cheap per frame, readable behaviour, a "confused" fallback that hides pathing failures and is funny.
**Cons:** 66 camera modes and full suspension data are far beyond our scope. The licence is not stated in the parts I read and the code derives from a commercial game.

**Decision: adapt.** `RoadGraph` (nodes + directed links + lane offset), `Pedestrian` as a small state machine with a confused state, `CarHandling` ScriptableObject with about 10 fields, `CameraService` with 6 mode classes. **Reject** streaming, wanted level and transmission simulation.

## 2. thunderclap (jump, smash, breakables, missions)

**Studied**
- Read: `README.md`, opening sections of `docs/destruction.md`, `docs/lua-scripts.md` and `docs/traversal.md` (§1, §2), `src/game/global/CJumpAction.cpp` around `vfunc_6`.
- Not studied: grab and throw source, and AI.

**How it works**
- *Charged jump:* holding jump fills a 0..1 charge. On release the charge blends flight time, height and distance, and the arc is solved from those. The jump has **its own gravity** instead of the world's. Designers tune "how high and how long", never raw force.
- *Breakables:* only pre-made props break. Each is a small state list (clean, damaged, destroyed, gone) naming visible pieces, colliders and effects. Buildings never fracture. Hits on them add a decal, dust and a sound chosen by surface material.
- *Moves:* a move is a set of timed tracks plus conditions for what may follow.
- *Missions:* flat scripts that call a large table of engine functions.

**Pros:** the jump model is exactly right for Baby Smash. State props are cheap and WebGL-friendly. This confirms the spec's "no full building destruction" rule.
**Cons:** a scripting language and 700+ bindings are overkill for four levels.

**Decision: adopt** jump-by-height-and-time (with our own numbers) and state props. **Adapt** missions into a small `LevelObjective` component. **Reject** embedded scripting.

## 3. SilentHillOrphan-PSP-recomp (horror look, code-made audio)

**Studied**
- Read: most of `launcher/src/synth.rs`.
- Matching lines only: `escape3d/host/gles.c` (fog and lighting state, 480×272 scaling).

**How it works**
- *Audio:* all generated. Bells and clangs are a few decaying sine partials at non-harmonic ratios. The drone is several detuned saws through a slowly moving low-pass. Static is filtered noise with random crackle. A simple comb and all-pass reverb glues it together.
- *Picture:* distance fog and simple lights at 480×272.

**Pros:** no audio files, so no download cost. Sounds eerie with very little code.
**Cons:** live synthesis needs an audio callback. Unity's `OnAudioFilterRead` is not supported on WebGL, so a direct port of the approach would fail there.

**Decision: adapt.** Our `SfxSynth` renders short clips **once at load** into `AudioClip`s with `SetData`, which needs no callback. Level 2 uses dark distance fog, few lights and a low internal resolution.

## 4. DSAnimStudio (timed combat events), GPL-3.0

**Studied**
- Read: parts of `DSAProj/DSAProj.Action.cs` and the enter/active/exit lines of `TaeEditor/TaeActionSimulationEnvironment.cs` (about 364-395).

**How it works:** an animation owns a list of events, each with a type, start time, end time and parameters. Each step compares previous and current time, giving every event three signals: entered, active, exited. The exact frame rate does not matter, because an event that starts *and* ends between two steps still fires.

**Pros:** one model drives hits, invulnerability, cancels, shake and sound.
**Cons:** the editor is a large desktop application. GPL-3.0 means no code may be reused.

**Decision: adopt the idea, write our own.** Proposed format:

```
AttackDef : ScriptableObject
  float duration; float damage; float knockback; AttackDef next;   // next = combo follow-up
  AttackEvent[] events;
AttackEvent { AttackEventType type; float start, end; float value; Vector3 offset; float radius; string key; }
AttackEventType { Hitbox, Invulnerable, CancelWindow, Move, Shake, HitStop, Sound, Telegraph, Vulnerable }
```
`AttackRunner` keeps `prev` and `now`, and raises Enter / Tick / Exit for each event. Each hitbox event hits a target once.

## 5. Spider-Man zip (fan game by Tyler Green)

**Studied**
- Extracted only `Controls.txt` and `Assembly-CSharp.dll`. The game was never run, and no models, textures or audio were extracted.
- Read: a filtered instruction listing of `SpiderMan.HandleShootingWeb`, `ReleaseWeb`, `HandleJumping`, `HandleFalling`, `DrawWeb` and `CameraManager.FollowTarget`, `HandleCameraCollisions`.

**How it works**
- Click casts a ray from the mouse (limited range). The hit must be above the player. It adds a Unity `SpringJoint` to that point, plays a randomly pitched web sound, and releases on mouse up or after 2 seconds.
- Falling gets heavier the longer you are in the air.
- The camera follows with `SmoothDamp` and pulls in with a sphere cast.

**Pros:** click, anchor, release is instantly understandable. The auto-release keeps players moving. The lagging camera sells speed.
**Cons:** the spring stretches and bounces, depends on the physics step, and is hard to tune. Force-based jumping is imprecise.

**Decision: adapt** the controls, the "anchor must be above you" rule and the camera lag. **Reject** the spring: we use a fixed-length rope constraint in the motor.

**Second look (2026-12-21), after the first swing felt awkward**
- Rejecting the spring was a mistake: the spring is what makes each swing start with a yank. The scene data was also unpacked, only to read tuning numbers (run 5, sprint 10, camera follow 0.2, pitch limit 35). No models, textures, animations or sounds were used.
- **Now adopted as ideas, written as our own code with our own numbers:** the web shortens on attach, a steady push plus lift while the anchor is well overhead, timed release, a trailing camera.
- **Still ours:** automatic anchor choice, heading hold, street clearance, wall glance and run-up, chaining.
- thunderclap: a sprint that builds into a damaging charge (Baby). gta-reversed: per-wheel spring force with limited damping (car).
- Articles: [Spider-Man design analysis](https://gamedeveloper.com/design/marvel-s-spider-man-design-analysis), [The Poor Man's Character Controller](https://www.gamedeveloper.com/design/the-poor-man-s-character-controller), [Custom car controller](https://maydave.github.io/posts/CusomCarController).

---

## Comparison

| Reference | Borrowed idea | Rejected idea | Our design |
|---|---|---|---|
| gta-reversed | node graph, sub-task pedestrians, handling record, camera modes | streaming, wanted level, suspension data | `RoadGraph`, `Pedestrian` FSM, `CarHandling`, `CameraService` |
| thunderclap | jump from height + time, state props, surface hit effects | embedded scripts, fracture | `JumpArc`, `BreakableProp`, `LevelObjective` |
| SilentHill ports | additive synth, fog as art direction | real-time audio callback | `SfxSynth` pre-rendered clips, fog profiles |
| DSAnimStudio | enter / active / exit event windows | editor, file format, any code | `AttackDef` + `AttackRunner` |
| Spider-Man zip | click to anchor, web that pulls in, push and lift, camera lag, timed release | physics joint, force jumps | `LankySwing` |

## Final architecture decisions

- **Swing:** `LankySwing`. An elastic web that shortens on attach, with push, lift, heading hold and automatic release. Anchors are scored by how close they are to a point ahead of and above the player.
- **Car:** Rigidbody box with four sprung wheel rays, separate forward and sideways grip, handbrake lowers side grip. The same component drives traffic.
- **Combat timeline:** `AttackDef` as above, shared by players, lankies and the boss.
- **NPCs:** state machine (Walk, Idle, Confused, Flee, Ragdoll) on sidewalk nodes, pooled.
- **Camera:** one service, six modes, one shared collision step, one shared trauma-based shake.
