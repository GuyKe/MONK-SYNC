# MONK-SYNC: The Overgrown Sub-Level (design and roadmap)

A multiplayer-ready VR horror-platformer and extraction game with Gorilla Tag-style physics locomotion. This is the revamp: everything from the earlier Backrooms prototypes was removed except the locomotion.

## Pillars
1. **Movement is the game.** Arms only. Climb, wall-run, pinch-climb, leap.
2. **Sound is danger.** The monster listens: voice, glass, splashes, landings.
3. **Risk and reward.** Deeper zones have better loot and worse monsters.
4. **A safe place to be social.** The canopy hub holds all the customisation.

## Tech
Unity 6, URP, OpenXR, Meta Quest 2/3 standalone. Physics at 90 Hz. Everything (geometry, textures, sounds, models) is generated procedurally, so the repo has no binary art.
Budgets: ape under 8,000 triangles, monster under 15,000 (tests enforce them), no realtime shadows, chunked zones with distance culling, a handful of realtime lights (flashlight, crystals).

## Code map (`Assets/_Monk/Scripts`)
| Folder | What |
|---|---|
| `Locomotion` | Arm locomotion, surface properties (Concrete, Metal, MetalGrate, SlipperySlime, Wood, Glass...), arm-span calibration. |
| `Core` | `Shapes` (low-poly meshes), `ShapeText` (geometry text), `Mats`, `Sfx` (synth audio), `Noise`, `MicMonitor`, `Profile`, hand interaction. |
| `Avatar` | `ApeModel`/`ApeAvatar`, `Cosmetics` and the loadout. |
| `Monster` | `MonsterModel`, `MonsterAI` (patrol waypoints, investigate, chase, vent claws), `NavGrid`, water predator, sinking platforms. |
| `World` | `GridMap` layouts, loot nodes and spawner, doors, glass, ziplines, stations, `RetroComputer` (MONK.MAC), vents, zone atmosphere, chunk culling. |
| `Game` | `GameManager` (zones, respawn, modes), survivor bots, "Be the Monster", comfort settings, wrist monitor. |
| `Editor` | `MapBuilder.*` (one file per zone), `ArtKit`, Quest build tools. |

## Milestones
| # | Milestone | Status |
|---|---|---|
| M1 | Arm locomotion | done |
| M2 | Ape avatar, cosmetics, wardrobe, mirror, fur colour | done |
| M3 | Five-zone facility, loot nodes, recycler, doors, glass, ziplines, sinking platforms, vents, MONK.MAC | done |
| M4 | Stalker AI with microphone hearing, water predator | done |
| M5 | Modes: Roam & Loot, Be the Monster, Infection (bots as stand-ins) | done (solo) |
| M6 | Quest playtest, performance tuning, comfort polish | next |
| M7 | Multiplayer: room codes and lobby, shared zone state, proximity voice, mute/report, real survivors for the monster mode, monster cam | later |

## Multiplayer later: where it plugs in
- `GameManager` owns zone, mode and respawn; make it server-authoritative.
- `SurvivorBot` stands in for a remote player; `PlayerMonster` is the controlled-monster ability set.
- `Noise.Emit` is the one place sounds enter the world: feed it remote players' voice levels too.
- `Profile` is local; move it behind a service for progression.
- `LobbyComputer` already shows the room-code and mute/report lines as "online later".

## Risks
1. Quest performance with big zones: chunk culling, merged meshes and no realtime shadows are in; profile early.
2. Monster nav on a flat grid only; vertical escape (scaffolds, ropes) is the player's advantage by design.
3. Microphone permission and latency on device.
4. The sonar's through-wall highlight uses a custom shader (`Shaders/SonarGhost.shader`); verify it on Quest.
