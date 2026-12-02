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

## The game: Backrooms with a gun

Menu **Monk > Build Liminal Suburb** (empty scene, URP assigned) builds everything; save the scene afterwards. **(new random layout)** builds a different seed. (The menu item keeps its old name because the Quest build calls it.)

### Main menu (2D)
At start, after the loading screen, a flat menu panel appears in front of you. Point with the **laser** from your right glove and pull the right trigger. Choose a mode (the game is paused while the menu is open):
- **Unlimited** (Level 0): infinite health and infinite ammo (you still have to reload).
- **Survival** (Level 37, the Poolrooms): finite ammo that you have to find, and you can die. When you die the menu comes back.
Volume and Speed (arm launch strength) buttons are on the panel.

### The gun shop (your safe room, Level 0)
You start inside a sealed room in the middle of Level 0 with **three sliding glass doors**, a **poster about the Crawler** (a monster), and a **counter** with a clerk behind it, a survivor in a red **GUNS** cap. Walk up to him and a menu pops up: use the laser to buy a gun with coins. The shop is **safe**: monsters cannot enter and give up the chase if you are inside. Step outside and they come for you.

### Guns and controls
- You start with a **Glock**. Others to buy: Revolver, SMG, Shotgun, Rifle, Sniper (`GunDefs.cs`).
- **Right trigger** fire, **B** reload, **A** switch to the next gun you own. A small readout above the gun shows its name and ammo. Reloading takes a moment; an empty magazine reloads when you pull the trigger.
- Coins: you start with 300; shooting monsters earns more (Bacteria 20, Crawlers 15).

### Level 0 (unlimited)
A 480 m x 480 m, ~600-room maze of yellowed diamond wallpaper, damp carpet, low ceilings and humming fluorescent tubes (`Level0Layout.cs`). Pairs of far-apart doorways are secretly linked, so walking in a straight line puts you somewhere else. Outside the shop:
- **Bacteria:** tall black stick-figure humanoids (5 hits): a visible ribcage and spine, jointed limbs, long thin fingers, a smooth faceless head that tilts and twitches.
- **Crawlers:** low, pale, fast, on all fours (3 hits): ribbed body with a spine ridge, a skull with sunken eyes and a lower jaw full of teeth that snaps open when they chase, long spider-like limbs with dark claws. Monsters find you by path-finding through the maze and come back some time after they are shot.

### Level 37: the Poolrooms (survival)
A 960 m x 960 m marble complex of deep pools, shallow wading pools and dry halls, with fog, skylights and a quiet hum (`PoolLayout.cs`). You carry your guns but have little spare ammo: pick up **ammo boxes** (walk over them) in the dry halls. Bacteria and Crawlers hunt you here too, and your health, hunger and thirst matter: find almond water, fruit, bread and tins. Three friendly little survivors, **Bob**, **No I'm Bob** and **I'm actually Bob**, wander about.

### Character
The survivor model (`HazmatModel.cs`): a legless, bean-shaped hazmat suit with a hood, respirator and cyan visor, very long arms and chunky three-fingered gloves. It is your body, the clerk, and the loading-screen figure.

### What was removed
The village, the 3D main-menu hall, the cosmetics room, the gamemode statues and the vote lobby are no longer part of the game (the village's runtime scripts are still in the repo; its builders are in git history).

### Performance
Big levels are built in chunks and only the ones near you are switched on. If Quest struggles, reduce the fog distance or `ChunkVisibility.radius`.
