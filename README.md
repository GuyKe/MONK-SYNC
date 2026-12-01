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

Menu **Monk > Build Liminal Suburb** (empty scene, URP assigned) generates the whole world, the spawn hub, the player rig and all systems. Save the scene afterwards. **Monk > Build Liminal Suburb (new random layout)** builds a different village (new seed).

The look is a pastel, empty, uncanny suburb: rolling bright-green hills under a pale blue sky, a dirt path winding up a big hill to a white water tower, cream two-storey clapboard houses with brown gabled roofs, white four-pane windows and a tan side wing, white picket fences. Nobody is home.

### The world
- **Terrain:** 360 m of rolling hills (procedural mesh chunks with mesh colliders), ringed by steep hills so there is no way out. House pads and the hub pad are levelled; everything comes from a seed (`SuburbLayout.cs`, with tests).
- **Houses (12):** each has a front door that is always open, a ground floor with a living room, a bed and a kitchen wing, a staircase, and an upper floor with two more beds. Windows are real openings with glass.
- **Food and water in every house:** a fridge and tap that never run out, plus apples, bread, tinned food, water bottles and a jug that vanish for a while when used and then come back. Slap them to eat or drink.
- **Beds:** slap a bed to sleep: the screen fades, eight hours pass, you wake rested.
- **Needs:** hunger, thirst and energy drain slowly. Starving or going thirsty hurts; you slowly heal while fed and watered. Raise your left hand in front of you for the wrist display: time, health, food, water, energy.
- **Day and night:** one directional light is the sun by day and the moon by night. Sky, fog, ambient light, stars, moon and the glow of every window follow the time (a full day is 16 minutes). After dusk the nearest lamps in houses and along the path switch on. The water tower has a red beacon.
- **Sound:** wind all day, birds in daylight, crickets at night, grass rustle, wood thuds, quiet hand touches.

### Spawn hub
A concrete facility at the north edge of the village, level with the ground, its airlock opening onto a flat apron where the main path starts.
- **Observation window:** a wide wire-reinforced glass window looking out over the village.
- **Airlock:** a heavy blast door with glowing push-buttons (inside and out), hydraulic sound, flashing lamps and a controller rumble.
- **Cosmetics wing:** a real-time mirror (a hidden camera renders your reflection with an off-axis frustum, only while you are near), mannequins, rotating holograms, and a wardrobe board for hat, visor, badge and seven hazmat colours. Choices are saved. Your head, hat and visor are on a layer your own camera cannot see, but the mirror can.
- **Terminal:** a retro CRT with a physical keyboard. Type a display name (shown on a name tag in the mirror, saved) and flip to a stats page that includes the in-game clock.
- **Gamemode console:** four mode buttons, two working levers and status screens. Changing the mode changes the hub's lights and alarms: cool white / pulsing red with a siren / dim amber with a klaxon / racing green with a ticking beep. Gamemodes themselves come later.
- **CCTV wall:** six live monitors showing real cameras on the water tower, the arrivals apron, three streets and the hill path. Cameras render one at a time and only while you are near the wall.

### Performance
This is a lot of world for a standalone headset: terrain and houses are batching-static where they can be, there are no realtime shadows, and only a handful of real lights are on at night (`NightLightManager.maxLit`). If Quest struggles, reduce the number of houses in `SuburbLayout`, raise the fog density, or lower `farClipPlane`.
