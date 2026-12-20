# CLAUDE_CODE_PROMPT.md — "Santa Lost The Gifts" (working title)

You are the lead developer on a small, finished, shippable game that is a **birthday gift** for one specific person. Build it end to end in this Unity project. Read this whole file before touching anything. Then follow "First actions" at the bottom.

The tone is chaotic and funny. The engineering must be disciplined. A tight, polished 60–90 minute game beats a sprawling broken one.

---

## 0. Mission in one paragraph

Santa has dropped his gifts all over a small town. The player (one of four playable characters) explores a small GTA-style open world, enters four distinct areas, recovers the gifts, and delivers them to **one person** (the birthday person, whose name comes from a config file). Single playthrough: **60–90 minutes**. Three difficulty settings: Easy, Medium, Hard. Retro-but-smooth look. Brainrot tone: no single coherent theme, on purpose. Deployed free, playable in a browser.

## 1. Working rules (follow all of these)

1. **Autonomy.** Work phase by phase (section 16). Do not wait for me between phases. Stop and ask me only for items I alone can provide (section 17, NEEDS.md) or for a decision that cannot be undone. Never block on missing art or audio: use a placeholder and log it.
2. **Placeholder first, swappable art.** The game must be fully playable with zero external art: primitives, vertex colors, procedural animation, synthesized audio. Every visual and audio asset is referenced through a prefab, ScriptableObject or addressable key so a real asset can replace it without code changes.
3. **Log everything.** Maintain the files in `GameDocs/` described in section 17. Update `BUILD_LOG.md` at the end of every phase and every meaningful work session. Update `NEEDS.md` the moment you discover a need.
4. **Verify, don't assume.** After each phase: compile clean, console has zero errors, run available tests, enter Play Mode and exercise the new feature, and capture a screenshot of the result. Record the evidence in the log. If you could not verify something, say so in the log.
5. **Git.** `git init` if needed, add a Unity `.gitignore`, make one local commit per phase with a clear message. Do not push anywhere and do not create remote repositories without asking me.
6. **Scope discipline.** This is a big scope for a small game. Keep a **cut list** in `BUILD_LOG.md`. If a phase runs long, cut from the bottom of the cut list, never from the core loop. Report every cut.
7. **Use the installed skills.** See section 13. Read the relevant skill before doing that kind of work. If a skill is missing, say so in the log and continue.
8. **IP and asset rules** in section 18 are binding.

## 2. Project facts (already true)

- Unity project folder: `C:\Users\versu\2212pls` (the folder you are in).
- Editor: **Unity 6000.7.0f1 (Unity 6.7 LTS)**, Universal Render Pipeline (URP 17.7), Input System package, `com.unity.pipeline` 0.5.0-exp.1, 3D. `SampleScene` exists with Main Camera, Directional Light, Global Volume.
- Missing and probably needed: AI Navigation, Cinemachine (optional), Test Framework. Add them with the package skill if you use them.
- Platform target: **WebGL (desktop browsers: Chrome, Edge, Firefox) + Windows standalone**. Not mobile. Keyboard + mouse and gamepad both supported.
- Step 0: check the CLI. Run `unity status` in the project folder. If the Unity CLI or pipeline is not usable, fall back to editing files on disk and tell me in the log what you could not automate. Keep the Editor ticking during headless work as the pipeline skill describes.

## 3. The game

### Lore
Santa's sleigh crashed. His gifts are scattered across four places in town. He can only deliver one gift now, to one person: the player's friend, the birthday person. The player recovers four gifts, one per area, and brings them to the birthday person's house for the finale. The final cutscene shows a personalised birthday card (section 11, Personalisation).

