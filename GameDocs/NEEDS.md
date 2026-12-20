# NEEDS: what I need from you, and open decisions

Nothing here blocks development. Every item has a working placeholder or a default.
**Priority:** must = needed before you give the game as a gift. nice = improves it.
**Status:** needed / placeholder / final.

## The short version: please answer these first
1. The birthday person's name and your message (P1, P4).
2. Which computer and browser they will use, and the gift date (D5, D6).
3. Whether you are happy with the character names (G1).
4. An itch.io account (D1).

## 1. Art
Everything is built from primitives in code until replaced. Format for all models: FBX or GLB, Y up, 1 unit = 1 metre, pivot at the feet.

| ID | What | Specification | Placeholder now | Priority | Status | Source / licence |
|---|---|---|---|---|---|---|
| A1 | 4 playable characters | 1,000-2,000 tris, one 256 px texture, humanoid rig. Clips: idle, run, sprint, jump, fall, land, 3 attacks, hurt, victory | primitive bodies, code animation | nice | placeholder | ours |
| A2 | Lanky enemy | ~1,200 tris, 3.2 m tall. Idle, run, slap, throw, hurt, die. 4 colour variants | primitive body | nice | placeholder | ours |
| A3 | Factory stalker toy | ~2,000 tris, 3.4 m, long arms. Walk, chase, search, stunned, grab | primitive body | nice | placeholder | ours |
| A4 | Boss (fat green grump) | ~2,500 tris, 5 m. Must not look like the book or film character | primitive body | nice | placeholder | ours |
| A5 | Santa, 6 pedestrian variants | 1,000 tris each. Idle, walk, run, fall | primitive bodies, silly hats | nice | placeholder | ours |
| A6 | Building modules | < 300 tris each: wall, shopfront, corner, roof | coloured boxes | nice | placeholder | ours |
| A7 | Street props | < 150 tris each: lamp, bin, bench, hydrant, cart, sign | primitives | nice | placeholder | ours |
| A8 | Game logo | PNG, transparent, 1024 x 512 | text | nice | placeholder | ours |
| A9 | Page cover image | 630 x 500 PNG | none | nice | needed | |

## 2. Audio
| ID | What | Specification | Placeholder now | Priority | Status | Source / licence |
|---|---|---|---|---|---|---|
| S1 | Title and hub music | 60-120 s, seamless loop, OGG. Lofi / silly | none yet | nice | needed | |
| S2 | Level 1 music | 90 s loop, eurobeat, ~150 BPM | none yet | nice | needed | |
| S3 | Level 2 ambience | 120 s loop, low drone, no melody | none yet | nice | needed | |
| S4 | Level 3 music | 90 s loop, hyperpop | none yet | nice | needed | |
| S5 | Boss music | 120 s loop, heavy chiptune | none yet | nice | needed | |
| S6 | Finale music | 60 s, warm | none yet | nice | needed | |
| S7 | Sound effects | jump, land, punch, web, gun, car, smash, pickup, hurt, UI | to be synthesized in code | nice | needed | |
| S8 | Your recorded birthday message | WAV or MP3, under 30 s | none | nice | needed | yours |

## 3. Personalisation (`Assets/StreamingAssets/personal.json`)
| ID | Field | Specification | Placeholder now | Priority | Status |
|---|---|---|---|---|---|
| P1 | `birthdayPersonName` | first name | "Birthday Legend" | **must** | placeholder |
| P2 | `nickname` | used in NPC lines | "The Chosen One" | nice | placeholder |
| P3 | `age` | number, or 0 to hide | 0 | nice | placeholder |
| P4 | `message` | 1-4 sentences on the card | silly default | **must** | placeholder |
| P5 | `insideJokes` | 5-10 short lines, under 60 characters | 3 silly lines | nice | placeholder |
| P6 | `photoPaths` | 1-6 photos, JPG or PNG, up to 1024 px | none | nice | needed |
| P7 | `favoriteColors` | 1-3 hex colours | pink, cyan, gold | nice | placeholder |
| P8 | `closingLine` | last line, ideally with your name | "Happy birthday!" | **must** | placeholder |

> **Privacy:** photos and messages are packed inside the web build. Anyone who can open the page can extract them, so keep the page password-protected.

## 4. Gameplay and design decisions
| ID | Question | Default I am using | Status |
|---|---|---|---|
| G1 | Character names | Lanky Web-Slinger, Cyber Driver, Kung-Fu Cat, Baby Smash | waiting on you, not blocking |
| G2 | Boss name | "The Big Green Grump". The earlier template's "Grinch" label is being removed, as your spec requires | locked by spec |
| G3 | Character locked during a level | yes | locked by spec |
| G4 | Working title | "Santa Lost The Gifts" | waiting on you, not blocking |
| G5 | Ending | gifts delivered, card, credits | default |
| G6 | Is Level 2 OK for this person? | silly-scary, no gore, Brainrot events off | please confirm they like horror |

## 5. Accounts and deployment
| ID | What I need | Why | Priority | Status |
|---|---|---|---|---|
| D1 | An itch.io account, created by you | primary host | **must** | needed |
| D2 | An itch.io project: kind "HTML", visibility Restricted with a password | private gift page | **must** | needed |
| D3 | Permission to install `butler`, then you run `butler login` yourself | uploads | must | needed later |
| D4 | Confirm the backup host | fallback page | nice | needed |
| D5 | Their device and browser | default assumption: Windows laptop, Chrome | **must** | needed |
| D6 | The birthday date | decides how hard I cut scope | **must** | needed |

## 6. Licences and credits
| Asset | Source | Licence | Credit text |
|---|---|---|---|
| All current visuals | generated in code for this project | ours | none needed |
| Font (LegacyRuntime / Liberation Sans) | bundled with Unity | to verify before release | to add |
| Ideas studied | see `REFERENCE_ANALYSIS.md` | no code or assets reused | optional thanks |
