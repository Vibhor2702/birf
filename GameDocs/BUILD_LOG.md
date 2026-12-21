# BUILD LOG

## Current status
- **Phase:** 2 plus a feel pass on all movement (2026-12-21), tested; waiting for a person to judge the feel. Next: Phase 3, the hub city.
- **Build sizes:** WebGL release 9.3 MB (Brotli). **FPS:** Editor 60 (capped). Browser 217 average, slowest frame 12.6 ms (test yard, 1440x900, Intel UHD, window in front).
- **Repository:** https://github.com/Vibhor2702/birf (public; never commit real photos or the personal message)
- **Cut list (cut from the top):** rebinding, side activities, cosmetics, extra NPC gags, traffic AI polish, first-person camera in levels, top-down camera, extra enemy types, Level 2 route variants.
- **Cut so far:** nothing.

---

## Plan and risks (60-second sanity plan)

| Phase | Approach | Main risk | Plan for the risk |
|---|---|---|---|
| 0 | services, smoke scene, WebGL build | licence, WebGL build problems | prove the build before any gameplay |
| 1 | `CharacterMotor`, camera modes, Cat | camera clipping | one shared collision step for all modes |
| 2 | three more ability sets | **swing feel** (hardest tuning) | rope constraint, not a spring; swing test yard first |
| 3 | hub from a block generator | draw calls | shared materials, batching, 25 NPC / 8 car caps |
| 4 | Level 1, four route layers | **4x level work** | one shell; a reachability check per route |
| 5 | maze and stalker | **stalker fairness** | build the AI before the art; show its state in the debug menu |
| 6 | arena | readability | attack tokens |
| 7 | boss, finale card | balance across 4 kits | measure damage per second per character |
| 8 | menus, audio, events | scope | cut list above |
| 9 | optimise, playtest, ship | **WebGL size** | measure every phase, 100 MB budget |

**Already known limits.** My input tools could not hold the right mouse button last time, so the template's swing has never been tested. Swing and driving feel need your hands on them too.

---

## [2026-12-21] Feel pass: swing, car, movement and camera
**Asked:** "the swinging is very awkward, the car crashed into invisible walls, everything feels janky; use the references."

**What was wrong**
- Swing: a stiff fixed-length rope. No pull, no push, dead stop at the end of the rope, and you had to aim every web yourself.
- Car: its collision box rested on the ground, so 1 cm painted floor lines stopped it dead at 21 m/s. Those were the invisible walls.
- Characters: same acceleration at every speed, stiff limbs, a camera that ignored speed.

**What changed**
- `LankySwing` (new): the web yanks you in, pushes you along, holds your heading, bends with your steering, never scrapes the street and lets go near the top of the arc. It finds an anchor by itself. Hold the right mouse button to chain swings; Space leaps off. Walls are glanced along or run up.
- `Vehicle`: four-wheel spring suspension (body 0.63 m off the ground), tyre grip that turns a slide back into forward speed, body sway, wheels that steer, spin and hop.
- `CharacterMotor`: quick start that tapers to top speed, turns that bend the path, skids, air steering that keeps launch speed.
- Baby: sprint builds for 2.4 s into a charge that hits harder and ploughs through crates; footsteps shake the camera. Cat: leans off the wall in a wall-run, and no longer needs Shift held.
- `ProceduralRig`: eased poses, stride tied to distance, lean and landing squash. Camera trails, pulls back and banks with speed, and lines up behind a swing or the car when the mouse is idle.
- Menu "Santa Lost/Setup/Reset movement tuning to code defaults" rewrites the character and car assets (this discards hand edits).

**Verification evidence** (Editor Play Mode, scripted input)
- Swing chain, 100 m down the gantry lane holding one button: 4.6 s, average 22 m/s, never below 15.3, height 3.1 to 14.7 m. Steering 50 degrees in 0.7 s without losing speed. Swinging into the tower ends in a wall climb.
- Car: 117 m across every painted line with 0 jolts; 0-20 m/s in 1.0 s; drift slips 26 degrees and pulls straight again.
- Baby charge breaks a crate and keeps 13.6 of 15 m/s. Cat wall-run 16.5 m.
- All Phase 2 checks repeated and still pass. Camera: 0 clipping frames of 300 in 5 modes. Console: 0 errors.

