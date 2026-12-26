using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace FlexibleFingerBones;

/// <summary>
/// Flexible Finger Bones: her gauntlet fingers get joints of their own, and her hands close round what she holds.
/// </summary>
[BepInPlugin(Guid, Name, Version)]
public class Plugin : BasePlugin
{
    public const string Guid = "community.peripeteia.flexiblefingerbones";
    public const string Name = "Flexible Finger Bones";
    public const string Version = "1.0.0";

    internal static ManualLogSource L;

    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<float> CloseTime;
    internal static ConfigEntry<float> GunFingers, GunTrigger, GunThumb;
    internal static ConfigEntry<float> MeleeFingers, MeleeIndex, MeleeThumb;
    internal static ConfigEntry<float> SupportFingers, SupportIndex, SupportThumb;

    public override void Load()
    {
        L = Log;

        // All hidden from the Mod Configurator, as they were in Melee Overhaul (the user's wish, 1.5.5 there).
        Enabled = Config.Bind("General", "Enabled", true, new ConfigDescription(
            "Her fingers close round the weapon in her hand. Off: her hands stay open, as the game made them.", null, "Hidden"));
        CloseTime = Config.Bind("General", "CloseTime", 0.15f, new ConfigDescription(
            "Seconds her fingers take to close round a weapon or to open again.", new AcceptableValueRange<float>(0.02f, 1f), "Hidden"));

        GunFingers = Amount("Gun grip", "Fingers", 0.45f, "How far the middle, ring and little fingers of her right hand close round a gun's grip.");
        GunTrigger = Amount("Gun grip", "TriggerFinger", 0.25f, "How far the index finger closes (it rests on the trigger).");
        GunThumb = Amount("Gun grip", "Thumb", 0.5f, "How far the thumb closes round the grip.");

        MeleeFingers = Amount("Melee grip", "Fingers", 0.6f, "How far the middle, ring and little fingers close round a sabre's, knife's or other melee weapon's handle.");
        MeleeIndex = Amount("Melee grip", "IndexFinger", 0.6f, "How far the index finger closes round the handle.");
        MeleeThumb = Amount("Melee grip", "Thumb", 0.6f, "How far the thumb closes round the handle.");

        SupportFingers = Amount("Support hand", "Fingers", 0.4f,
            "Her left hand on the front of a two-handed weapon (or on the magazine while reloading): how far the middle, ring and little fingers close.");
        SupportIndex = Amount("Support hand", "IndexFinger", 0.4f, "How far the left index finger closes.");
        SupportThumb = Amount("Support hand", "Thumb", 0.4f, "How far the left thumb closes.");

        Patches.Apply();
        Log.LogInfo($"{Name} {Version} loaded - her fingers close round what she holds.");
    }

    private ConfigEntry<float> Amount(string section, string key, float value, string what) =>
        Config.Bind(section, key, value, new ConfigDescription(what + " 0 = open (as the game made the hand), 1 = a tight fist.",
            new AcceptableValueRange<float>(0f, 1f), "Hidden"));
}

internal static class Patches
{
    private static Harmony _harmony;

    public static void Apply()
    {
        _harmony = new Harmony(Plugin.Guid);
        // Last among the postfixes: other mods that move her hands after the animation have done so.
        bool late = TryPatch(AccessTools.Method(typeof(CameraPivot), nameof(CameraPivot.LateUpdate)), null,
            new HarmonyMethod(typeof(Patches), nameof(LatePostfix)) { priority = Priority.Last });
        Plugin.L.LogInfo($"Hooks: hands={late}");
    }

    private static bool TryPatch(MethodBase method, HarmonyMethod prefix, HarmonyMethod postfix = null)
    {
        if (method == null) return false;
        try
        {
            _harmony.Patch(method, prefix, postfix);
            return true;
        }
        catch (Exception e)
        {
            Plugin.L.LogWarning($"Could not hook {method.DeclaringType?.Name}.{method.Name}: {e.Message}");
            return false;
        }
    }

    private static void LatePostfix(CameraPivot __instance)
    {
        try
        {
            // Only once per frame, for the player's own camera pivot.
            if (Refs.InLevel && Util.Alive(Refs.Movement.camPivot) && Refs.Movement.camPivot.Pointer != __instance.Pointer) return;
            Hands.Tick();
        }
        catch (Exception e) { Util.Warn("hands", e); }
    }
}
