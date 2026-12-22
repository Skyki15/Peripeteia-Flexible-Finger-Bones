using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace FlexibleFingerBones;

internal static class Util
{
    private static readonly Dictionary<string, float> LastWarn = new();

    /// <summary>True if the wrapper is usable and (for Unity objects) not destroyed.</summary>
    public static bool Alive(Il2CppObjectBase o)
    {
        if (o is null) return false;
        try
        {
            if (o.WasCollected) return false;
            if (o is UnityEngine.Object u) return u != null;
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Logs a warning at most once every 10 seconds per key (this runs every frame).</summary>
    public static void Warn(string key, Exception e)
    {
        float now = Time.realtimeSinceStartup;
        if (LastWarn.TryGetValue(key, out var last) && now - last < 10f) return;
        LastWarn[key] = now;
        Plugin.L.LogWarning($"[{key}] {e.GetType().Name}: {e.Message}");
    }
}

/// <summary>The live player's components. Found again after loads, deaths and level changes.</summary>
internal static class Refs
{
    public static PlayerMovement Movement;
    public static HealthScript Health;
    public static PlayerShootScript Shooter;

    private static float _nextSearch;

    public static bool InLevel => Util.Alive(Movement) && Util.Alive(Health) && Util.Alive(Shooter);

    public static bool Busy()
    {
        try { return SaveSystem.isSaving || SaveSystem.isLoading || SaveSystem.transitioningScenesFromLoad; }
        catch { return true; }
    }

    public static void Refresh()
    {
        float now = Time.unscaledTime;
        if (now < _nextSearch) return;
        _nextSearch = now + 1f;
        if (InLevel && !Movement.onMainMenu) return;

        Movement = null;
        Health = null;
        Shooter = null;
        foreach (var pm in UnityEngine.Object.FindObjectsOfType<PlayerMovement>())
        {
            if (!Util.Alive(pm) || pm.onMainMenu) continue;
            var hs = pm.playerHP;
            if (!Util.Alive(hs)) continue;
            Movement = pm;
            Health = hs;
            Shooter = pm.playerShoot;
            break;
        }
    }
}