- Browser: release build 9.4 MB, loads, switches character, no console errors. Movement and fps not measured in the browser this time.

**Not verified:** how it feels to a person; gamepad; first-person clipping.

---

## [2026-12-21] Phase 2: all four characters and the combat timeline
**Prompt asked:** the other three characters (swing, car and gun, charged jump and smash). Gate: each feels distinct in 10 seconds.

**What was built**
- Combat: `Health` + `DamageInfo` (teams, heavy hits, difficulty scaling, god mode), `AttackDef` + `AttackRunner` (timed windows: hitbox, lunge, invulnerable, cancel, shake, hit-stop, vulnerable), `AttackLibrary`, `Breakable`, `TrainingDummy`, pooled `Effects`, `PlayerCombat`.
- Data assets: 10 attacks in `Resources/Attacks`, car handling in `Resources/Cars`, characters in `Resources/Characters`.
- `LankyMoves` (rope swing, climb, zip, yank), `CyberMoves` (blaster with heat and ammo, aim, air dash, summon or jack a car), `BabyMoves` (charged jump, ground pound, sprint-smash), Cat combo and flying kick.
- `Vehicle`: one arcade car for the player and, later, traffic.
- Test yard: dummies, crates, heavy-only walls, swing gantries, a parked car, a ground-pound switch with a lift. Keys 1-4 switch character; the readout shows fps.

**Bugs found by testing and fixed**
- Charged jumps were cut to half height, because letting go of the button counted as a short hop.
- The ground pound made no shockwave and pressed no switches: the landing event never fired after a pound.
- The blaster cooled while firing, so it never overheated.
- The yank could pick a crate hidden behind the enemy. It now needs line of sight and prefers enemies.
- Switching character while driving would have left the controls in car mode.

**Verification evidence** (Editor Play Mode, scripted input; test scripts are local and not in the repository)
- Cat: 3 of 3 combo hits, flying kick 5.2 m and hits. Wall-jump shaft climbed in 10 jumps.
- Lanky: swing up to 36.6 m/s, 33 m covered; climb; zip 8.3 m up; yank hits 5 of 5 dummies.
- Cyber: 11 of 12 shots hit, overheats after 12 shots (1.48 s); air dash 4.8 m; car 27 m/s after 2 s, stays upright, clean exit.
- Baby: tap 1.2 m, full charge 21.7 m, pound from 20.6 m, breaks a heavy wall, raises the lift 6 m.
- Camera: 0 clipping frames out of 300 in each of 5 modes (first-person not tested).
- Console: 0 errors, 0 warnings. Screenshots: `Screenshots/p2_*.png`.
- Browser: all four characters load and switch. Measured over 6 s while a person was playing: 217 fps average, median frame 4.2 ms, 95% under 8.3 ms, slowest 12.6 ms.
- Browser-only bug fixed: code stripping removed `SphereCollider`; `Assets/_Game/link.xml` keeps the primitive colliders.
- The Claude app side panel blocks mouse capture, so camera look needs a normal browser such as Chrome.

**Tuning values:** walls-only damage threshold 20 and heavy; blaster 11 damage, 0.12 s interval, 0.085 heat per shot; car 32 m/s top speed, grip 8, handbrake grip 1.5.

**Known issues / not verified**
- Whether each character *feels* distinct and good needs a person to play them. Swing and driving matter most.
- Gamepad untested. First-person mode not covered by the clipping test.
- Lanky's swing can rise slightly above its anchor beam (22.4 m against a 20.5 m beam).
- Grab and throw for Baby Smash is not built. It is planned with the lankies (Phase 6).

**Cut list status:** nothing cut.

**Next**
1. Your verdict on how the four characters feel.
2. Phase 3: the hub city.

---

## [2026-12-21 03:30] Phase 1: motor, cameras, Kung-Fu Cat (tested in the Editor)
**Prompt asked:** one `CharacterMotor` with a state machine, a camera service with all 6 modes, the Kung-Fu Cat in a greybox. Gate: movement feels good, camera never clips.

