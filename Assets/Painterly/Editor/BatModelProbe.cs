#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Echoes.Painterly.EditorTools
{
    public static class BatModelProbe
    {
        [MenuItem("Echoes/Level 2/Probe Bat Model")]
        public static void Probe()
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Level2/Enemies/smudge_bats.fbx");
            if (fbx == null)
            {
                Debug.LogError("[Echoes] smudge_bats.fbx could not be loaded!");
                return;
            }

            Debug.Log($"[Echoes] Loaded smudge_bats.fbx: '{fbx.name}' with {fbx.transform.childCount} children.");
            PrintHierarchy(fbx.transform, "");
        }

        private static void PrintHierarchy(Transform t, string indent)
        {
            Renderer r = t.GetComponent<Renderer>();
            string rendInfo = r != null ? $" [Renderer: {r.GetType().Name}, Materials: {r.sharedMaterials.Length}]" : "";
            MeshFilter mf = t.GetComponent<MeshFilter>();
            string meshInfo = mf != null && mf.sharedMesh != null ? $" [Mesh: {mf.sharedMesh.vertexCount} verts, bounds: {mf.sharedMesh.bounds.size}]" : "";
            SkinnedMeshRenderer smr = t.GetComponent<SkinnedMeshRenderer>();
            string smrInfo = smr != null && smr.sharedMesh != null ? $" [SMR: {smr.sharedMesh.vertexCount} verts, bounds: {smr.sharedMesh.bounds.size}, bones: {smr.bones.Length}]" : "";

            Debug.Log($"{indent}- {t.name}{rendInfo}{meshInfo}{smrInfo}");

            for (int i = 0; i < t.childCount; i++)
            {
                PrintHierarchy(t.GetChild(i), indent + "  ");
            }
        }
    }
}
#endif
