using UnityEngine;

namespace FlexibleFingerBones;

/// <summary>
/// For other mods. Reference FlexibleFingerBones.dll (Private=false) and call these; check that the plugin is loaded first
/// (BepInEx: IL2CPPChainloader.Instance.Plugins.ContainsKey("community.peripeteia.flexiblefingerbones")) if it is optional.
///
/// The amounts are 0 (open: the hand as the model is made) to 1 (a tight fist).
/// </summary>
public static class Api
{
    internal struct Hold
    {
        public float Fingers, Index, Thumb, Until;
        public bool On => Time.unscaledTime < Until;
    }

    internal static Hold RightHold, LeftHold;
    private static bool _told;

    /// <summary>
    /// Her hand takes this pose instead of the one Flexible Finger Bones picks (gun grip, melee grip, support hand, open).
    /// Call it every frame while you want it: it lasts 0.2 seconds, so a hand is never left stuck if your mod stops.
    /// </summary>
    public static void HoldPose(bool leftHand, float fingers, float index, float thumb)
    {
        var h = new Hold
        {
            Fingers = Mathf.Clamp01(fingers),
            Index = Mathf.Clamp01(index),
            Thumb = Mathf.Clamp01(thumb),
            Until = Time.unscaledTime + 0.2f,
        };
        if (leftHand) LeftHold = h;
        else RightHold = h;
        if (_told) return;
        _told = true;
        Plugin.L?.LogInfo("Another mod is posing her hands through the API.");
    }

    /// <summary>Gives the hand back to Flexible Finger Bones at once (otherwise it happens 0.2 s after the last HoldPose).</summary>
    public static void Release(bool leftHand)
    {
        if (leftHand) LeftHold = default;
        else RightHold = default;
    }

    /// <summary>The hand has its finger joints (the current player's).</summary>
    public static bool IsRigged(bool leftHand) => Hands.RigOf(leftHand) is { } r && r.Alive;

    /// <summary>
    /// One of the hand's finger joints: "Index1".."Index3", "Middle1".."Middle3", "Ring1".."Ring3", "Little1".."Little3",
    /// "Thumb1", "Thumb2" (1 = knuckle). Null if the hand isn't rigged. Flexible Finger Bones sets their rotations in
    /// CameraPivot.LateUpdate; to pose them yourself, do it after that (for example in Application.onBeforeRender).
    /// </summary>
    public static Transform Joint(bool leftHand, string name)
    {
        var rig = Hands.RigOf(leftHand);
        if (rig is null || !rig.Alive) return null;
        int i = System.Array.IndexOf(GauntletRig.JointNames, name);
        return i < 0 ? null : rig.Joints[i];
    }
}
