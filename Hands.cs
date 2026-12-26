using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace FlexibleFingerBones;

/// <summary>
/// Rigs the player's hands once per level and closes the fingers round what she holds, every frame (CameraPivot.LateUpdate,
/// after the animation, the hand IK and other mods have placed her hands).
///  - Right hand on a gun's grip (the game's hand IK goal, IKControl.rightHandObj): gun grip, index finger on the trigger.
///  - Right hand on a melee weapon (a sabre, knife, hook...): melee grip.
///  - Left hand on the gun's front (IKControl.leftHandObj, or weaponGrabPoint while reloading): support grip.
///  - Otherwise the hand is open, as the game made it.
///  - Another mod can pose a hand instead (Api), as Melee Overhaul does with its swords.
/// "On" means the hand bone is within a few centimetres of that point, so a hand the game (or a mod) takes off the
/// weapon opens again.
/// </summary>
internal static class Hands
{
    private const float MaxKnuckle = 80f, MaxMiddle = 90f, MaxTip = 45f, MaxThumbBase = 55f, MaxThumbTip = 50f;
    private const float GripNear = 0.05f, GripFar = 0.12f;

    private sealed class Side
    {
        public string Name;
        public GauntletRig.HandRig Rig;
        public readonly float[] Target = new float[GauntletRig.JointCount];
        public string Shown = "open";
        public bool Posed; // by another mod (Api)

        // The renderers given the rigged mesh, with their own bones, to notice (and undo) a mesh swapped back.
        public Mesh Source, Rigged;
        public readonly List<(SkinnedMeshRenderer smr, Transform[] bones)> Renderers = new();
    }

    private static readonly Side Right = new() { Name = "Right hand" };
    private static readonly Side Left = new() { Name = "Left hand" };
    private static IntPtr _body;
    private static int _tries;
    private static float _nextTry, _nextCheck;
    private static int _logged;
    private static readonly float[] Mix = new float[5];

    public static GauntletRig.HandRig RigOf(bool left) => (left ? Left : Right).Rig;

    public static void Tick()
    {
        Refs.Refresh();
        if (!Refs.InLevel || Refs.Movement.onMainMenu) return;
        var ik = Refs.Movement.IK;
        var anim = Util.Alive(ik) ? ik.animator : null;
        if (!Util.Alive(anim)) return;

        if (anim.Pointer != _body)
        {
            _body = anim.Pointer;
            _tries = 0;
            _nextTry = 0f;
            Forget(Right);
            Forget(Left);
        }
        if (Time.unscaledTime >= _nextCheck)
        {
            _nextCheck = Time.unscaledTime + 1f;
            Check(Right);
            Check(Left);
        }
        if ((Right.Rig is null || Left.Rig is null) && _tries < 3 && Time.unscaledTime >= _nextTry)
        {
            _tries++;
            _nextTry = Time.unscaledTime + 2f;
            Build(anim);
        }
        if (Right.Rig is not null && !Right.Rig.Alive) Right.Rig = null;
        if (Left.Rig is not null && !Left.Rig.Alive) Left.Rig = null;
        if (Right.Rig is null && Left.Rig is null) return;

        Decide(ik);
        Move(Right, Step(Right));
        Move(Left, Step(Left));
    }

    // ------------------------------------------------------------------ poses

    private static void Decide(IKControl ik)
    {
        bool on = Plugin.Enabled.Value && !Refs.Health.dead;
        var gun = on ? Refs.Shooter.AttachedGun : null;
        bool armed = Util.Alive(gun) && gun.gameObject.activeInHierarchy;
        Right.Posed = Left.Posed = false;

        if (Right.Rig is not null && !(on && Posed(Right, false, Api.RightHold)))
        {
            float right = armed ? Near(Right.Rig.Hand, ik.rightHandObj) : 0f;
            bool melee = armed && Util.Alive(gun.melee) && Util.Alive(gun.melee.GetComponent<ItemInfo>()); // a gun's bayonet has no item
            if (melee) Aim(Right, Plugin.MeleeFingers.Value, Plugin.MeleeIndex.Value, Plugin.MeleeThumb.Value, right, "melee grip");
            else Aim(Right, Plugin.GunFingers.Value, Plugin.GunTrigger.Value, Plugin.GunThumb.Value, right, "gun grip");
        }
        if (Left.Rig is not null && !(on && Posed(Left, true, Api.LeftHold)))
        {
            float left = armed ? Math.Max(Near(Left.Rig.Hand, ik.leftHandObj), Near(Left.Rig.Hand, ik.weaponGrabPoint)) : 0f;
            Aim(Left, Plugin.SupportFingers.Value, Plugin.SupportIndex.Value, Plugin.SupportThumb.Value, left, "support grip");
        }
    }

