# Flexible Finger Bones

BepInEx mod for the game Peripeteia. Marie's gauntlet fingers get joints and close round what she holds.

**Download:** [Flexible Finger Bones on ModDB](https://www.moddb.com/games/peripeteia/addons/flexible-finger-bones)

See [README.txt](README.txt) for the full guide, settings and changelog.

## Mods that use it

- Weapon HUD Editor (1.3.0 or newer): set each finger per gun.
- Melee Overhaul (1.5.8 or newer): finger poses for its melee weapons. Older versions turn their own finger poses off while this mod is installed.

Both also work without it. To use it in your own mod, see "For modders" in [README.txt](README.txt) and [Api.cs](Api.cs).

Thanks to FullAutoWitch for the idea of adding loop cuts to her fingers.

## Install

Requires BepInEx 6 bleeding edge build 793 (`BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip` from https://builds.bepinex.dev/projects/bepinex_be). BepInEx 5 and the Mono versions don't work: the game is IL2CPP.

Put `FlexibleFingerBones.dll` into `Peripeteia\BepInEx\plugins\FlexibleFingerBones\`.

## Building

```
dotnet build -c Release -p:GameDir="C:\path\to\Peripeteia"
```

The game folder must have BepInEx installed and started once (for the `BepInEx\interop` assemblies). The build copies the mod into `BepInEx\plugins\FlexibleFingerBones`.

## License

Copyright (c) 2026 SkyKi. [Creative Commons Attribution 4.0 International](https://creativecommons.org/licenses/by/4.0/) (CC BY 4.0): you may use, change and share it, as long as you credit SkyKi, link the license and say if you changed it.
