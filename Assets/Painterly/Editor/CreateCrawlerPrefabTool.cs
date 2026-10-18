#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class CreateCrawlerPrefabTool
    {
        private const string FlagFile = "Temp/create_crawler.flag";

        static CreateCrawlerPrefabTool()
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

        [MenuItem("Echoes/Level 2/Create InkCrawler Prefab")]
        public static void CreatePrefab()
        {
            string prefabDir = "Assets/Resources";
            string prefabPath = "Assets/Resources/InkCrawlerL2.prefab";
            if (!Directory.Exists(prefabDir))
            {
                Directory.CreateDirectory(prefabDir);
                AssetDatabase.Refresh();
            }

            // Load Level 1 FBX Model
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/InkCrawler.fbx");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_InkCrawler.mat");
            RuntimeAnimatorController animCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/InkCrawler.controller");

            GameObject root = new GameObject("InkCrawlerL2");

            GameObject visual;
            if (fbx != null)
            {
                visual = Object.Instantiate(fbx, root.transform);
                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one;

                if (mat != null)
                {
                    foreach (var r in visual.GetComponentsInChildren<Renderer>())
                    {
                        r.sharedMaterial = mat;
                    }
                }
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = new Vector3(0.9f, 0.55f, 1.1f);
            }

            // Character Collider
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 0.5f, 0f);
            col.radius = 0.5f;
            col.height = 1.0f;

            // Health
            HealthSystem hp = root.AddComponent<HealthSystem>();
            hp.SetMaxHealth(30);

            // AI
            InkCrawlerL2AI ai = root.AddComponent<InkCrawlerL2AI>();

            // Animator setup if available
            Animator anim = root.GetComponentInChildren<Animator>();
            if (anim != null && animCtrl != null)
            {
                anim.runtimeAnimatorController = animCtrl;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Echoes] Successfully built InkCrawlerL2 prefab at {prefabPath}");
        }
    }
}
#endif
