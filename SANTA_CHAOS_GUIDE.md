# SANTA CHAOS: Template Guide

A browser-deployable, retro, GTA-style 3rd-person brainrot game.
**Lore:** Santa lost all the gifts across town, and he needs them for one very special person. You pick one of 4 characters, find the 4 gifts across 4 levels, and bring them back to Santa.

Everything is built **from code at runtime** out of Unity primitives. There are no prefabs, no imported art and no hand-made scenes yet. Each piece lives in its own script so you can swap, remove or extend it without touching the rest.

---

## 1. How to run it

1. Open the project in Unity **6000.7.0f1**. It is already URP with the Input System.
2. Press **Play** in *any* scene, even `SampleScene`. `GameBootstrap` builds the whole game automatically.
3. (Once, before you build) open the **Santa Chaos** menu and run **Setup Project (materials + Main scene)**. It:
   - creates `Assets/_SantaChaos/Resources/SantaChaos_*.mat`, which keeps the URP shaders and the glow variant inside WebGL builds,
   - creates `Assets/_SantaChaos/Scenes/Main.unity` and puts it first in Build Settings.
4. For the browser build: **Santa Chaos > Switch Build Target to Web**, then File > Build Profiles > Build. You need the *Web Build Support* module from Unity Hub.

**Dev cheats (Editor and dev builds):** `F1` to `F4` jump straight into Level 1 to 4.

---

## 2. Game flow

```
Character Select ──► CITY (hub) ──E at portal──► LEVEL n ──gift──► back to CITY
                         ▲                          │ fail / die ─► level restarts
                         └──────────────────────────┘
All 4 gifts ──► talk to Santa in the plaza (E) ──► VICTORY
```
- Portals unlock in order: Level 2 needs gift #1, and so on. Finished levels can be replayed.
- Each portal shines a coloured **sky beam** so you can find it from anywhere in the city.
- Levels are built as a separate GameObject while the city is hidden. There is no scene loading, which keeps WebGL simple and fast.

---

## 3. Folder map: what each file is

All game code is in `Assets/_SantaChaos/`. Namespace: `SantaChaos`.

### Core/ (the backbone)
| File | What it does |
|---|---|
| `GameBootstrap.cs` | Auto-creates the GameManager when you press Play. Also defines `Layers` (player = "Ignore Raycast" layer) and the `DisableSantaChaosBootstrap` opt-out marker. |
| `GameManager.cs` | **The brain.** Game state, gifts collected, entering, completing and failing levels, death and respawn, pause, victory, restart. `LevelNames[]` lives here. |
| `GameInput.cs` | **Every key binding in one place** (keyboard, mouse and gamepad). Change controls here. |
| `CharacterDefinition.cs` | The 4 characters' **stats** (speed, jump, gravity, HP, size) plus menu name and blurb. `CharacterRoster.All`. |
| `Palette.cs` | Shared flat-colour materials (lit, glowing, unlit), cached so batching works. The brainrot colour lists are here. |
| `Prim.cs` | Helpers to spawn cubes, spheres, cylinders and cones. Used to "model" everything. |
| `RetroLook.cs` | The **chunky-pixel look** (renders at 360p, point-filtered) and the per-area **atmosphere presets** (sky, fog, ambient, sun). |

### Player/ (shared by all 4 characters)
| File | What it does |
|---|---|
| `PlayerController.cs` | Walking, sprinting, jumping, gravity, air momentum, riding moving platforms, pushing and smashing props, kill-plane respawn. Abilities can take over movement with `ExternalControl`. |
| `ThirdPersonCamera.cs` | GTA-style over-the-shoulder orbit cam with wall collision, aim zoom, vehicle cam, screen shake and a speed FOV kick. Click to capture the mouse. |
| `CharacterAbility.cs` | **Base class** for each character's unique kit. Hooks: `HandleInput`, `PhysicsStep`, `AfterMove`, `OnAreaChanged`. |
| `ProceduralAnimator.cs` | Code animation for primitive bodies: limb swing, bob, punches, spins. Swap it for an Animator when you have real models. |

