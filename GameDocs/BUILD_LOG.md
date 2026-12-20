# BUILD LOG

## Current status
- **Phase:** 0, code written, gate **not passed**. Blocked on the Unity sign-in and licence.
- **Build sizes:** none yet. **FPS:** none yet.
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
