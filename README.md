# MONK-SYNC: The Overgrown Sub-Level

A VR horror-platformer and extraction game for Meta Quest, built on **Gorilla Tag-style arm locomotion** (no joystick walking: you push off surfaces, climb, wall-run and leap with your hands). Single-player for now; the code is laid out so multiplayer can be added later (see [docs/PLAN.md](docs/PLAN.md)).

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

## The map: The Overgrown Sub-Level
Four zones stacked vertically and joined by shafts you climb (any surface can be grabbed):

1. **Canopy Sanctuary (safe social hub, top):** a sunlit hollowed-out redwood stump with catwalks. Stations: **Cosmetic Wardrobe**, a **Mirror**, the **Fur Colour terminal**, the **Daily Quest board**, the **Lobby Computer** (pick mode and zone, comfort settings), a **parkour warm-up course**, and the **drop-chute** to the base. Nothing can hurt you here.
2. **Abandoned Research Base (upper extraction zone):** a decaying brutalist concrete facility (rooms and corridors), flickering fluorescent lights, scaffolding and crates to climb, **glass windows you can smash through** (very loud), low **vent ducts** for tight escapes, a heavy **blast door and lift** back to the canopy, and the **Loot Recycler** beside it. A keycard hides in a far room; the **keycard hatch** in the vault room leads down.
3. **Flooded Abyss (hazard crossing):** a sunken hall of murky water. Cross on **metal platforms that tilt and sink two seconds after you touch them**. Fall in and an **aquatic predator** rapidly closes in on the splash.
4. **Deep Mines and Crystal Caverns (high risk):** pitch-black winding tunnels lit only by glowing crystals, **timber supports** to pinch-climb, **ropes** and **ziplines** (touch the handle). The best loot (gold bars, glowing relics, diamonds) is here, guarded by roaming monsters.

## The loop: Roam & Loot
Grab loot and keycards by touching them (it makes a little noise), carry it out, and touch the **Recycler** to turn it into coins and XP. Get caught and you lose what you carry and wake up in the hub. Coins buy cosmetics (hard hats, miner helmet with lamp, goggles, badges, walkie-talkie, wrist monitor, flashlight); levels unlock more. Daily quests give coins.

## The stalker and sound
A tall, emaciated, subterranean monster (about 5,500 triangles) patrols the corridors with heavy footsteps and guttural clicking, **investigates noises** and **chases what it sees**. It **hears your microphone**: if you talk or scream loudly it snaps its head toward you and sprints (faster than arm-walking), so wall-run, pinch-climb and juke corners to escape. Smashing glass, splashing into water and hard landings are loud too (`Noise.cs`).

## Modes (from the lobby computer)
- **Roam & Loot:** the extraction loop above.
- **Be the Monster:** you become the stalker (faster, **Lunge** on B, **Sonar Ping** on A with a 45 s cooldown that makes survivors glow through walls) and hunt survivors for 2 minutes. (Survivors are bots until multiplayer exists.)
- **Infection:** classic tag on the parkour map: Mutant Apes (glowing, slightly faster) hunt survivors and you; last 3 minutes.
Vote on a zone (Research Base or Deep Mines).

## Comfort and safety
Snap (30 or 45 degrees), smooth or no turning on the right thumbstick; a boundary warning when your real head nears the play-area edge; mic sensitivity; the flashlight toggles with A. Mute and report wristbands, voice chat and room codes are planned for the multiplayer phase (the lobby computer shows them as "online later").

## The ape
A legless, chunky ape built from low-poly shapes (about 3,000 triangles; budget 8,000): oversized muscular forearms, big flat palms with blunt fingers and a bright contact pad, huge eyes, a rounded snout, a rounded lower abdomen. The head and hands drive the torso's tilt and lean. Sockets on the head, face, chest and wrists hold cosmetics; the fur colour is a material slot.

Tests: Window > General > Test Runner > EditMode (locomotion history, grid layouts, model triangle budgets).