### Characters/ (one ability script each, plus the factory)
| File | Character | Kit |
|---|---|---|
| `CharacterFactory.cs` | all | Builds the player object and its primitive "model" (`BuildSpider/Cyber/Cat/Hulk`). Replace a Build method to use a real model. |
| `LankySpiderAbility.cs` | **Lanky Spider-Guy** | Hold RMB: web-swing (pendulum physics); Space reels in. Walk into a wall to climb it; Space leaps off. LMB: web punch. Q: web-zip. |
| `CyberRunnerAbility.cs` | **Cyber Runner** | LMB: blaster (hitscan). RMB: aim. Q: dash. **F: summon your car, jack any car nearby, or get out.** |
| `KungFuCatAbility.cs` | **Kung Fu Mao** | Fastest. Double jump. LMB: 3-hit karate combo. RMB: flying kick. Q: ZOOMIES (super speed, smashes props). |
| `BabyHulkAbility.cs` | **Baby Smash** | Hold Space to charge a SUPER JUMP (up to about 24m); a high landing makes a shockwave. LMB: SMASH punch. RMB: thunder clap. Q: tantrum spin. Sprinting into props wrecks them. |

### World/ (the GTA-style city)
| File | What it does |
|---|---|
| `CityBuilder.cs` | Builds the 5x5-block city: roads, ramps, buildings (solid and climbable, with glowing windows and rooftop junk), brainrot shop signs ("SKIBIDI MART", "OHIO DMV"…), parks, the Santa plaza with a giant tree, 4 themed portal districts, street props, NPCs, traffic and snow. The `SignTexts` list and the prop functions are easy to edit. |
| `VehicleController.cs` | Arcade car physics, used by both player and traffic. Ramming damages enemies and NPCs and smashes props. Flips itself back upright. |
| `TrafficDriver.cs` | Traffic AI: drives a loop of waypoints and brakes for obstacles. |
| `Destructible.cs` | Props stay still until hit hard, then fly with physics and despawn later. Covers lamp posts, hydrants, glass storefronts, crates… |
| `NPCWalker.cs` | Pedestrians: wander, panic when hurt, ragdoll-flop, get back up, shout brainrot barks. |
| `HumanoidBuilder.cs` | Primitive humanoid bodies for NPCs, enemies and Santa, plus the **silly hat collection** (cone, toilet, crown, sombrero, propeller, fish). Also `Spinner` and `Billboard`. |
| `Platforms.cs` | `MovingPlatform`, `CollapsingPlatform`, `LaunchPad` (jump and speed pads). |
| `LevelPortal.cs` | Portal plus sky beam plus "[E] Enter" prompt. Handles locked and finished states. |
| `SantaNPC.cs` | Santa in the plaza. Collected gifts stack up next to him. Give him all 4 to win. |

### Combat/
| File | What it does |
|---|---|
| `Health.cs` | HP for anything (player, enemies, NPCs, boss, targets), with teams, i-frames, a damage flash and events. |
| `Combat.cs` | Shared `AreaHit` (melee and explosions), `Shoot` (hitscan) and `HitPlayer` so every attack behaves the same way. |
| `FX.cs` | Cheap primitive effects: pops, rings, tracers. |
| `Hazards.cs` | `Projectile` (lobbed coal and present bombs) and `ShockwaveRing` (jump over it!). |

### Levels/
| File | What it does |
|---|---|
| `LevelBase.cs` | Base for levels: spawn, checkpoints, kill plane, time limit, Complete and Fail, atmosphere. Also `CheckpointZone` and **`LevelFactory`** (maps level number to script). |
| `GiftPickup.cs` | The gift at the end of each level. Touch it to complete the level. |
| `Pickup.cs` | Generic collectible (batteries) and `HealthPack` (candy cane heal). |
| `Level1_ConstructionParkour.cs` | **Level 1: a different course per character** (see below). Also `ShootTarget` and `RotateTo`. |
| `Level2_HorrorMaze.cs` | **Level 2: dark procedural toy-factory maze** with a flashlight and 3 batteries. Also contains the **`MazeStalker`** monster ("Grinny Longarms"). |
| `Level3_LankyArena.cs` | **Level 3: timed wave fight** against Lankies, tuned per character. |
| `EnemyLanky.cs` | The Lanky enemy: tall, grey, red eyes, long arms; chases and slaps. Physics-based, so cars and punches send them flying. |
| `Level4_GrinchBoss.cs` | **Level 4: the snowy mountain-top boss arena.** |
| `GrinchBoss.cs` | The 3-phase Grinch boss AI. |

### UI/
| File | What it does |
|---|---|
| `HUD.cs` | Character select, HUD (HP, ability meter, gifts, objective, timer, boss bar, crosshair, prompts, toasts, controls), pause menu, victory screen. |
| `UIFactory.cs` | Builds uGUI from code, plus `WorldLabel` (floating 3D text). |

