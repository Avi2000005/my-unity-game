using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Echoes.Painterly.EditorTools
{
        public static class Level2ResetTool
    {
        private const string ResetFlag = "Temp/reset_level2.flag";

        static Level2ResetTool()
        {
            EditorApplication.delayCall += CheckReset;
        }

        private static void CheckReset()
        {
            if (File.Exists(ResetFlag))
            {
                try { File.Delete(ResetFlag); } catch {}
                ResetLevel2Scene();
            }
        }

        [MenuItem("Tools/Echoes/Reset Level 2 to Clean Slate", priority = 1)]
        [MenuItem("Echoes/Reset Level 2 to Clean Slate", priority = 1)]
        public static void ResetLevel2Scene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;

            Debug.Log("[Echoes] Resetting Level 2 scene to clean slate...");

            Scene newScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");

            bool ok = EditorSceneManager.SaveScene(newScene, "Assets/Scenes/Level2.unity");
            Debug.Log($"[Echoes] Clean Level2 scene saved successfully: {ok}");

            AssetDatabase.Refresh();
        }
    }
}
