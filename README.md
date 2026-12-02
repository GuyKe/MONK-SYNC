# MONK-SYNC

Unity VR game: arm-locomotion movement in a procedural Backrooms. See [docs/PLAN.md](docs/PLAN.md).

## Open the project
1. Unity Hub > Add project from disk > this folder. Use Unity 6 (6000.0.x); it will generate `ProjectSettings` and `.meta` files. Commit the `.meta` files.
2. Project Settings > Graphics: use a URP asset (Quest: Mobile URP). Player > Android: Vulkan, ARM64, IL2CPP.
3. XR Plug-in Management > OpenXR (enable Oculus Touch Controller Profile; Meta Quest feature group on Android).
4. Physics > Fixed Timestep: `0.01111` (90 Hz).

## Build to Quest
Needs Unity 6000.6.11f1 with Android Build Support (SDK/NDK, OpenJDK). Close the Unity editor first.

```
tools/quest.sh                                   # configure, generate scene, build APK, install + launch
tools/quest.sh build                             # build only -> Builds/MonkSync.apk (log: Builds/build.log)
ANDROID_SERIAL=<headset-ip>:5555 tools/quest.sh install   # install the last build over Wi-Fi
```

The same steps are in the editor under **Monk > Quest** (`QuestBuild.cs`). Wireless adb: plug in once, `adb tcpip 5555`, then `adb connect <headset-ip>:5555` (resets when the headset reboots).

## M1: locomotion gym
1. New empty scene, then menu **Monk > Build M1 Locomotion Gym**. It creates the whitebox gym, the rig (`ArmLocomotion`), and `Assets/_Monk/LocomotionProfile.asset`.
2. Press Play with a headset (Link / Air Link) or build to Quest.
3. Tune values in the `LocomotionProfile` asset. Select `PlayerRig` to see gizmos: cyan = body, green = stuck hand, magenta = velocity.

Walkable geometry must use box/sphere/capsule/convex colliders (body penetration resolve needs them).

Tests: Window > General > Test Runner > EditMode.

## Locomotion rules
- **Hand-contact propulsion:** pushing a hand into geometry moves the body the opposite way; real hand velocity becomes momentum when the last hand lets go.
- **No legs / no stick walking:** there is no thumbstick locomotion. The avatar is a torso and arms (`UpperBodyAvatar`).
- **Surface slip:** `SurfaceProperties.slipPercentage` (0 = rough bark, full traction; 1 = ice, hands slide). Presets: Rough, Normal, Smooth, Slick, Ice. The gym's north wall has one strip per preset.
- **Arm-span scaling:** hold both grips with arms stretched out for 1.5 s (`ArmSpanCalibrator`). Hand reach scales by `referenceArmSpan / measuredSpan`, saved in PlayerPrefs.

## The liminal suburb

Menu **Monk > Build Liminal Suburb** (empty scene, URP assigned) generates all three levels (Level 0, the village and Level 37), the player rig and all systems. Save the scene afterwards. **Monk > Build Liminal Suburb (new random layout)** builds a different village (new seed).

The look is a pastel, empty, uncanny suburb: rolling bright-green hills under a pale blue sky, dirt paths winding up the hills to white water towers, cream two-storey clapboard houses with brown gabled roofs, white four-pane windows and a tan side wing, white picket fences. Nobody is home.

### The world
- **Terrain:** 600 m of rolling hills (procedural mesh chunks with mesh colliders), ringed by steep hills so there is no way out. House and tower pads are levelled; everything comes from a seed (`SuburbLayout.cs`, with tests).
- **Houses (40):** each has a front door that is always open, a ground floor with a living room, a bed and a kitchen wing, a staircase, and an upper floor with two more beds. Windows are real openings with glass.
- **Food and water in every house:** a fridge and tap that never run out, plus apples, bread, tinned food, water bottles and a jug that vanish for a while when used and then come back. Slap them to eat or drink.
- **Beds:** slap a bed to sleep: the screen fades, eight hours pass, you wake rested.
- **Needs:** hunger, thirst and energy drain slowly. Starving or going thirsty hurts; you slowly heal while fed and watered. There is no HUD on your wrist; the needs are felt, not read.
- **Day and night:** one directional light is the sun by day and the moon by night. Sky, fog, ambient light, stars, moon and the glow of every window follow the time (a full day is 16 minutes). After dusk the nearest lamps in houses and along the path switch on. Every water tower has a red beacon.
- **Sound:** wind all day, birds in daylight, crickets at night. Moving and touching things makes no sound.

### Character and loading screen
- **The character:** a legless, bean-shaped hazmat survivor, built from simple shapes in `HazmatModel.cs`: faded, scuffed mustard-yellow suit with fabric creases, black seam tape and straps, a bulky hood with a boxy respirator and a reflective cyan visor, a grey filter canister on the chest, extra-long arms with an elbow, and chunky three-fingered rubber gloves. Textures are generated in code. The same model is your body, the figure in the menu, and the picture on the loading screen.
- **Loading screen:** at start you see only a picture of the character and a loading bar until the world has settled and you are placed.

