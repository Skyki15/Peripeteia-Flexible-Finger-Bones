using System;
using System.Collections.Generic;
using UnityEngine;

namespace FlexibleFingerBones;

/// <summary>
/// For other mods. Reference FlexibleFingerBones.dll (Private=false) and call these. A mod that can't do without puts
/// [BepInDependency("community.peripeteia.flexiblefingerbones")] on its plugin class: BepInEx then loads this mod first,
/// and doesn't load yours without it. With BepInDependency.DependencyFlags.SoftDependency yours loads either way; then
/// check IL2CPPChainloader.Instance.Plugins.ContainsKey("community.peripeteia.flexiblefingerbones") before you call.
///
/// The amounts are 0 (open: the hand as the model is made) to 1 (a tight fist). Who poses a hand: HoldPose first, then the
/// posers (AddPoser), then the mod's own grips (gun, melee weapon, support hand, open).
/// </summary>
public static class Api
{
    internal sealed class Hold
    {
        public readonly float[] Curl = new float[5];
        public float Until;
        public bool On => Time.unscaledTime < Until;
    }

    internal static readonly Hold RightHold = new(), LeftHold = new();
    internal static readonly List<(string mod, Func<bool, Transform, float[], string> pose)> Posers = new();
    private static bool _told;

    /// <summary>
    /// Your mod is asked every frame how a hand's fingers are, right before they move (at the end of
    /// CameraPivot.LateUpdate, when every mod has placed her hands): <paramref name="poser"/>(leftHand, hand bone, amounts)
    /// fills in the amounts (index, middle, ring, little, thumb) and returns the pose's name for the log; it returns null
    /// for a hand it doesn't pose now. The first mod that answers has the hand. Add it once, when your plugin loads.
    /// Asked only while she's alive and the hand has its joints.
    /// </summary>
    public static void AddPoser(string mod, Func<bool, Transform, float[], string> poser)
    {
        if (poser is null) throw new ArgumentNullException(nameof(poser));
        Posers.Add((mod, poser));
        Plugin.L?.LogInfo($"{mod} poses her fingers too.");
    }

    /// <summary>Stops asking it.</summary>
    public static void RemovePoser(Func<bool, Transform, float[], string> poser) => Posers.RemoveAll(p => p.pose == poser);

    /// <summary>
    /// Her hand takes this pose. Call it every frame while you want it: it lasts 0.2 seconds, so a hand is never left
    /// stuck if your mod stops. <paramref name="fingers"/> is the middle, ring and little finger.
    /// </summary>
    public static void HoldPose(bool leftHand, float fingers, float index, float thumb) =>
        HoldPose(leftHand, index, fingers, fingers, fingers, thumb);

    /// <summary>The same with every finger's own amount.</summary>
    public static void HoldPose(bool leftHand, float index, float middle, float ring, float little, float thumb)
    {
        var h = leftHand ? LeftHold : RightHold;
        h.Curl[0] = index;
        h.Curl[1] = middle;
        h.Curl[2] = ring;
        h.Curl[3] = little;
        h.Curl[4] = thumb;
        h.Until = Time.unscaledTime + 0.2f;
        if (_told) return;
        _told = true;
        Plugin.L?.LogInfo("Another mod is posing her hands through the API.");
    }

    /// <summary>Ends HoldPose at once (otherwise it happens 0.2 s after the last one).</summary>
    public static void Release(bool leftHand) => (leftHand ? LeftHold : RightHold).Until = 0f;

    /// <summary>
    /// One of the mod's own grips as it is in the settings, to start a pose of yours from: "gun", "melee" or "support".
    /// Fills in index, middle, ring, little, thumb; false (all 0) for any other name.
    /// </summary>
    public static bool Grip(string name, float[] amounts)
    {
        (float fingers, float index, float thumb) = name switch
        {
            "gun" => (Plugin.GunFingers.Value, Plugin.GunTrigger.Value, Plugin.GunThumb.Value),
            "melee" => (Plugin.MeleeFingers.Value, Plugin.MeleeIndex.Value, Plugin.MeleeThumb.Value),
            "support" => (Plugin.SupportFingers.Value, Plugin.SupportIndex.Value, Plugin.SupportThumb.Value),
            _ => (0f, 0f, 0f),
        };
        amounts[0] = index;
        amounts[1] = amounts[2] = amounts[3] = fingers;
        amounts[4] = thumb;
        return name is "gun" or "melee" or "support";
    }

    /// <summary>The hand has its finger joints (the current player's).</summary>
    public static bool IsRigged(bool leftHand) => Hands.RigOf(leftHand) is { } r && r.Alive;

    /// <summary>
    /// One of the hand's finger joints: "Index1".."Index3", "Middle1".."Middle3", "Ring1".."Ring3", "Little1".."Little3",
    /// "Thumb1", "Thumb2" (1 = knuckle). Null if the hand isn't rigged. Flexible Finger Bones sets their rotations every
    /// frame in a CameraPivot.LateUpdate postfix at Harmony's Priority.Last; to turn them yourself, do it after that (the
    /// same postfix with priority Priority.Last - 100).
    /// </summary>
    public static Transform Joint(bool leftHand, string name)
    {
        var rig = Hands.RigOf(leftHand);
        if (rig is null || !rig.Alive) return null;
        int i = Array.IndexOf(GauntletRig.JointNames, name);
        return i < 0 ? null : rig.Joints[i];
    }
}
