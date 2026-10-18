#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class CreateBatPrefabTool
    {
        private const string FlagFile = "Temp/create_bat.flag";

        static CreateBatPrefabTool()
        {
            EditorApplication.delayCall += CheckFlag;
        }

        private static void CheckFlag()
        {
            if (File.Exists(FlagFile))
            {
                try { File.Delete(FlagFile); } catch {}
                CreatePrefab();
            }
        }

        [MenuItem("Echoes/Level 2/Create SmudgeBat Prefab")]
        public static void CreatePrefab()
        {
            string prefabDir = "Assets/Resources";
            string prefabPath = "Assets/Resources/SmudgeBatL2.prefab";
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            // Ensure Bat Material with custom wing-flapping shader exists
            string matDir = "Assets/Painterly/Materials";
            string matPath = "Assets/Painterly/Materials/SmudgeBat_Mat.mat";
            Material batMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (batMat == null)
            {
                Shader shader = Shader.Find("Echoes/SmudgeBatShader") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                batMat = new Material(shader);
                batMat.name = "SmudgeBat_Mat";
                if (!Directory.Exists(matDir)) Directory.CreateDirectory(matDir);
                AssetDatabase.CreateAsset(batMat, matPath);
                AssetDatabase.SaveAssets();
            }

            // Load 3D FBX Model
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Level2/Enemies/smudge_bats.fbx");
            if (fbx == null)
            {
                fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Level2/Enemies/smu.fbx");
            }

            GameObject root = new GameObject("SmudgeBatL2");

            GameObject visual;
            if (fbx != null)
            {
                visual = Object.Instantiate(fbx, root.transform);
                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                // In smudge_bats.fbx: head is along -Z. Rotate 180 on Y so head faces +Z forward!
                visual.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                visual.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);

                if (batMat != null)
                {
                    foreach (var r in visual.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = batMat;
                    }
                }
            }
            else
            {
                // Procedural fallback visual
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = new Vector3(1.4f, 0.35f, 0.9f);
                if (batMat != null) visual.GetComponent<Renderer>().sharedMaterial = batMat;
            }

            // Combat Hitbox Collider
            SphereCollider col = root.AddComponent<SphereCollider>();
            col.center = Vector3.zero;
            col.radius = 0.85f;

            // Health System (20 HP = 2 hits of 10 damage from Ari's blue splash)
            HealthSystem hp = root.AddComponent<HealthSystem>();
            hp.SetMaxHealth(20);

            // Smudge Bat Animator
            SmudgeBatAnimator anim = root.AddComponent<SmudgeBatAnimator>();

            // Smudge Bat AI
            SmudgeBatAI ai = root.AddComponent<SmudgeBatAI>();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Echoes] Successfully built SmudgeBatL2 prefab at {prefabPath}");
        }
    }
}
#endif
