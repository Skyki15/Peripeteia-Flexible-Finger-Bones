using System.Collections.Generic;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using UnityEngine;

namespace FlexibleFingerBones;

/// <summary>
/// The mesh and renderer calls that differ between the game (IL2CPP wrappers) and a normal Unity project.
/// In the Unity editor each of these is a single plain call (mesh.vertices, mesh.boneWeights = w, ...).
/// </summary>
internal static class MeshIO
{
    public static Vector3[] Vertices(Mesh m)
    {
        var a = m.vertices;
        var r = new Vector3[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static Vector3[] Normals(Mesh m)
    {
        var a = m.normals;
        var r = new Vector3[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static Vector4[] Tangents(Mesh m)
    {
        var a = m.tangents;
        var r = new Vector4[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static Vector2[] Uv(Mesh m)
    {
        var a = m.uv;
        var r = new Vector2[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static int VertexCount(Mesh m) => m.vertexCount;

    public static BoneWeight[] Weights(Mesh m)
    {
        var a = m.boneWeights;
        var r = new BoneWeight[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static Matrix4x4[] Bindposes(Mesh m)
    {
        var a = m.bindposes;
        var r = new Matrix4x4[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static List<int[]> Triangles(Mesh m)
    {
        var list = new List<int[]>();
        for (int s = 0; s < m.subMeshCount; s++)
        {
            var a = m.GetTriangles(s);
            var r = new int[a.Length];
            for (int i = 0; i < r.Length; i++) r[i] = a[i];
            list.Add(r);
        }
        return list;
    }

    public static Transform[] Bones(SkinnedMeshRenderer smr)
    {
        var a = smr.bones;
        if (a is null) return new Transform[0];
        var r = new Transform[a.Length];
        for (int i = 0; i < r.Length; i++) r[i] = a[i];
        return r;
    }

    public static void SetBones(SkinnedMeshRenderer smr, Transform[] bones)
    {
        var a = new Il2CppReferenceArray<Transform>(bones.Length);
        for (int i = 0; i < bones.Length; i++) a[i] = bones[i];
        smr.bones = a;
    }

    public static void SetWeights(Mesh m, BoneWeight[] w) => m.boneWeights = new Il2CppStructArray<BoneWeight>(w);

    public static void SetBindposes(Mesh m, Matrix4x4[] b) => m.bindposes = new Il2CppStructArray<Matrix4x4>(b);

    /// <summary>A new mesh from these arrays, with the bounds of <paramref name="like"/>.</summary>
    public static Mesh Make(Mesh like, string name, Vector3[] verts, Vector3[] normals, Vector4[] tangents, Vector2[] uv,
        BoneWeight[] weights, Matrix4x4[] bind, List<int[]> triangles)
    {
        var m = new Mesh { name = name };
        m.vertices = new Il2CppStructArray<Vector3>(verts);
        m.normals = new Il2CppStructArray<Vector3>(normals);
        m.tangents = new Il2CppStructArray<Vector4>(tangents);
        m.uv = new Il2CppStructArray<Vector2>(uv);
        SetBindposes(m, bind);
        SetWeights(m, weights);
        m.subMeshCount = triangles.Count;
        for (int s = 0; s < triangles.Count; s++) m.SetTriangles(new Il2CppStructArray<int>(triangles[s]), s, false, 0);
        m.bounds = like.bounds;
        return m;
    }

    public static Mesh Copy(Mesh m) => Object.Instantiate(m.Cast<Object>())?.TryCast<Mesh>();
}
