// MonoQuickFix.cs - Editor tool to fix Mono visibility in Level 1
// Menu: Echoes -> Fix Mono In Level 1
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class MonoQuickFix
    {
        const string MonoModel = "Assets/Art/L1/Mono.fbx";
        const string MonoController = "Assets/Art/L1/Mono.controller";
        const string MonoMatPath = "Assets/Painterly/Materials/Cast_Mono.mat";

        static MonoQuickFix()
        {
            EditorApplication.delayCall += Run;
        }

        [MenuItem("Echoes/Fix Mono In Level 1", priority = 10)]
        public static void Run()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (scene.name != "SampleScene") return;

            // Find Mono GameObject even if inactive/disabled
            GameObject monoGo = null;
            var monoComp = Object.FindAnyObjectByType<MonoCompanion>(FindObjectsInactive.Include);
            if (monoComp != null)
            {
                monoGo = monoComp.gameObject;
            }
            else
            {
                var allGos = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include);
                foreach (var g in allGos)
                {
                    if (g.name.Equals("Mono", System.StringComparison.OrdinalIgnoreCase))
                    {
                        monoGo = g;
                        break;
                    }
                }
            }

            // If not found, instantiate from Mono.fbx
            if (monoGo == null)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MonoModel);
                if (prefab == null)
                {
                    Debug.LogError("[Echoes] Missing Mono.fbx at: " + MonoModel);
                    return;
                }
                var castGo = GameObject.Find("L1_Cast");
                if (castGo == null) castGo = new GameObject("L1_Cast");
                monoGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, castGo.transform);
                monoGo.name = "Mono";
            }

            // Unpack prefab completely so scene overrides don't revert
            if (PrefabUtility.IsPartOfPrefabInstance(monoGo))
            {
                PrefabUtility.UnpackPrefabInstance(monoGo, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            }

            // Ensure Mono is inactive at start (wakes only when Ari paints the broken tree)
            monoGo.SetActive(false);

            // Strip ColorRestoreTarget so Mono is NEVER forced to greyscale/black
            var crts = monoGo.GetComponents<ColorRestoreTarget>();
            foreach (var c in crts) Object.DestroyImmediate(c);

            // Reset any wild bone rotations
            monoGo.transform.rotation = Quaternion.identity;
            foreach (Transform child in monoGo.GetComponentsInChildren<Transform>(true))
            {
                if (child == monoGo.transform) continue;
                Vector3 e = child.localEulerAngles;
                float ax = e.x > 180f ? e.x - 360f : e.x;
                float az = e.z > 180f ? e.z - 360f : e.z;
                if (Mathf.Abs(ax) > 45f || Mathf.Abs(az) > 45f)
                    child.localRotation = Quaternion.identity;
            }

            // Sizing: exactly 0.75m scale (~1.2m tall, Ari's chest height)
            monoGo.transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);

            // Assign vibrant Cast_Mono material and clear property blocks
            var monoMat = AssetDatabase.LoadAssetAtPath<Material>(MonoMatPath);
            var rends = monoGo.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                r.enabled = true;
                r.SetPropertyBlock(null);
                if (monoMat != null) r.sharedMaterial = monoMat;
            }

            // Ensure Animator has Mono.controller
            var anim = monoGo.GetComponentInChildren<Animator>();
            if (anim == null) anim = monoGo.AddComponent<Animator>();
            var animCtl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MonoController);
            if (animCtl != null) anim.runtimeAnimatorController = animCtl;
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Ensure MonoCompanion component
            if (monoComp == null) monoComp = monoGo.GetComponent<MonoCompanion>() ?? monoGo.AddComponent<MonoCompanion>();

            // Wire Ari reference
            var ariGo = GameObject.Find("Ari");
            if (ariGo != null)
            {
                var soM = new SerializedObject(monoComp);
                var ariP = soM.FindProperty("ari");
                if (ariP != null) { ariP.objectReferenceValue = ariGo.transform; soM.ApplyModifiedProperties(); }
            }

            // Position beside Sleeping Tree, directly on the cobblestone ground in plain view of Ari
            var tree = Object.FindAnyObjectByType<SleepingTree>(FindObjectsInactive.Include);
            Vector3 targetSpawn = new Vector3(7.6f, 0.05f, 6.2f);

            monoGo.transform.position = targetSpawn;

            // Face towards Ari's spawn position
            Vector3 faceDir = (ariGo != null) ? (ariGo.transform.position - targetSpawn) : Vector3.back;
            faceDir.y = 0f;
            if (faceDir.sqrMagnitude > 0.01f)
            {
                monoGo.transform.rotation = Quaternion.LookRotation(faceDir.normalized, Vector3.up);
            }

            // Wire SleepingTree -> MonoCompanion reference
            if (tree != null)
            {
                var soT = new SerializedObject(tree);
                var mp = soT.FindProperty("mono");
                if (mp != null) { mp.objectReferenceValue = monoComp; soT.ApplyModifiedProperties(); }
            }

            monoGo.SetActive(false);
            Physics.SyncTransforms();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Echoes] SUCCESS: Mono fixed and activated in Level 1 at {targetSpawn:F2}! Scale={monoGo.transform.localScale}, Material=Cast_Mono, Active={monoGo.activeSelf}");
        }
    }
}