**What was built / changed**
- `Santa Lost > Setup > Phase 1` creates `Resources/Characters/*.asset` (the 4 ability sets), the base materials and `Scenes/TestYard.unity` (now first in the build list).
- Motor fix: hitting a wall now removes the blocked speed. Before, the motor kept 13 m/s while standing against a block.
- Cat wall-run retuned: fixed lift 6 m/s and 0.18 gravity (0.22 and 3.5 only reached 0.9 m; carrying the jump speed reached 8 m and ran over the wall). Only one wall-run per airtime, renewed by landing or a wall-jump.
- `CameraService.SetAngles` for cutscenes and tests.

**Verification evidence** (Editor Play Mode; measured with frame-accurate input scripts in `AgentScripts/`, which are not shipped)
- Run 8.5 m/s, sprint 13.0 m/s, stop within 0.5 s, jump apex about 1.8 m at 0.3 s (designed 1.9 m / 0.33 s).
- Wall-run: arc to 3.0 m, about 14.5 m/s along the wall, ends cleanly.
- Wall-jump shaft (3 m wide, 16 m high): 13 alternating wall-jumps, about 1.1 m each, reached the top.
- Dash: 4.8 m on the ground, 4.7 m in the air, a single air dash per airtime.
- Camera: 0 clipping frames out of 300 per mode (Orbit, Shoulder, FarChase, TopDown, Fixed) while walking the 2.2 m tunnel and the pillar maze with a full camera turn. The closest approach was 0.41 m, and the body hides itself there. First-person was not part of this test.
- Console: 0 errors, 0 warnings from the game code. Screenshots: `Screenshots/p1_spawn.png`, `Screenshots/p1_cam_*.png`.
- Testing note: with the mouse captured, real mouse movement turns the camera mid-test. The test scripts free the cursor and set the camera heading first.

**Known issues / not verified**
- "Feels good" is a judgement only you can make by playing. These are measurements, not feel.
- Gamepad untested (no pad connected).
- Wall-run needs Shift held. Maybe it should trigger from speed alone; decide after you play.
- Karate combos and the flying kick wait for the combat timeline (Phase 2).

**Next**
1. Measure browser fps on the test yard build. Tried: it renders correctly, but the browser throttled the hidden window to about 1 fps, so no real number yet.
2. Phase 2: web swing, car + gun, charged jump + smash, and the combat timeline.

---

## [2026-12-21 02:40] Phase 0: gate passed, Phase 1 started
**Prompt asked:** a trivial WebGL build that loads in a browser and lets you move a cube.

**What was built**
- Phase 1 runtime code: `GameInput` (Gameplay / Driving / UI maps, keyboard + gamepad), `CharacterMotor` (Grounded, Airborne, WallClimb, WallRun, Swinging, Driving, Stunned, Dead), `AbilitySet` data, `PlayerAbility` base, `CameraService` (Orbit, Shoulder, FarChase, FirstPerson, TopDown, Fixed) with shared collision, shake and hit-stop, `CameraRules`, `CatMoves` (wall-run, wall-jump, dash), `ProceduralRig`, `CharacterBodies`, `PlayerRig`, `PlayerSpawner`.
- Editor: `TestYardBuilder` (ramps at 20/35/55 degrees, 3-9 m gaps, wall-run walls, a wall-jump shaft, a low tunnel, a pillar maze) and `Greybox` material assets.

**Deviations / decisions**
- Unity Pipeline package upgraded from 0.5.0-exp.1 to 1.2.0, because the installed CLI needs it.
- Types with statics are marked `[NoAutoStaticsCleanup]`. They reset themselves because the project skips the domain reload.
- Remote added at your request: `origin` = github.com/Vibhor2702/birf.