### Structure
- **Hub:** a small open-world town. Free roam, side activities, NPCs, traffic. Four **area gates** lead to the levels (a gate can be a doorway, manhole, billboard, whatever is funniest and fits the district).
- **Level 1 — Construction Site:** parkour traversal to the first gift.
- **Level 2 — Horror Maze:** Poppy-Playtime-style abandoned toy factory (Santa's old workshop). Stalker enemy, fuses, hiding.
- **Level 3 — Lanky Rush:** arena action. Kill enough "lankies" before the timer runs out or lose.
- **Level 4 — Boss:** a big fat green Grinch-style boss. Three phases.
- **Finale:** deliver gifts, birthday card, credits.
- Choose a character on the title screen. You can change character in the hub at a "costume booth". Characters are **locked during a level** (simplifies level layers). One playthrough with one character is 60–90 minutes. Other characters are replay variants.

### Characters (parody names, see section 18; placeholders until I rename)
| # | Character | Fantasy | Core kit |
|---|---|---|---|
| 1 | **Lanky Web-Slinger** | tall, thin, spider-ish | web swing, wall cling/climb, web zip to a point, web-yank/stun |
| 2 | **Cyber Driver** | cyberpunk, owns a car and a gun | summonable arcade car, hitscan gun with limited ammo and overheat, air dash |
| 3 | **Kung-Fu Cat** | cat in traditional Chinese attire | fastest runner, wall-run, wall-jump, dash, flying kick, karate combos, tiny hitbox |
| 4 | **Baby Smash** | baby with Hulk-style strength | very high charged jump, ground pound, close-range punches, smashes breakable walls, heavy and slow-turning |

Each character must feel different in the first 10 seconds of control. Tune that before building levels.

## 4. Tone: the Brainrot Bible

- **No single theme. That is the appeal.** Every district, level and music zone must deliberately clash with the others (examples to mix: eurobeat chase, lofi shop, horror drone, chiptune, hyperpop).
- Absurd props and signage everywhere. NPC one-liners come from a mix-and-match table (a subject, a verb and a ridiculous object) so lines rarely repeat.
- Build a `BrainrotDirector`: every 60–120 seconds (randomised), fire one harmless random event, such as a giant floating head crossing the sky, instant music genre swap, 1-second fake loading screen, radio static, or a screen wobble. Events never break gameplay, never fire during boss phases or horror tension peaks, and can be disabled in Settings.
- All memes, sounds and jokes are **original or CC0**. Do not use ripped meme audio or images (section 18).
- Cutscenes are short and skippable.

## 5. Look and feel: the Retro-Smooth Look Bible

"Retro but smooth" means PS2/PSP-era *content* with modern *motion and stability*.

- Low poly: characters 1,000–2,000 triangles, building modules under 300, props under 150.
- Textures 64–256 px, **point filtered**, flat or vertex colors, a limited palette per zone.
- URP with simple lighting, 2–3 shadow cascade steps or blob shadows. Colored distance fog as an art tool (the horror level leans on it hard). Light post: bloom, vignette, optional dither or scanline. All post effects are toggleable.
- Settings option **Retro Mode**: Off / Soft (render scale 0.75, point upscale) / Crunchy (render scale 0.5, point upscale).
- **Smooth** means: locked 60 fps target on a mid laptop in the browser, input smoothing, damped cameras, animation blending, no hitching.
- Procedural animation for placeholder characters (limb swing, squash and stretch, lean). It reads as charming at low poly.

## 6. The world: small city that still feels alive

Size target: roughly 500×500 m of playable space, 8–12 city blocks, a river or canal or highway as a border, one hill or tall landmark (visible from anywhere, helps navigation).

- **Districts** (each a clashing theme): residential, downtown towers, an industrial strip containing the construction site and the old workshop, a park or town square (Level 3 arena), a green lair on the edge (Level 4), and the birthday person's house.
- **Buildings are physical.** Every building has proper colliders. The player and the car **crash into them** (impact sound, camera shake, a stagger). Shopfronts, fences, signs, lamp posts, bins, carts and glass panels are **breakable props** (pre-made fracture or swap-to-debris, pooled). Do **not** attempt full building destruction.
- **Traversal affordances:** Lanky and Cat can climb marked wall surfaces and rooftops. Baby can smash marked walls and ground-pound switches. Cyber can use ramps and drive across the city.
- **NPCs:** 15–25 pedestrians maximum, pooled, simple behavior tree or FSM (wander on a sidewalk graph, react to the player, flee from crashes). Ten or so unique one-liners and a few interactable NPCs with a mini-gag each.
- **Traffic:** up to 8 AI cars on a simple road-node graph. Stop at obstacles, honk, get hit and spin. Cars use the same arcade driving model as the player's car, with simplified AI.
- **Side activities (small, each under 3 minutes):** collectible "brain tokens" that unlock cosmetics, a stunt jump, a delivery mini-race. Keep these cheap. They are the first thing cut if time runs short.
- **Streaming/culling:** the city is small enough for one scene with static batching, occlusion or distance culling and LODs. No additive scene streaming in the hub unless profiling demands it. Each level is its own scene.

### Camera modes (switchable at runtime, bound to one key plus a gamepad button)
1. Third-person orbit (default).
2. Close over-the-shoulder.
3. Far chase (GTA style).
4. First person.
5. Top-down angled (retro).
6. Fixed-angle cinematic (survival-horror style, used in parts of Level 2).

Each level declares its default camera and which modes are allowed (for example, the horror maze allows 1, 2, 4, 6; the boss arena disallows first person). Camera must never clip through walls: use collision-aware boom and a fade-or-push fallback. Support camera shake (trauma-based) and hit-stop through one shared service.

## 7. Shared technical architecture (decide once, reuse everywhere)

- **One `CharacterMotor`** (custom kinematic controller) with a state machine: Grounded, Airborne, WallClimb, WallRun, Swinging, Driving, Stunned, Dead. Characters differ by an **`AbilitySet` ScriptableObject** (speed, jump, gravity scale, ability list, hitbox size, health) and by ability components. Do not write four separate controllers.
- **Web swing** uses pendulum math with a rope-length constraint and gentle air control, not a Unity joint. Anchors come from raycasts to climbable or "swingable" surfaces plus authored anchor points in levels. Swing feel is the single hardest tuning problem in the game. Budget time for it.
- **Combat** is data-driven: attacks are ScriptableObjects with a **frame-event timeline** (windup, active hitbox frames, recovery, cancel window, camera shake, sound). This is the idea behind DS Anim Studio's TAE editor: timed events attached to animation frames. Use the same timeline for player attacks, lankies and the boss telegraphs.
- **Health/damage:** one `Health` component, one `DamageInfo` struct, one hurtbox/hitbox convention, one layer collision matrix (document it).
- **Enemy AI:** lankies use a small FSM with an **attack token system** (at most N lankies attack at once so fights stay readable). The horror stalker uses a behavior tree or utility AI: patrol, hear a noise, investigate, chase, lose track, search.
- **Vehicles:** one arcade car (Rigidbody, raycast-suspension or a simple custom wheel model, drift assist, speed-based steering). No realistic sim.
- **Data-driven everything:** characters, attacks, enemies, difficulty, level parameters and dialogue live in ScriptableObjects or JSON, never hard-coded constants scattered across scripts.
- **Services:** `GameState`, `SaveService`, `AudioService`, `CameraService`, `DifficultyService`, `BrainrotDirector`, `SceneFlow`. Keep singletons to this small set.
- **Input:** Input System package with action maps (Gameplay, Driving, UI), full gamepad support, and rebinding if time allows (cut-list candidate).
- **UI:** title screen, character select, pause, settings (volume buses, retro mode, camera shake, brainrot events on/off, difficulty), HUD (health, ability cooldowns, timer, objective), gift-collected stinger, finale card. One consistent retro UI kit.
- **Audio:** buses for Music, SFX, UI, Voice. Zone music crossfades. SFX are **synthesized in code** where possible (a retro SFX generator: blips, thuds, swooshes). This removes most audio dependencies, in the same spirit as the Silent Hill recomp project's soundtrack generated in code. Real tracks replace them later via NEEDS.md.
- **Debug menu (F1):** jump to any level, switch character, set difficulty, god mode, spawn lankies, skip cutscene, toggle brainrot events. Hidden behind a key combo in release builds. This is essential for playtesting and for me.

## 8. The four levels (per-character design)

General rules for all levels: one clear objective shown in the HUD, checkpoints, fair failure (respawn at the last checkpoint in under 3 seconds), a short intro line, a gift-collected stinger. Each level supports all four characters through **route layers** (separate parent objects toggled by the active character) on top of one shared level shell, so the art is built once and the gameplay varies.

### Level 1 — Construction Site (parkour)
Shell: cranes, girders, scaffolding, concrete pours, moving platforms, a half-built tower. The gift sits at the top of the tower crane. Fall = respawn at the last checkpoint. No combat.

| Character | Route layer |
|---|---|
| Lanky Web-Slinger | swing anchors on crane hooks and girders, wall-cling scaffolding, a zip-line gap |
| Cyber Driver | ramps, jumps and a car path up spiral ramps, shoot-to-open gates, air dash for the last gap |
| Kung-Fu Cat | wall-run panels, narrow beams, wall-jump shafts, a timed dash gauntlet |
| Baby Smash | huge charged jumps between tall blocks, breakable walls, ground-pound switches that raise platforms |

Target: 8–12 minutes on Medium. Hard adds moving hazards and fewer checkpoints.

### Level 2 — Horror Maze (Santa's abandoned toy factory)
Shell: a corridor-and-room maze of conveyor halls, toy rooms, vents and a flooded basement. Heavy fog, flickering lights, ambient drone. A **stalker** (a huge, silly-scary toy with long arms; keep it brainrot-creepy, not gory) patrols. Objective: find **3 fuses**, power the gift vault, grab the gift, escape. Hide spots (lockers, boxes). Hearing-based detection: running and gunfire are loud, walking and crouching are quiet. Failure = caught, respawn at the last checkpoint room, stalker resets. Fuse positions are chosen from a set of valid spots by seed (a different run each time, still fair).

| Character | Twist |
|---|---|
| Lanky Web-Slinger | ceiling crawl, web-pull levers from a distance, vents |
| Cyber Driver | flashlight and gun (loud, stuns the stalker briefly, limited ammo), no car |
| Kung-Fu Cat | fastest, fits in small vents, night-vision eyes, quiet landings |
| Baby Smash | cannot fit vents, smashes walls to make shortcuts (loud), survives 3 hits |

Target: 12–15 minutes. Build and test the stalker AI early, because it drives everything. Provide a "safe mode" setting that lengthens the stalker's search time on Easy.

### Level 3 — Lanky Rush (action in the town square)
Objective: defeat **N lankies** (tall, thin enemies) before the timer reaches zero, or lose. Each kill adds a few seconds, so skilled play snowballs. Enemy types: **Basic** (melee), **Runner** (fast, low HP), **Thrower** (ranged, keeps distance), **Tank** (late waves). Spawn in waves from the plaza edges. Attack-token system keeps fights readable. Combos and kills fill a **Brainrot meter**, which grants a short power-up. Failure screen offers an instant retry.

| Character | How it plays |
|---|---|
| Lanky Web-Slinger | swing-kicks, web-yank to pull enemies together, crowd control |
| Cyber Driver | gun plus roadkill with the car, ammo pickups in the arena |
| Kung-Fu Cat | combo strings and flying kicks, hit-and-run |
| Baby Smash | ground-pound area damage, grab and throw lankies, slow but sturdy |

Target: 6–10 minutes including retries.

### Level 4 — Boss: the Big Fat Green Grump (Grinch-style)
Arena: the green lair with props and cover. Three phases with clear telegraphs:
1. **Belly slam** shockwaves (dodge or jump), stolen-present throws. Vulnerable window after each slam.
2. Adds lankies as minions, a charge attack into walls that stuns him.
3. Rage mode: faster patterns, ground fire patches, a final vulnerable cutscene beat.

Damage windows are authored with the frame-event timeline (section 7). Normalise damage so every character takes roughly 3–5 minutes to win on Medium (set each character's boss DPS from data and test it). Health bar on screen, a checkpoint between phases, a final-hit slow-motion beat. Delivery finale follows.

## 9. Difficulty system (data driven, one `DifficultyProfile` ScriptableObject per setting)

Initial values. Tune in playtest and record final values in the log.

| Parameter | Easy | Medium | Hard |
|---|---|---|---|
| Player damage taken | 0.6× | 1× | 1.4× |
| Checkpoint density (L1) | high | normal | low |
| L1 moving hazards | none | few | many |
| Stalker speed / hearing (L2) | 0.8× / short | 1× / normal | 1.15× / long |
| Stalker search time (L2) | short | normal | long |
| Lankies to defeat (L3) | 15 | 25 | 35 |
| Time limit (L3) | 150 s | 150 s | 150 s |
| Seconds gained per kill (L3) | +3 | +2 | +1 |
| Lanky HP / aggression (L3) | 1× / low | 1× / normal | 1.5× / high |
| Boss HP (L4) | 0.7× | 1× | 1.4× |
| Boss telegraph time (L4) | long | normal | short |
| Auto-aim / assists | strong | light | none |

Difficulty can be changed from the pause menu between levels, never mid-fight.

## 10. Pacing budget (single character, first playthrough on Medium)

| Part | Minutes |
|---|---|
| Title, intro cutscene, hub tutorial | 5–8 |
| Hub roaming, side activities, getting to gates | 10–15 |
| Level 1 | 8–12 |
| Level 2 | 12–15 |
| Level 3 | 6–10 |
| Level 4 | 6–10 |
| Finale and credits | 3–5 |
| **Total** | **~60–90** |

If playtesting shows the total running over 90 minutes, shorten the hub and side activities first.

## 11. Personalisation (this is a gift, make it feel personal)

Create `Assets/StreamingAssets/personal.json` (or a ScriptableObject) with: `birthdayPersonName`, `nickname`, `age` (optional), `message`, `insideJokes[]`, `photoPaths[]`, `favoriteColors[]`, `closingLine`. The game reads this to:
- show the name on the title screen, on in-world billboards and in NPC lines,
- show photos on a billboard or a living-room wall in the finale house,
- display a personalised birthday card in the finale cutscene.

Ship with silly placeholder values and log each field I need to fill in `NEEDS.md`.

## 12. Reference material: study the logic, write your own

I gave you four repositories and one build, all well-tested public games or tools. **Study their code and logic in depth, then write your own Unity C# version.** Do not rebuild any of those games exactly, and do not paste their code. Most of it is C++ for other engines and would not drop into Unity or WebGL anyway. Clone each repo into `../_refs/<name>/` (outside the Unity project, never inside `Assets/`, and add `_refs/` to `.gitignore`), read the actual source and not only the README, and record your findings as pros and cons in `GameDocs/REFERENCE_ANALYSIS.md` (section 17). Do this in Phase 0.5 before building gameplay.

- **thunderclap** (`github.com/matthewfcarlson/thunderclap`): a decompilation of *The Incredible Hulk: Ultimate Destruction*. Its README describes layered engine structure (game / engine / platform) and missions driven by scripts calling a large set of engine bindings. Take this: **data-driven missions and a clean separation of game logic from platform code**. For the Baby Smash feel, think of the genre conventions of that game: huge jumps, momentum, ground pound, grabbing and throwing objects, smashing the environment. That feel comes from general knowledge, not from the repo.
- **gta-reversed** (`github.com/gta-reversed/gta-reversed`): a reimplementation of GTA San Andreas. Its README is thin, and it points to `docs/ReversedClasses.md` for class names. Read that file and look for the class families that map to systems we need: pedestrians, vehicles, camera, streaming, path nodes, wanted level. Take this: **a road/path node graph for traffic and pedestrians, cameras as a set of modes, arcade handling data per vehicle in a data file, pedestrians as tasks/behaviors**. The license is not stated on the README and the code derives from a commercial game: study the logic, write your own C#.
- **SilentHillOrphan-PSP-recomp** (`github.com/spaceylemur/SilentHillOrphan-PSP-recomp`): ports of old low-res Silent Hill games. Take this: **low-resolution constraints as an art direction (480×272), fixed-function-style fog and lighting for horror, audio generated in code**. Apply to Level 2 and to the Retro Mode setting.
- **DSAnimStudio** (`github.com/Meowmaritus/DSAnimStudio`, GPL-3.0): an editor for timed animation events in FromSoftware games. Take this: **frame-timed events on attack animations (invulnerability frames, parry or cancel windows, hit windows, camera shake, sound)** for the combat timeline in section 7. Do not use any extracted FromSoftware data. It is GPL-3.0: study how it models timed events, then write your own implementation. Do not paste its code.
- **`Spider-Man_-_Windows.zip`** (a fan-made Unity Spider-Man game by another developer; if the zip is in this folder or in my Downloads, you may inspect it, otherwise skip it): its readme lists: WASD move, jump, sprint, click a building to swing on a web (steer with WASD), and a destroy action. Its code shows separate web shoot, draw and release handlers, distinct audio states for web, climbing and running, and a camera with separate pivot, follow and look speeds. Take this: **click-to-anchor swing with steering, and a camera that lags behind a fast character**. You may decompile its `Assembly-CSharp.dll` (for example with `ilspycmd`) to study the swing, camera and web logic. Do not reuse its models, textures or audio, and write your own swing code.

## 13. Installed skills: use them

First read the `using-unity` skill index, then load the specific skills below when you do that kind of work. Names may appear with different prefixes (`unity:`, `gamedev:`, `disciplines:`, `workflows:`, `genres:`).

| Work | Skills |
|---|---|
| Overall plan, finish, polish | `craft-game-floors`, `game-loop` |
| Editor control, compile, tests, Play Mode, screenshots | `unity-cli`, `unity-pipeline` |
| Packages | `unity-package-management` |
| Scripts, data, input, physics, animation | `unity-csharp-scripting`, `unity-scriptableobjects`, `unity-input-system`, `unity-physics`, `unity-animation`, `physics-tuning` |
| Camera and feel | `camera-systems`, `game-feel` |
| Parkour and level layout | `platformer`, `level-design` |
| AI | `game-ai`, `ai-behavior-trees-utility-ai`, `unity-navmesh` |
| Combat and shooting | `fps-shooter` (for the gun), `game-feel` |
| Look, lighting, post | `game-visuals`, `urp-postprocessing`, `shader-programming` |
| Assets | `create-game-assets` |
| UI | `ui`, `ui-ugui` or `ui-uitk` (pick one UI framework and stay with it), `game-ui-ux` |
| Audio | `audio-design`, `optimize-audio` |
| Dialogue and NPC lines | `dialogue-systems` |
| Saves | `save-systems` |
| Docs | `game-docs` (keep `GameDocs/` honest) |
| WebGL size and speed | `optimize-web`, `unity-build-size`, `performance-optimization` |
| Build and ship | `unity-build-pipeline`, `itch-publish` |
| Browser playtest | `web-game-playtest` |

## 14. Performance and size budgets (WebGL is the constraint)

- 60 fps target in a desktop browser on an average laptop. Profile early, in a WebGL build, not just in the Editor.
- Visible triangles under ~150k. Draw calls under ~150 after batching. NPCs under 25 active. Cars under 8 active. Pool everything that spawns.
- Total WebGL build target: **under ~100 MB compressed** (lower is better). Textures small and compressed, audio compressed, no unused packages, managed code stripping on.
- Zero per-frame allocations in gameplay loops (WebGL garbage collection hitches are visible).
- **Build a WebGL player in phase 0** with a trivial scene and load it in a browser. Prove the pipeline before writing the game. Re-build at the end of every phase.
- Test the Windows standalone build too, as the offline fallback.

## 15. Deployment (must be free)

I do not yet know where this will be hosted. Plan for this, and ask me in `NEEDS.md` to confirm:

1. **Primary: itch.io HTML5, with the page set to restricted or password protected** (a private gift page). Use the `itch-publish` skill and `butler`. I will need to create the itch.io account and project. Log exactly what I must do.
2. **Backup: a static host** such as GitHub Pages or a similar free host. Free hosts often cannot set the compression headers Unity WebGL expects, so enable Unity's decompression fallback, and check any single-file size limit before choosing. Verify the host's current limits at the time, do not assume.
3. **Offline: a Windows standalone zip** I can put on Drive or a USB stick.

Also decide and log: what device and browser will the birthday person use? (Needs my answer. Default assumption: a Windows laptop with Chrome.) Include a gamepad prompt and a clear "use a desktop browser" message on the page.

## 16. Phases and gates

Each phase ends with: clean compile, zero console errors, a verified Play Mode check, a screenshot, a WebGL rebuild smoke test, a git commit, and a `BUILD_LOG.md` entry. Do not start the next phase until the gate passes or the failure is logged.

| Phase | Goal | Gate |
|---|---|---|
| 0 | Baseline: packages, folder structure, URP retro look, scenes, services skeleton, debug menu, **WebGL build runs in a browser**, docs folder | trivial WebGL build loads and a cube moves |
| 0.5 | Reference study: clone repos to `../_refs/`, read the real source, write `GameDocs/REFERENCE_ANALYSIS.md` | every reference has pros, cons and an adopt/adapt/reject decision |
| 1 | `CharacterMotor`, camera service with all 6 modes, one character (start with Kung-Fu Cat, simplest) in a greybox hub | movement feels good, camera never clips |
| 2 | The other three characters (swing, car and gun, charged jump and smash) | each feels distinct in 10 seconds |
| 3 | The hub city: blocks, colliders, breakable props, NPCs, traffic, landmark, gates | 60 fps in WebGL, crashes feel good |
| 4 | Level 1 shell plus four route layers | each character can finish it |
| 5 | Level 2 maze, stalker AI, fuses, hiding, fog | stalker is fair and scary; all four finish it |
| 6 | Level 3 arena, lankies, timer, waves, Brainrot meter | winnable and losable on all difficulties |
| 7 | Level 4 boss (3 phases) and the finale with the personalised card | boss beatable by all four in 3–5 min |
| 8 | Menus, settings, difficulty, saves, audio zones and synthesized SFX, juice, brainrot events, credits | full run start to finish without the debug menu |
| 9 | Optimise, full playtests on all difficulties, fix, final WebGL and Windows builds, deployment | definition of done (section 19) |

Cut list, in order (cut from the top first): rebinding, side activities, cosmetics, extra NPC gags, traffic AI polish, first-person camera in levels, top-down camera, extra enemy types, then per-character route variants in Level 2 (keep Level 1, 3 and 4 variants).

## 17. Required outputs: the `GameDocs/` folder

Create `GameDocs/` at the project root (next to `Assets/`, so Unity does not import it). It contains exactly three files. Keep all of them current.

### `GameDocs/BUILD_LOG.md` — what this prompt asked for and what was made
Newest entry on top. Each entry uses this template:

```
## [YYYY-MM-DD HH:MM] Phase N — <title>
**Prompt asked:** what this phase required, quoted or paraphrased from CLAUDE_CODE_PROMPT.md
**What was built:** concrete list (scripts, scenes, prefabs, systems), with file paths
**Deviations / decisions:** anything done differently from the prompt, and why
**Verification evidence:** compile status, console errors count, tests run, Play Mode checks, screenshot paths, WebGL build result and size
**Tuning values:** final numbers for anything tuned (swing, jump, difficulty, timers)
**Known issues / not verified:** honest list
**Cut list status:** what was cut or is at risk
**Next:** the next 3 actions
```
Keep an always-current header at the top with: current phase, build sizes, FPS measurements, and the cut list.

### `GameDocs/NEEDS.md` — things needed from me, and decisions
Organise as tables. Every row: **ID, what, specification, placeholder currently used, priority (must / nice), status (needed / placeholder / final), source and license**.

Sections:
1. **Art:** character models or sprites (4 playable, lankies, stalker, boss, Santa, NPC set), building and prop modules, textures, UI kit, logo, skybox. Give exact specs (format, triangle budget, texture size, pose or animation list).
2. **Audio:** music tracks per zone (title, hub, each level, boss, finale), SFX list, voice or gibberish lines. Give durations, loop requirements and mood. List the synthesized placeholders used.
3. **Personalisation:** every field of `personal.json`, photos (sizes, formats), inside jokes, the birthday message.
4. **Gameplay and design decisions:** each open question, your recommended default, and whether it is locked or waiting on me (character-lock-per-level, difficulty tuning results, story ending, names of the parody characters).
5. **Accounts and deployment:** itch.io account and project, butler login, hosting choice, target device and browser.
6. **Licenses and credits:** every third-party asset with license and attribution text, feeding the credits screen.

### `GameDocs/REFERENCE_ANALYSIS.md` — what we learned from the references
Written in Phase 0.5. Time-box it to one work session: search the source for the specific mechanisms below instead of reading everything. For each reference record:
- **Studied:** file paths and function or class names.
- **How it works:** plain language, short pseudo-code where it helps.
- **Pros:** what is worth borrowing.
- **Cons:** cost, fragility, mismatch with Unity C#, WebGL or our scope.
- **Decision:** adopt, adapt or reject, and the C# design we write instead.

Targets per reference:
- **gta-reversed:** pedestrian tasks and behaviors, vehicle handling data and physics, road/path node graph, camera modes, entity streaming, wanted-level logic, collision against buildings.
- **thunderclap:** recovered character movement (jumps, ground pound, grab and throw), destructible objects, mission scripting and its bindings, engine layering. If the repo holds no recovered source for these, say so and rely on its docs.
- **SilentHillOrphan-PSP-recomp:** the 3D renderer's fog and lighting, the low-res pipeline, the code-generated audio.
- **DSAnimStudio:** the TAE event data model, how events attach to frames, timeline editing. Output a proposed ScriptableObject event format for our combat.
- **Spider-Man zip:** the decompiled web shoot, draw and release logic, swing steering, climbing, camera follow.

End the file with a comparison table (reference, borrowed idea, rejected idea, resulting design) and the final architecture decisions for swing, car, combat timeline, NPC behavior and camera.

## 18. IP and asset rules (binding)

- **Parody names and original designs.** Do not use Marvel, Disney, Universal/Dr. Seuss or other trademarked names, logos or exact designs in the shipped game. Use the placeholder parody names in section 3. I may rename them. Keep the sound-alike jokes verbal and visual, not copied.
- **No ripped assets.** Never extract or reuse models, textures, animations, audio or code from the zip, from the games behind the four repos, or from any commercial game.
- **Allowed sources:** assets you generate in code, CC0 or clearly permissive libraries (for example Kenney, Quaternius, OpenGameArt CC0, Poly Pizza CC0, Mixamo animations if I download them), plus anything I provide. Record each one with its license in `NEEDS.md`.
- **Code from the references:** study it freely, then write your own C#. Do not paste GPL or unlicensed code, and do not reuse any asset or data extracted from those games.
- The deployed page stays **restricted / password-protected** (a private gift), unless I say otherwise.

## 19. Definition of done

- Title screen to credits is completable with each of the four characters, on all three difficulties, without the debug menu.
- Median first playthrough lands at 60–90 minutes on Medium.
- No console errors. No known soft-locks (add a soft-lock check for Level 1 and Level 2 routes).
- WebGL build runs at about 60 fps in desktop Chrome, loads in an acceptable time, stays within the size budget, and was actually opened in a browser and played through the first two levels automatically or by script.
- Windows standalone build runs.
- Settings and saves work and persist across reloads (browser storage).
- `GameDocs/BUILD_LOG.md` and `GameDocs/NEEDS.md` are current and honest, including everything that could not be verified.
- Deployed to the free host I confirm, with a one-paragraph "how to play and how to update" note in the log.

## 20. First actions (do these now, in order)

1. Read this file fully. Read the `using-unity` skill index.
2. Run `unity status` and confirm the Editor, CLI and pipeline work. Log the result.
3. Create `GameDocs/BUILD_LOG.md` and `GameDocs/NEEDS.md` from the templates above. Seed `NEEDS.md` with everything you already know is needed (personalisation fields, itch.io account, target device, parody character names, art and audio lists with specs).
4. Run the **reference study** (section 12) and write `GameDocs/REFERENCE_ANALYSIS.md`.
5. Do a **60-second sanity plan**: write a short phase-by-phase plan with risks (swing feel, WebGL size, stalker AI, four route layers) into the log.
6. Start Phase 0. Report when the WebGL "cube moves in a browser" gate passes, then continue autonomously through the phases.
