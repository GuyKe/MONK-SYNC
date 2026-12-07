# MONK-SYNC: The Overgrown Sub-Level

A VR horror-platformer and extraction game for Meta Quest, built on **Gorilla Tag-style arm locomotion** (no joystick walking: you push off surfaces, climb, wall-run and leap with your hands). Single-player for now; the code is laid out so multiplayer can be added later (see [docs/PLAN.md](docs/PLAN.md)).

## Current map: the Backrooms
`Monk > Build Backrooms` builds the current map (the baseplate with the crush door and monster models is stored: `Monk > Stored Maps > Build Baseplate`; the Overgrown Sub-Level is also stored, as before).

**The map (Monk > Build Forest and Cave)** is two imported models, with no main menu, no break room and no elevators. The game starts behind a **loading screen** (a black view with a 2D picture of the player model posing, `Resources/UI/loading_pose.png`, the word LOADING and a loading bar that fills over about 4.5 seconds while you are held still; `LoadingScreen.cs`), then you stand on the **top layer of the forest** (`Assets/_Monk/Art/Maps/Forest`: a grass pit ringed by a high grassy rim; the builder finds the highest flat grass by ray casts and starts you there). On that rim, 12 to 30 m from the start, is a rock **tunnel** (lit, marked THE CAVES): walk to the far end and you come out in the **cave** (`Assets/_Monk/Art/Maps/Cave`, dirt texture), after a short fade (`TunnelPortal.cs`). A slap pad on a pedestal where you arrive brings you back to the mouth of the tunnel. The map builder scales and places the cave itself (its file has no usable real-world scale: it is fitted to 100 m), finds a flat floor under its roof by ray casts to stand you on, sets that floor to y = 0 and hangs dim lanterns along it. If the cave or the forest look wrong in size or orientation, that fitting is the first thing to check. The break room (computer, equip screen, collectibles room), the Backrooms courtyard, the main menu and the ten picture maps are stored (Monk > Stored Maps > Build Backrooms builds them).