### Editor/
| File | What it does |
|---|---|
| `SantaChaosSetup.cs` | The **Santa Chaos** menu: project setup, switch to Web, open the Main scene. |

---

## 4. The 4 levels

| # | Level | Goal | How it changes per character |
|---|---|---|---|
| 1 | **Construction Site** (parkour) | Reach gift #1 | **Spider:** swing between crane beams over a pit, then climb a tower. **Cyber:** car-jump ramps over gaps and shoot targets to drop drawbridges. **Cat:** long speed run over narrow beams with double-jump gaps, moving and collapsing planks, and speed pads. **Hulk:** vertical climb on huge ledges with super jumps, smashing crate barricades. |
| 2 | **Toy Factory Maze** (horror) | Find 3 batteries to power the exit, then get gift #2 | New maze every run. There's a ceiling, so no cheesing. The stalker is faster than your walk and slower than your sprint (scaled per character). Hitting it stuns it but can't kill it. Getting caught costs 1/3 HP and sends you back to your last battery. Cyber gets the brighter torch. |
| 3 | **Lanky Arena** (action) | Defeat N Lankies before the timer runs out | Tuning table in the script: Cyber faces 30 (car allowed), Hulk faces 22 tankier ones, and so on. Candy canes spawn to heal. |
| 4 | **Grinch's Lair** (boss) | Defeat the Grinch, then grab gift #4 | Boss HP scales per character. **Phase 1:** coal lobs, walk and swipe. **Phase 2:** adds a charge (he gets dizzy after, giving you free hits) and a jump-slam shockwave (jump over it). **Phase 3:** faster, present-bomb volleys, summons Lankies. |

**Playtime target is about 1.5 hours:** roughly 10–15 min in the city, L1 10–20, L2 10–20, L3 5–15, L4 10–15. Tune the time limits, HP and counts in each level script.

---

## 5. Common changes: where to go

| I want to… | Edit |
|---|---|
| Change controls | `GameInput.cs` |
| Make a character faster or jumpier, or give it more HP | `CharacterDefinition.cs` → `CharacterRoster.All` |
| Change a character's moves | its `*Ability.cs` (each public field is a tuning knob) |
| Change how a character looks | `CharacterFactory.cs` → `Build<Name>` |
| **Add a 5th character** | add an enum value plus a roster entry (`CharacterDefinition.cs`), write a `CharacterAbility` subclass, add a case in `CharacterFactory.Spawn`. The select screen updates itself. |
| **Remove a character** | delete its roster entry (and enum value, plus its cases in the level `switch`es) |
| **Add or swap a level** | subclass `LevelBase`, register it in `LevelFactory`, add a name in `GameManager.LevelNames`, add a portal in `CityBuilder.BuildPortalDistrict` |
| City size, NPC count, traffic | `CityBuilder` fields (`Blocks`, `NpcCount`, `TrafficCount`) |
| Shop sign jokes | `CityBuilder.SignTexts` |
| NPC hats and barks | `HumanoidBuilder.AddHat`, `NPCWalker.Barks` |
| Boss attacks, HP, taunts | `GrinchBoss.cs`, `Level4_GrinchBoss.BossHpFor` |
| Pixel size and retro look | `RetroLook.TargetHeight` (360 = chunky, 720 = cleaner, or `Enabled = false`) |
| Sky, fog and lighting per area | each level's `ApplyAtmosphere()`; city in `RetroLook.CityAtmosphere()` |
| Colours | `Palette.cs` |

---

## 6. Status: what is not done yet

- **Not play-tested yet.** All scripts compile cleanly (0 errors, 0 warnings) against this project's Unity 6.7 references, but no one has run them in Play Mode. Expect some tuning: jump distances, swing feel, boss timings.
- **No audio.** Music, SFX and NPC voice lines are the obvious next system (add an `AudioManager`).
- **Primitive art only.** Each visual is isolated in a `Build*` method or a builder, so real models drop in later.
- **No save system.** Progress resets on reload; with about 1.5h of play, a small PlayerPrefs save of `GameManager.Gifts` would help.
- **No main menu, settings or mouse-sensitivity slider** (sensitivity is `GameInput.MouseSensitivity`).
- **Publishing note:** "Spider", "Hulk" and "Grinch" style characters are parodies of trademarked characters. The code uses parody names (Lanky Spider-Guy, Baby Smash) except the Grinch. Rename before any public or commercial release.
