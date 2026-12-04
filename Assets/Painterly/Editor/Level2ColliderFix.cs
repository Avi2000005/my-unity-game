using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.Editor
{
    public static class Level2ColliderFix
    {
        [MenuItem("Echoes/Level 2/Fix Fragment Colliders & Save")]
        public static void FixLevel2Colliders()
        {
            string l2Path = "Assets/Scenes/Level2.unity";
            Scene scene = EditorSceneManager.OpenScene(l2Path, OpenSceneMode.Single);

            int fixedCount = 0;
            var pickups = Object.FindObjectsByType<FragmentPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var fp in pickups)
            {
                var sc = fp.GetComponent<SphereCollider>();
                if (sc == null)
                {
                    sc = fp.gameObject.AddComponent<SphereCollider>();
                    sc.isTrigger = true;
                    sc.radius = 3.2f;
                    fixedCount++;
                    EditorUtility.SetDirty(fp.gameObject);
                }
            }

            Debug.Log($"[Level2ColliderFix] Checked {pickups.Length} FragmentPickups, added SphereCollider to {fixedCount} objects.");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Level2ColliderFix] Saved Level2.unity successfully!");
        }
    }
}