**Verification evidence**
- Unity licence: Unity Personal, activated through the CLI after signing in to the Hub account.
- Editor: Phase 0 setup ran, 0 console errors. In Play Mode, simulated D and W keys moved the cube to x 7.4, z 4.3 at 60 fps; JSON loaded; Retro Soft on. Screenshots: `Screenshots/p0_editor_before.png`, `Screenshots/p0_editor_after.png`.
- WebGL release build: succeeded, 9.8 MB, then 9.2 MB after the rebuild.
- Browser (the app's built-in Chromium, Intel UHD GPU): the scene renders, Retro Mode created its texture once, and key presses moved the cube (x 0.0 to 0.1). The first build showed only the sky at 2 fps; the rebuild with the diagnostic counter renders correctly. The cause of the first failure is **not confirmed**: it may have been the hidden, throttled tab.
- Phase 1: compiles in the Editor and with the offline compiler, 0 errors. Not played.

**Known issues / not verified**
- Browser fps not measured with the tab in front.
- The first browser run's blank scene is unexplained.
- About 90 static-field warnings remain in the old template in `Assets/_SantaChaos`. They go away when it is deleted after porting.

**Next**
1. Run the Phase 1 setup and play the test yard with the Cat; tune movement and check the camera in the tunnel and the pillars.
2. Measure browser fps with the game tab in front.
3. Phase 2: the other three characters.

---

## [2026-12-20 23:20] Phase 0: Baseline (in progress)
**Prompt asked:** packages, folder structure, URP retro look, scenes, services skeleton, debug menu, a WebGL build that runs in a browser, docs folder.

**What was built**
- Git repository with a Unity `.gitignore` and a baseline commit of the old template.
- `Assets/_Game/Runtime`: `App`, `GameState`, `SaveService`, `DifficultyProfile`, `DifficultyService`, `SceneFlow`, `PersonalService`, `SfxSynth`, `AudioService`, `RetroScreen`, `DebugMenu`, `SmokeCube`.
- `Assets/_Game/Editor/BuildTools.cs`: creates the smoke scene, difficulty assets and player settings; builds WebGL and Windows.
- `Assets/StreamingAssets/personal.json` with placeholder values.
- `Tools/serve.ps1`: serves a WebGL build on this PC for testing.

**Deviations / decisions**
- New code lives in `Assets/_Game`. The template in `Assets/_SantaChaos` stays until its useful parts are ported, then it is deleted. It now only starts in its own `Main` scene.
- The template used Grinch naming. The spec forbids that, so the new boss is "The Big Green Grump".
- Retro Mode renders to a smaller texture, because URP 17.7 marks the public upscaling-filter property obsolete.
- Sound effects are rendered once at load. Unity does not support live audio callbacks in WebGL.
- The project enters Play Mode without a domain reload, so every static in the new code resets itself.
- `CameraService` and `BrainrotDirector` are not written yet. They come in Phase 1 and Phase 8.
- Commits use a local placeholder identity (`versu@localhost`), so no email address ends up in the history.

**Verification evidence**
- Compiled outside the Editor with Unity's bundled compiler against this project's references: runtime and editor assemblies, 0 errors, 0 warnings.
- `personal.json` parses. `serve.ps1` returns a page, and 404 for a missing file.
- Not run in the Editor. No Play Mode check, no screenshot, no WebGL build.

**Tools**
- Unity CLI 1.4.0 and Git 2.56.1 installed with your approval. The CLI's optional step that adds Unity skills to every AI tool was turned off.
- `unity status`: no Editor connected. The Editor starts and immediately shuts down because no licence is active.
- `butler` is not installed. It is needed only for the itch.io upload.

**Tuning values:** difficulty numbers from spec section 9. These had no number in the spec, so they are my starting guesses: checkpoint density 1 / 0.75 / 0.5, hazards 0 / 0.4 / 1, stalker hearing 0.7 / 1 / 1.4, stalker search 6 / 10 / 16 s, attack tokens 1 / 2 / 4, telegraph 1.35 / 1 / 0.75, aim assist 0.8 / 0.4 / 0.
The spec also asks for a "safe mode" that *lengthens* the stalker's search time on Easy, while its difficulty table says Easy is *short*. I followed the table, since a shorter search is the easier one.

**Known issues / not verified**
- Everything above that needs the Editor or a browser.
- The last template fixes (maze lighting, arena ramp-up, Lanky colours) were interrupted and never re-tested.

**Cut list status:** nothing cut.

**Next**
1. Finish the Unity sign-in and activate the licence.
2. Run Santa Lost > Setup > Phase 0, check Play Mode, and build WebGL.
3. Load the build in a browser and move the cube (the gate). Then Phase 1.