    /// <summary>Another mod poses this hand now (Api: HoldPose, then the posers).</summary>
    private static bool Posed(Side s, bool left, Api.Hold hold)
    {
        s.Posed = true;
        if (hold.On)
        {
            Aim(s, hold.Curl, "pose from another mod");
            return true;
        }
        foreach (var (mod, pose) in Api.Posers)
        {
            Array.Clear(Mix, 0, Mix.Length);
            string shown;
            try { shown = pose(left, s.Rig.Hand, Mix); }
            catch (Exception e)
            {
                Util.Warn("poser " + mod, e);
                continue;
            }
            if (shown is null) continue;
            Aim(s, Mix, shown);
            return true;
        }
        s.Posed = false;
        return false;
    }

    /// <summary>1 when the hand is on the point, fading to 0 a few centimetres away.</summary>
    private static float Near(Transform hand, Transform point)
    {
        if (!Util.Alive(hand) || !Util.Alive(point)) return 0f;
        float d = (hand.position - point.position).magnitude;
        return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(GripNear, GripFar, d));
    }

    private static void Aim(Side s, float fingers, float index, float thumb, float amount, string what)
    {
        Mix[0] = index * amount;
        Mix[1] = Mix[2] = Mix[3] = fingers * amount;
        Mix[4] = thumb * amount;
        Aim(s, Mix, amount >= 0.5f ? what : "open");
    }

    /// <summary>Each finger's amount (index, middle, ring, little, thumb; 0 open .. 1 a tight fist) as the hand's target.</summary>
    private static void Aim(Side s, float[] curl, string shown)
    {
        for (int f = 0; f < 4; f++)
        {
            float a = Math.Clamp(curl[f], 0f, 1f);
            s.Target[f * 3] = a * MaxKnuckle;
            s.Target[f * 3 + 1] = a * MaxMiddle;
            s.Target[f * 3 + 2] = a * MaxTip;
        }
        float t = Math.Clamp(curl[4], 0f, 1f);
        s.Target[12] = t * MaxThumbBase;
        s.Target[13] = t * MaxThumbTip;
        if (shown == s.Shown) return;
        s.Shown = shown;
        if (_logged++ < 40) Plugin.L.LogInfo($"{s.Name}: {shown}");
    }

    /// <summary>
    /// How far the fingers get this frame. While the game stands still they don't move either, but for a hand another mod
    /// poses: that may be an editor that stops the game.
    /// </summary>
    private static float Step(Side s)
    {
        float dt = Time.timeScale <= 0f && s.Posed ? Time.unscaledDeltaTime : Time.deltaTime;
        return 1f - MathF.Exp(-dt / Math.Max(0.01f, Plugin.CloseTime.Value / 3f));
    }

    private static void Move(Side s, float k)
    {
        var rig = s.Rig;
        if (rig is null) return;
        for (int j = 0; j < GauntletRig.JointCount; j++)
        {
            float a = rig.Angle[j] + (s.Target[j] - rig.Angle[j]) * k;
            if (Math.Abs(a - s.Target[j]) < 0.01f) a = s.Target[j];
            rig.Bend(j, a);
        }
    }

    // ------------------------------------------------------------------ rigging

    private static void Forget(Side s)
    {
        s.Rig = null;
        s.Source = s.Rigged = null;
        s.Renderers.Clear();
        s.Shown = "open";
        s.Posed = false;
    }

    /// <summary>
    /// If something gave a rigged renderer another mesh: the hand's own mesh again gets the rigged copy back; any other
    /// mesh gets the renderer's own bones back (the finger joints would not match it).
    /// </summary>
    private static void Check(Side s)
    {
        if (s.Rig is null || !Util.Alive(s.Rigged)) return;
        for (int i = s.Renderers.Count - 1; i >= 0; i--)
        {
            var (smr, bones) = s.Renderers[i];
            if (!Util.Alive(smr))
            {
                s.Renderers.RemoveAt(i);
                continue;
            }
            var mesh = smr.sharedMesh;
            if (Util.Alive(mesh) && mesh.Pointer == s.Rigged.Pointer) continue;
            if (Util.Alive(mesh) && Util.Alive(s.Source) && mesh.Pointer == s.Source.Pointer)
            {
                smr.sharedMesh = s.Rigged;
                if (_logged++ < 40) Plugin.L.LogInfo($"{s.Name}: '{smr.name}' had its own mesh back, rigged again.");
                continue;
            }
            MeshIO.SetBones(smr, bones);
            s.Renderers.RemoveAt(i);
            if (_logged++ < 40) Plugin.L.LogInfo($"{s.Name}: '{smr.name}' got another mesh ('{(Util.Alive(mesh) ? mesh.name : "none")}'), its fingers are left alone.");
        }
    }

    private static void Build(Animator anim)
    {
        var smrs = anim.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToArray();
        bool last = _tries >= 3;
        if (Right.Rig is null) RigHand(Right, anim.GetBoneTransform(HumanBodyBones.RightHand), smrs, "R", last);
        if (Left.Rig is null) RigHand(Left, anim.GetBoneTransform(HumanBodyBones.LeftHand), smrs, "L", last);
    }

    /// <summary>
    /// Finds the mesh that makes this hand (the one with the most vertices on the hand bone alone), works out its finger
    /// rig, makes the joints and gives every renderer of that mesh the rigged copy.
    /// </summary>
    private static void RigHand(Side s, Transform hand, SkinnedMeshRenderer[] smrs, string tag, bool last)
    {
        string name = s.Name;
        if (!Util.Alive(hand))
        {
            if (last) Plugin.L.LogWarning($"{name}: no hand bone in her rig, left as it is.");
            return;
        }

        // The renderers using each mesh with this hand among its bones.
        var groups = new Dictionary<IntPtr, (Mesh mesh, int bone, List<SkinnedMeshRenderer> list)>();
        foreach (var smr in smrs)
        {
            if (!Util.Alive(smr)) continue;
            var mesh = smr.sharedMesh;
            if (!Util.Alive(mesh) || !mesh.isReadable || mesh.name.EndsWith(" (fingers)", StringComparison.Ordinal)) continue;
            var bones = MeshIO.Bones(smr);
            int bone = Array.FindIndex(bones, b => Util.Alive(b) && b.Pointer == hand.Pointer);
            if (bone < 0) continue;
            if (!groups.TryGetValue(mesh.Pointer, out var g)) groups[mesh.Pointer] = g = (mesh, bone, new List<SkinnedMeshRenderer>());
            if (g.bone == bone) g.list.Add(smr);
        }

        GauntletRig.Plan best = null;
        (Mesh mesh, int bone, List<SkinnedMeshRenderer> list) bestGroup = default;
        BoneWeight[] bestWeights = null;
        Matrix4x4[] bestBind = null;
        var reasons = new List<string>();
        foreach (var g in groups.Values)
        {
            try
            {
                var bind = MeshIO.Bindposes(g.mesh);
                var weights = MeshIO.Weights(g.mesh);
                if (g.bone >= bind.Length) continue;
                var plan = GauntletRig.Analyse(MeshIO.Vertices(g.mesh), weights, bind[g.bone], g.bone, MeshIO.Triangles(g.mesh), out var why);
                if (plan is null)
                {
                    if (!why.StartsWith("only ", StringComparison.Ordinal)) reasons.Add($"'{g.mesh.name}': {why}");
                    continue;
                }
                if (best is not null && plan.Moved <= best.Moved) continue;
                best = plan;
                bestGroup = g;
                bestWeights = weights;
                bestBind = bind;
            }
            catch (Exception e)
            {
                reasons.Add($"'{g.mesh.name}': {e.GetType().Name} {e.Message}");
            }
        }
        if (best is null)
        {
            if (last) Plugin.L.LogWarning($"{name}: no gauntlet fingers found, left as it is." + (reasons.Count > 0 ? " " + string.Join("; ", reasons) : ""));
            return;
        }

        var rig = GauntletRig.MakeJoints(best, hand, GauntletRig.FingerBases(hand), bestBind[bestGroup.bone], $"Flexible Finger Bones {tag} ");
        var rigged = GauntletRig.RiggedCopy(bestGroup.mesh, best, rig, bestWeights, bestBind, out var note);
        var names = new List<string>();
        foreach (var smr in bestGroup.list)
        {
            var bones = MeshIO.Bones(smr);
            if (bones.Length != bestBind.Length) continue;
            MeshIO.SetBones(smr, bones.Concat(rig.Joints).ToArray());
            smr.sharedMesh = rigged;
            s.Renderers.Add((smr, bones));
            names.Add(smr.name);
        }
        s.Rig = rig;
        s.Source = bestGroup.mesh;
        s.Rigged = rigged;
        Plugin.L.LogInfo($"{name} rigged ({string.Join(", ", names)}; mesh '{bestGroup.mesh.name}', {best.Moved} vertices now follow " +
                         $"{GauntletRig.JointCount} finger joints; {note}): {best.Report}");
    }
}
