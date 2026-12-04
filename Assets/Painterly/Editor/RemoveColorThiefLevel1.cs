using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class RemoveColorThiefLevel1
    {
        private const string ReportPath = "Temp/remove_colorthief.txt";
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        static RemoveColorThiefLevel1()
        {
            EditorApplication.delayCall += ExecuteRemove;
        }

        [MenuItem("Tools/Echoes/Remove Color Thief From Level 1", priority = 66)]
        public static void ExecuteRemove()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            var sb = new StringBuilder();
            sb.AppendLine("[Echoes] Removing Color Thief from Level 1");
            sb.AppendLine($"Time: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");

            Scene activeScene = SceneManager.GetActiveScene();
            bool openedDifferent = false;

            if (activeScene.path != ScenePath)
            {
                if (File.Exists(ScenePath))
                {
                    activeScene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                    openedDifferent = true;
                    sb.AppendLine($"Opened scene: {ScenePath}");
                }
                else
                {
                    sb.AppendLine($"ERROR: {ScenePath} does not exist.");
                    Finish(sb);
                    return;
                }
            }

            int removedCount = 0;
            var roots = activeScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null)
                {
                    removedCount += RemoveThiefRecursive(roots[i].transform, sb);
                }
            }

            sb.AppendLine($"Total Color Thief objects removed: {removedCount}");

            if (removedCount > 0 || openedDifferent)
            {
                EditorSceneManager.MarkSceneDirty(activeScene);
                bool saved = EditorSceneManager.SaveScene(activeScene);
                sb.AppendLine($"Scene dirty marked and saved: {saved}");
                Debug.Log($"[Echoes] Successfully removed {removedCount} ColorThief instance(s) from Level 1 ({ScenePath}) and saved scene!");
            }
            else
            {
                sb.AppendLine("No ColorThief instances were present in Level 1.");
            }

            Finish(sb);
        }

        private static int RemoveThiefRecursive(Transform t, StringBuilder sb)
        {
            if (t == null) return 0;
            int count = 0;

            string name = t.name.ToLowerInvariant();
            if (name.Contains("colorthief") || name.Contains("colourthief") || name.Contains("color_thief") || name.Contains("colour_thief"))
            {
                sb.AppendLine($"  Destroying ColorThief GameObject: '{t.name}' at path '{GetHierarchyPath(t)}' (position: {t.position:F2})");
                Object.DestroyImmediate(t.gameObject);
                return 1;
            }

            // Iterate backwards when deleting children
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                count += RemoveThiefRecursive(t.GetChild(i), sb);
            }

            return count;
        }

        private static string GetHierarchyPath(Transform t)
        {
            if (t.parent == null) return t.name;
            return GetHierarchyPath(t.parent) + "/" + t.name;
        }

        private static void Finish(StringBuilder sb)
        {
            try
            {
                string fullPath = Path.Combine(Directory.GetCurrentDirectory(), ReportPath);
                string dir = Path.GetDirectoryName(fullPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                File.WriteAllText(fullPath, sb.ToString());
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[Echoes] Failed to write report: {ex.Message}");
            }
        }
    }
}