### Deliberate glitches
The world is broken on purpose, in ways that never get in your way: some houses and towers have sunk into the ground and tilted (you can sometimes walk in through an upstairs window), a house and a water tower hang upside down in the sky, missing-texture cubes shiver in the fields, sheets of grass and dirt z-fight, chunks of hillside drift overhead, and giant glitched survivors are stuck waist-deep in the ground. Props have no colliders (`GlitchObject.cs`).

### The safe house, the tall ones and the way out
- **Safe house:** you start in the living room of one house near the road in, marked by a green lamp over its door. The monsters cannot enter its yard and give up the chase if you are inside.
- **The tall ones:** two monsters roam the hills. They are the survivor's model gone wrong: about 4.5 m tall, a stretched body, a squashed hood with extra eyes, three arms far too long (they walk on them) and one stubby one. They notice you within ~48 m and chase; if one catches you, you wake up back in the safe house. You hear a low rumble as they get close.
- **Two ways out:** touch the pink-and-black **error block** floating by the second water tower, or climb onto the safe house's roof and press the big red **button** on the ridge. Either makes the picture freeze for a few seconds like a crash, then you wake up in Level 37. (The cyan-and-black cubes in the fields are only decoration.)

### Level 37: the Poolrooms
A huge (960 m x 960 m, 40 x 40 halls) calm, empty marble complex of deep pools, shallow wading pools with columns and dry tiled halls, lit by skylights and thick with fog. Every wall has a doorway or a wide arch, and every pool has a dry walkway, so everywhere is reachable. There are no hostile creatures. Look for almond water, fruit, bread and tins on the benches and pool edges, and sun loungers you can sleep on. Three small survivors wander about: **Bob**, **No I'm Bob** (purple) and **I'm actually Bob** (blue). It is built far from the village (`MapBuilder.Pool.cs`, `PoolLayout.cs`) and split into chunks so only nearby halls are drawn.

### Main menu (a place you can walk around)
You spawn at the end of a short hall in the Level 0 look (nothing hostile). Pads by the spawn set **Volume** and **Speed** (saved). The hall ends at a crossing with signs: turn **left** for the cosmetics room, **right** for the gamemode room. Buttons are pressed by slapping them.
- **Cosmetics room:** a shop screen on the west wall (pads: CATEGORY, <, >, BUY / EQUIP) and a real-time mirror on the north wall. Stepping through items tries them on, so you see them in the mirror; buy with coins (start with 300; +25 for arriving in a level, +20 per Bacteria and +40 per tall one shot with the gun). The first item of each category is free. Leave without buying and you go back to what you own.
- **Gamemode room:** two pedestals with stone statues and a PLAY post each.
  1. **Regular** (the survivor running from the Level 0 monster): PLAY drops you into Level 0 as before.
  2. **Backrooms with...** (the survivor with a gun): PLAY takes you to the **lobby**, a room with Level 0 walls. Vote for a mode (**With a gun** or **Regular**) and a level (**Level 0**, **the village**, **Level 37**), then press START (BACK returns to the menu). You are the only voter for now, so your vote wins; real multiplayer voting would need networking.
- **With a gun:** a gun appears in your right glove; pull the right trigger to fire. Shots hit the first monster in line unless a wall is in the way. Bacteria take 5 hits and the tall ones 10; they come back after a while.

### Level 0: where you play
You wake up in a random room of **Level 0**: a 480 m x 480 m, ~600-room maze of yellowed diamond wallpaper, damp tan carpet, low ceilings and fluorescent tubes (some dead, some missing), with wall sockets and big open halls, pillars and free-standing partitions (`Level0Layout.cs`, `MapBuilder.Level0.cs`).
- **The hum:** a constant, over-loud fluorescent buzz.
- **Not Euclidean:** 14 pairs of far-apart doorways are secretly linked (`TopologyShift`). Walk through one and you come out of the other, still going the same way, in a room that looks just like the last. Walk a straight line and you end up somewhere else.
- **The Bacteria:** three identical tall black stick-figure humanoids roam and hunt you by path-finding through the maze. They are the only threat. If one gets you, you wake up at your checkpoint.
- **Scarcity:** about 40 almond waters and tins on cardboard boxes in room corners, each usable once. Hunger, thirst and exhaustion are the other danger.
- **The way out:** three stretches of wall far from the middle are not really there. Find one and walk into it: you fall out of the level and land in the village safe house.

### The village
Reached by falling out of Level 0. (Everything below about the village is unchanged.)

### Water towers and spawning
There is a big tower on the central hill and five more on the tallest other hills, each with its own path up.  The old spawn hub (wardrobe/mirror, terminal, gamemode console, CCTV) was removed; its scripts are still in `Scripts/Hub` and `Scripts/Cosmetics` for re-use.

### Performance
This is a lot of world for a standalone headset: terrain and houses are batching-static where they can be, there are no realtime shadows, and only a handful of real lights are on at night (`NightLightManager.maxLit`). If Quest struggles, reduce `SuburbLayout.HouseCount` (houses far from you are switched off by `ChunkVisibility` anyway), raise the fog density, or lower `farClipPlane`.