**The safe room** (zone Outpost: monsters can't hurt you here) is a stripped-down Maintenance Breakroom: carpet, wood-panel walls and flickering warm tungsten bulbs. It has only three things: the MONK.MAC computer, the equip station, and the way to the **Collectibles Room** (a carpeted, metal-walled room at the west end, reached through a short passage). Every map's breakroom is the same.

**The MONK.MAC computer** from the first map (power button, mouse, keyboard, settings, quests, MonkTok) now sits on a desk against the breakroom's east wall.

**Main menu.** The game starts in a smaller, darker dusk version of the courtyard (every window lit, blue haze) built far from the rest of the map. Slap PLAY on the pedestal and you are taken to the breakroom. Dying respawns you in the breakroom, not the menu.

**Maps menu and the ten maps.** The main menu has a MAPS pedestal next to PLAY. It takes you to a gallery where the ten reference pictures hang on the walls (`Assets/_Monk/Art/Maps`): slap SELECT under one to choose it (its frame lights up), PLAY to go to the breakroom, BACK for the menu. You can also change the map in the breakroom by slapping a different VHS tape (ten tapes, one per map; the TV shows a live security-camera feed of that map). The breakroom elevator takes you to the selected map; each map has its own elevator back. The maps, all in one scene far apart (`MapBuilder.Maps*.cs`): The Courtyard; Hotel Hall (endless red-carpet corridor); The Red House (path and white fences up a hill); Night Hill (road up a steep dark hill to a crest of houses); Picket Hills (rolling hills, picket fences, scattered houses); Stairwell (black and white switchback stairs, exit sign, window); Foggy City (endless fog-bound street of towers with traffic lights); Bluebell Corridor (endless corridor with a flower floor, window wall and a sea view); The Monolith (huge grass field, teal clouds, a black slab you can touch to go back); Tube World (a grass tube with houses all round the inside, endless). Endless maps loop: when you walk far enough you are quietly moved back by a whole number of repeat lengths (`World/EndlessWrap.cs`), so they never end. Everything is built from boxes and a few generated meshes, so they are stylised versions of the pictures, not exact copies. Maps have no monsters yet.

**Getting out is the elevator** in the east wall: slap GO inside, the doors close, it rumbles, and you arrive in the matching elevator on the courtyard's east wall. Slap GO there to come back.

**The courtyard** is the map from your two pictures: tall plaster walls with a grid of small square windows (some lit warm or blue), grass between diagonal paved paths with a medallion in the middle, a plain light-grey ceiling, pale cyan-grey fog, benches, planters and tall pillars. Stalkers are switched off for now (`SpawnStalkers` in `MapBuilder.Backrooms.cs`). Most windows are openings you can climb into.

**Physical UI in the safe room**
- *Lockers, mirror, fur terminal and wardrobe* on the south and east walls (Head, Face, Chest, Torso, Wrist, Tool, Fingers). This is the equip screen.

**Collectibles** (found, not bought): Wet Floor Cone Hat and Googly Eyes, 90s Brick Phone (Collectibles Room; rings or screeches dial-up when held to your ear), Tiny Cone Fingers (Collectibles Room), plus mystery cans (BEANS? and CLEAR LIQUID; slap them around) and a cardboard cut-out of the monster in a party hat that appears after you survive your first chase. Found cosmetics show "FIND IT" in the wardrobe until you pick them up.

**Look and sound.** Warm yellow-grey fog and ambience in the safe complex, pale cyan-grey fog in the courtyard, where the room tone cuts to silence. Plaster, paving, grass, carpet, wood, cardboard and metal use generated textures with normal and roughness maps (`ArtKit.Backrooms.cs`). A restrained post-processing volume (mild grading, subtle bloom, light vignette) is added through reflection so it never breaks a non-URP build. Light probes are placed; `Monk > Bake Lighting` marks the geometry static, generates lightmap UVs and starts a bake (untested here; the default is realtime lights).

### The crushing door
East of the monsters on the baseplate is a wall with a doorway whose two heavy leaves slam shut on a timer (open, then a flashing red lamp and alarm, then it slams, then it reopens). Stand fully in the gap as it closes and you are cut in half (blood spray, two furry body halves, blood pool, then you respawn). Put an arm in and it is crushed off at the point where the leaf bites: a hand in the gap loses the hand, a forearm loses the forearm, more loses the whole arm up to the shoulder, with more blood the more arm was in. What is left ends in a bleeding stump with a bone tip, and that arm is gone: it can't touch, push, grab or press anything until you respawn. Lose both arms and you bleed out. Blood keeps dripping from the stump and every drop that lands leaves a spot on the floor. Deaths now leave physics ragdolls (`World/Ragdoll.cs`): your whole body collapses where you died, you are cut in two halves (each with an arm) at the door, and a crushed-off arm tumbles away as a loose bloody limb. See `World/CrushDoor.cs`, `World/Gore.cs`, `ApeAvatar.LoseArm`.

### The ape (player model)
The player body is the imported "Eclipsed Terror Defender" gorilla model in `Assets/_Monk/Resources/PlayerModel/` (`ape.fbx`; `CREDITS.txt`). Its own textures weren't in the zip, so `fur.png` is a stand-in from the Gorilla Tag model pack: drop the real one over it. At run time `ApeSkin` scales the model so its arm matches your reach, turns it to face forward, puts its head on the headset and aims the shoulder, elbow and wrist bones at your controllers with two-bone IK. The head and neck triangles are split into a second renderer on the hidden layer, so your own camera doesn't draw them (the mirror and others do). The player is blue (the default fur) and has no face: the face patch is plain fur. The fur colour tints the texture, and the old procedural ape remains as a fallback if the model is missing. It also drives the mirror and the survivor bots. The jaw no longer flaps (no jaw bone), and the eye glare is gone (the eyes are painted on).

## Open the project
1. Unity Hub > Add project from disk > this folder. Use Unity 6 (6000.6.x); it generates `ProjectSettings` and `.meta` files. Commit the `.meta` files.
2. Project Settings > Graphics: a URP asset (Quest: Mobile URP). Player > Android: Vulkan, ARM64, IL2CPP. XR Plug-in Management > OpenXR (Oculus Touch Controller Profile). Physics > Fixed Timestep `0.01111`.
3. New empty scene, then menu **Monk > Build Overgrown Sub-Level**. It generates the whole game. Save the scene.

## Build to Quest
Needs Unity 6000.6.11f1 with Android Build Support. Close the editor first.
```
tools/quest.sh          # configure, generate the scene, build the APK, install + launch
tools/quest.sh build    # build only -> Builds/MonkSync.apk
```
The same steps are under **Monk > Quest** (`QuestBuild.cs`). The microphone permission is requested at start (the monsters listen to your voice).

## Locomotion (unchanged core)
`Assets/_Monk/Scripts/Locomotion`: hand-contact propulsion, surface friction/slip (`SurfaceProperties`), arm-span scaling (hold both grips with arms out for 1.5 s). Pushing a hand into geometry moves you the other way; real hand velocity becomes momentum on release. Walkable geometry uses box/sphere/capsule/convex colliders (merged mesh colliders are used for static level geometry and work for hand sweeps).
Added for the game: `ArmLocomotion.Launch()` (lunges, ziplines) and `Shift()` (moving the rig without dragging the hands).

## The map: five zones of a decayed 1980s brutalist containment facility
Concrete, overgrown roots and glowing moss, flickering industrial lights and abandoned labs, stacked vertically and joined by chokepoints, a one-way drop-slide, shafts you can climb, a lift and parkour shortcuts. All geometry is merged per chunk and culled by distance.

1. **Outpost Zero (safe lobby):** a reinforced bunker in a hollowed-out cliffside, warm sun through broken skylights and blast grates, roots and glowing moss creeping through the concrete. Stations: the **Lobby Terminal** (push-buttons for mode, zone, room privacy/code and start), the **Locker and Mirror Wall** (cosmetics, fur colour), the **Loot Recycler and cash-out chute** by the main entrance, the **MONK.MAC computer**, **warm-up parkour** (slanted pillars, parallel walls, a beam), benches, a bulletin board and banners. **Open the heavy blast door and walk straight down the long corridor into the atrium** (no drop). The door is the edge of safety: monsters cannot enter the lobby, and everything beyond the door is hunting ground.
2. **Central Atrium and Catwalk Hub:** a three-storey hall. Rusted catwalks with missing rails and leap-wide gaps, hanging cables, I-beams and narrow pillars for pinch-climbing and rebounds, roots and glowing moss as handholds, **breakable glass observation booths** (smashing glass is loud), buzzing flickering tubes, drifting dust and drips.
3. **Containment Labs and Ventilation Network:** tight corridors lined with shattered specimen tanks (with slippery slime), overturned desks and sparking server racks. **Glass-and-steel security rooms** hold mid-tier loot behind coloured **keycards** (yellow, then blue; each room holds the next card; the red card opens the bulkhead). The first card turns up in a random nearby office. Above the ceiling runs a **vent maze** reached through open **ceiling grates**: tall monsters can't fit, but can reach their claws up through a grate.
4. **Flooded Cooling Chamber (hazard):** a sunken reactor hall. Suspended walkways and floating cargo crates **tilt and sink 1.5 seconds after you touch them**; curved concrete **cooling walls (~75 degrees)** let you wall-run across the room; falling into the dark water **slows you, splashes loudly** and an underwater predator hunts splashes.
5. **Deep Excavation Shafts (high risk):** behind a heavy **bulkhead door** (red keycard). Rough rock tunnels with rotting timber and scaffolds, almost no light (crystals, your flashlight), **ropes and ziplines**, and the **vault** with the rarest loot (relics, diamond cores) and the most patrols.

**Surface physics tags** (`SurfaceKind`): Concrete, Metal, MetalGrate, SlipperySlime (the slide, slime puddles), Wood, Glass, Water. They set grip, and your hand slaps sound different on each (`HandSlapAudio`).
**Loot spawn nodes** (`LootNode`) are placed through zones 2 to 5; each run fills a random selection (`LootSpawner`). Patrol routes are **waypoints** per zone. **Diegetic signage** (sector numbers, painted arrows, glowing exit signs) replaces a HUD.
Lighting is emissive tubes plus a handful of real lights and no realtime shadows; baked lightmaps are not generated here (add them in the editor if wanted).

## MONK.MAC
A beige desktop computer on a desk with a stool, in Outpost Zero. Touch the **power button** and it boots to a **MONK.MAC** screen, then a neutral desktop. Slide the **mouse** (on its big mat) with a hand to move the pointer; tap the button on its back to click. The keyboard has real **ENTER** (opens what the pointer is on), **TAB** (steps the pointer through the icons and buttons) and **ESC** (back) keys, so you can drive it without the mouse. Icons: **Settings** (turning, play-area warning, mic sensitivity, volume), **Your Server** (room code, players, privacy: online later), **Quests**, **Modes**, **MonkTok**, **About**, **Shut Down**.

### MonkTok
A scrolling short-video app. The 11 clips in `Assets/_Monk/Videos` are bundled and play in the monitor (portrait, with sound from the computer). Scroll to the next clip with the **scroll wheel on the mouse** (touch it) or the on-screen **NEXT** and **PREV** buttons; **LIKE** hearts a clip; **AUTO** moves on by itself when a clip ends (otherwise it loops). Clips come in a random order, never repeating until all have played, then the cycle reshuffles and starts again (`ShuffleBag`, `MonkTokPlayer`). To add more clips, drop mp4 files into `Assets/_Monk/Videos` and rebuild.

## Text and signs are geometry
All text is a 5x7 dot-matrix font built from quads (`ShapeText`), so it is hidden by walls instead of showing through them. There is no boundary-warning overlay any more.

## The lobby, the balcony and the two side rooms
- **Exit balcony:** a golden-hour sunset over a wide meadow far below. Grass blades sway in a wind shader, pines rock, flags and wind chimes flutter, and leaves and snow drift by on the breeze.
- **Holiday lobby:** Christmas trees with presents, twinkling fairy lights (four colours, each flickering on its own), a crackling fireplace with stockings, snow falling through the skylights and piling into drifts, a snowman, wreaths, garlands, candy canes, icicles and paper snowflakes.
- **Map Room** (door on the north wall): a framed picture of every map (Outpost Zero, Central Atrium, Containment Labs, Cooling Chamber, Excavation Shafts) with a green PLAY pad under each that takes you there.
- **Monster Room** (second door): live, animated exhibits of the Stalker, the Deep Predator and the Infected. A NEXT MOVE pad steps each through its behaviours, and signs on the wall list its perks and weaknesses.
- Signs and wall items are now sunk into the wall faces so nothing floats off the wall.

## The loop: Roam & Loot
Grab loot and keycards by touching them (a little noise), carry them out and touch the **Recycler**. Get caught and you lose your loot and wake in the outpost. Coins buy cosmetics at the lockers; levels unlock more. Daily quests (on MONK.MAC) give coins.

## The stalker and sound
A tall, emaciated monster (~5,500 triangles) patrols the waypoints with heavy footsteps and guttural clicking, investigates noises and chases what it sees. It **hears your microphone**: loud talking makes it snap its head toward you and sprint (faster than arm-walking). Smashing glass, splashes, hard landings and hard slaps are noise events (`Noise.cs`).

## Modes
Roam & Loot, **Be the Monster** (lunge on B, sonar ping on A every 45 s) and **Infection** (tag). Vote on the Containment Labs or the Deep Shafts at the lobby terminal or on MONK.MAC. Survivors are bots until multiplayer exists.

## Comfort
Snap (30 or 45 degrees), smooth or no turning on the right thumbstick; a shape-based play-area warning; mic sensitivity; flashlight on A.

## More detail and atmosphere
Pipes, cable trays, stains, rusty streaks, hazard stripes, fuse boxes with status lights, caged lamps and extinguishers line the lab corridors and the mines; the atrium has a glowing generator core with spinning rings, a turning ventilation fan, big pipes, chains, steam leaks and warning beacons; the cooling chamber has valve wheels, depth markings, steam and spinning red beacons; the mines have mine carts on rails, hanging lanterns and bones; the lobby is lived in. Clutter (barrels, pallets, sandbags, crates) gives cover and things to climb.
- **Being hunted:** a heartbeat that speeds up as a chasing monster closes in, controller pulses on each beat, and a red vignette at the edges of your view (`ThreatFeedback`).
- **Ambient sound:** distant groans, clanks, thuds and far-off growls (`AmbientEvents`).
- **More cosmetics:** crown, party hat, headphones, shades, skull mask, gold medal, dog tags, glowstick. **Special fur:** Rainbow (cycles), Glow (pulses), Gold (metallic) and Shadow.

## The ape
A legless, chunky low-poly ape (about 3,000 triangles; budget 8,000): oversized muscular forearms, big flat palms with a bright contact pad, huge eyes, a rounded snout. Sockets on the head, face, chest and wrists hold cosmetics; fur colour is a material slot.

Tests: Window > General > Test Runner > EditMode (locomotion history, grid layouts, model budgets, shape text).
