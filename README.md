# Flexible Finger Bones

BepInEx mod for the game Peripeteia. Marie's gauntlet fingers get joints and close round what she holds.

See [README.txt](README.txt) for the full guide, settings and changelog.

Melee Overhaul already has this built in: don't use both.

## Install

Requires BepInEx 6 bleeding edge build 793 (`BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.793+dbc82f0.zip` from https://builds.bepinex.dev/projects/bepinex_be). BepInEx 5 and the Mono versions don't work: the game is IL2CPP.

Put `FlexibleFingerBones.dll` into `Peripeteia\BepInEx\plugins\FlexibleFingerBones\`.

## Building

```
dotnet build -c Release -p:GameDir="C:\path\to\Peripeteia"
```

The game folder must have BepInEx installed and started once (for the `BepInEx\interop` assemblies). The build copies the mod into `BepInEx\plugins\FlexibleFingerBones`.

## License

MIT
