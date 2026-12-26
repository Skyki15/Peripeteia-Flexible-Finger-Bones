Flexible Finger Bones 1.0.0 (Peripeteia)
========================================

Marie's gauntlet fingers get joints of their own, and her hands close
round what she holds.

In the game her hand meshes only follow the hand bone, so her fingers
never move: she holds every gun and sabre with an open hand. This mod
finds the gauntlet's fingers in her hand models when a level starts, puts
new joints at the gauntlet's own knuckles (three per finger, two for the
thumb) and moves the finger plates onto them. It also adds loop cuts to
the fingers, so they keep their thickness when they bend. Then:

- Right hand on a gun's grip: the fingers close round it, the index
  finger rests on the trigger.
- Right hand on a sabre, knife or other melee weapon: a firmer grip, the
  index finger closed too.
- Left hand on the front of a two-handed gun (or on the magazine while
  reloading): it closes round it.
- A hand that isn't on a weapon opens again, as the game made it.

Other mods can pose her fingers with it. Melee Overhaul does: with it her
fingers follow every pose of the Katana, the Sabre, the Sword of
Stalingrad and the Hook. Use Melee Overhaul 1.5.8 or newer: older ones
switch their own finger poses off while this mod is installed. Some mods
don't start without this one.

The fingers close and open smoothly. It works in first and third person
and with every outfit. Nothing is saved: without the mod her hands are as
they were.


SETTINGS
--------
Only in the file (not in the Mod Configurator's menu)
BepInEx\config\community.peripeteia.flexiblefingerbones.cfg
(created on the first start; edit it while the game is closed).
Amounts go from 0 (open, as the game made the hand) to 1 (a tight fist).

[General]
- Enabled        On/off. Default on.
- CloseTime      Seconds the fingers take to close or open. Default 0.15.

[Gun grip] (right hand on a gun)
- Fingers        Middle, ring and little fingers. Default 0.45.
- TriggerFinger  Index finger. Default 0.25.
- Thumb          Default 0.5.

[Melee grip] (right hand on a melee weapon)
- Fingers        Default 0.6.
- IndexFinger    Default 0.6.
- Thumb          Default 0.6.

[Support hand] (left hand on the front of a gun)
- Fingers        Default 0.4.
- IndexFinger    Default 0.4.
- Thumb          Default 0.4.


FOR MODDERS
-----------
Reference FlexibleFingerBones.dll and use the class FlexibleFingerBones.Api.
If your mod can't do without it, put this on your plugin class:
    [BepInDependency("community.peripeteia.flexiblefingerbones")]
BepInEx then loads this mod first. If a player doesn't have it, yours isn't
loaded and the log says why, so name it on your mod page.
Amounts go from 0 (open) to 1 (a tight fist).
- Api.AddPoser(mod, poser): for a mod that poses her hands often. Call it
  once, when your plugin loads. Every frame, right before the fingers move,
  poser(leftHand, hand, amounts) is asked: fill in the five amounts (index,
  middle, ring, little, thumb) and return a name for the log, or null for a
  hand you don't pose now. The first mod that answers has the hand.
- Api.RemovePoser(poser): stop asking.
- Api.HoldPose(leftHand, fingers, index, thumb) or
  Api.HoldPose(leftHand, index, middle, ring, little, thumb): for a pose now
  and then; it goes before every poser. Call it every frame while you want
  it; it lasts 0.2 seconds, so a hand is never left stuck.
- Api.Release(leftHand): end HoldPose at once.
- Api.Grip(name, amounts): the mod's own grip "gun", "melee" or "support" as
  it is in the settings, to start from.
- Api.IsRigged(leftHand): the current player's hand has finger joints.
- Api.Joint(leftHand, name): one finger joint ("Index1".."Index3",
  "Middle1".."Middle3", "Ring1".."Ring3", "Little1".."Little3", "Thumb1",
  "Thumb2"; 1 = knuckle). The mod sets their rotations in a postfix of
  CameraPivot.LateUpdate with Harmony's Priority.Last; turn them yourself
  after that (Priority.Last - 100).

How the rig is made is described at the top of GauntletRig.cs in the
source. That file is plain Unity code (the game-specific calls are in
MeshIO.cs), so it also runs in the Unity editor.


REQUIREMENTS
------------
- Peripeteia (Steam, PC).
- BepInEx 6 bleeding edge, build 793, Unity IL2CPP x64 (the version the
  mod was tested with). The file is
      BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip
  from https://builds.bepinex.dev/projects/bepinex_be
  BepInEx 5 and the "Unity.Mono" versions do NOT work: the game is IL2CPP.


INSTALLATION
------------
1. Open the game folder: in Steam, right-click Peripeteia > Manage >
   Browse local files (the folder with Peripeteia.exe in it).
2. Extract the BepInEx zip into that folder. Next to Peripeteia.exe there
   is now a BepInEx folder, a dotnet folder, winhttp.dll and
   doorstop_config.ini.
3. Start the game once, wait for the main menu, then quit. The first start
   takes a few minutes and needs an internet connection: BepInEx downloads
   Unity's engine libraries once and builds the files mods need from them.
   After that it works offline.
4. Extract this mod's zip into the game folder too, so the mod ends up at
       Peripeteia\BepInEx\plugins\FlexibleFingerBones\FlexibleFingerBones.dll
5. Start the game. The console (and BepInEx\LogOutput.log) now shows
       Flexible Finger Bones 1.0.0 loaded - her fingers close round what she holds.
   and, once a level has started, "Right hand rigged" and "Left hand
   rigged".

Steam Deck / Linux (Proton): BepInEx only loads with this in the game's
launch options (Steam > right-click Peripeteia > Properties > General >
Launch options):
    WINEDLLOVERRIDES="winhttp=n,b" %command%


CHANGELOG
---------
1.0.0  First release. Thanks to FullAutoWitch for the idea of adding loop
       cuts to her fingers.
