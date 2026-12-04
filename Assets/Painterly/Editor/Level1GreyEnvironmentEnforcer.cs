using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class Level1GreyEnvironmentEnforcer
    {
        static Level1GreyEnvironmentEnforcer()
        {
            EditorApplication.delayCall += EnforceGreyLevel1;
        }

        [MenuItem("Tools/Echoes/Enforce Grey Sky & Village in Level 1", priority = 45)]
        public static void EnforceGreyLevel1()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Scene active = SceneManager.GetActiveScene();
            if (active.path != "Assets/Scenes/SampleScene.unity") return;

            bool changed = false;

            // 1. Remove stray runtime objects
            string[] strays = { "GreenSplash", "RedPaintBall", "BrushMark", "BatShadowTelegraph" };
            foreach (var root in active.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (var stray in strays)
                {
                    if (root.name.StartsWith(stray))
                    {
                        Object.DestroyImmediate(root);
                        changed = true;
                        break;
                    }
                }
            }

            // 2. Set camera clear flags & grey sky color
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.42f, 0.44f, 0.46f, 1f);
                EditorUtility.SetDirty(cam);
                changed = true;
            }

            // 3. Make all materials in Level 1 have _ColorRestore = 0
            Material[] mats = Resources.FindObjectsOfTypeAll<Material>();
            foreach (var m in mats)
            {
                if (m != null && m.name != "Ari_Painterly")
                {
                    if (m.HasProperty("_ColorRestore") && m.GetFloat("_ColorRestore") != 0f)
                    {
                        m.SetFloat("_ColorRestore", 0f);
                        EditorUtility.SetDirty(m);
                        changed = true;
                    }
                }
            }

            // 4. Ensure ColorRestoreTarget on all village meshes with 0 restore
            GameObject village = GameObject.Find("Village_Grey");
            if (village != null)
            {
                var targets = village.GetComponentsInChildren<ColorRestoreTarget>(true);
                foreach (var t in targets)
                {
                    t.SetRestoreImmediate(0f);
                }
            }

            ColorRestoreTarget.SetSealed(true);
            ColorRestoreTarget.SetAllImmediate(0f);

            RenderSettings.ambientLight = new Color(0.40f, 0.42f, 0.44f, 1f);
            RenderSettings.fogColor = new Color(0.42f, 0.44f, 0.46f, 1f);

            if (changed)
            {
                EditorSceneManager.MarkSceneDirty(active);
                EditorSceneManager.SaveScene(active);
                AssetDatabase.SaveAssets();
                Debug.Log("[Echoes] Level 1 Grey Enforced: Sky set to Solid Grey, stray marks removed, materials set to grey.");
            }
        }
    }
}
