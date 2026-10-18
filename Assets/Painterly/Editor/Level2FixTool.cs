using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Echoes.Painterly.Level2;

namespace Echoes.Painterly.EditorTools
{
    /// <summary>
    /// Beat-by-beat Level 2 fix tool.
    /// Run from Tools > Echoes > Fix Level 2 (All Beats).
    /// </summary>
    public static class Level2FixTool
    {
        [MenuItem("Tools/Echoes/Fix Level 2 (All Beats)", priority = 5)]
        public static void FixAll()
        {
            var sb = new StringBuilder();
            sb.AppendLine("[L2Fix] Starting complete Level 2 repair...");

            Beat1_ReimportFBXAssets(sb);
            Beat2_FixMaterials(sb);
            Beat3_FixScene(sb);

            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog(
                "Level 2 Fix Complete",
                sb.ToString().Replace("\n", "\n"),
                "OK"
            );
        }

        // ======================================================================
        // BEAT 1 – Re-import FBX assets with correct scale & materials
        // ======================================================================
        [MenuItem("Tools/Echoes/Beat 1 - Reimport FBX Assets", priority = 11)]
        public static void Beat1_ReimportFBXAssets(StringBuilder sb = null)
        {
            bool ownLog = sb == null;
            if (sb == null) sb = new StringBuilder();

            string[] fbxPaths = new string[]
            {
                "Assets/Art/Level2/Environment/Forest/forest_map.fbx",
                "Assets/Art/Level2/Enemies/smudge_bats.fbx",
                "Assets/Art/L1/InkCrawler.fbx",
                "Assets/Art/L1/Mono.fbx",
                "Assets/Art/L1/Mono_Idle.fbx",
                "Assets/Art/L1/Mono_Walk.fbx",
                "Assets/Art/L1/Mono_Talk.fbx",
            };

            foreach (var path in fbxPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null) { sb.AppendLine($"  SKIP (not found): {path}"); continue; }

                bool changed = false;

                // Fix material mode
                if (importer.materialImportMode != ModelImporterMaterialImportMode.ImportStandard)
                {
                    importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                    changed = true;
                }

                // Fix scale for forest (centimeter FBX -> meters needs 0.01)
                if (path.Contains("forest_map"))
                {
                    // Unity globalScale 1 means 1 unit = 1 unit. But the FBX may be in cm.
                    // Check if globalScale is still tiny: force 1.0 and rely on scene instance scale
                    if (importer.globalScale < 0.5f || importer.globalScale > 150f)
                    {
                        importer.globalScale = 1f;
                        changed = true;
                    }
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    sb.AppendLine($"  Reimported: {path}");
                }
                else
                {
                    sb.AppendLine($"  OK (no changes): {path}");
                }
            }

            if (ownLog) Debug.Log(sb.ToString());
        }

        // ======================================================================
        // BEAT 2 – Create / fix all materials used in Level 2
        // ======================================================================
        [MenuItem("Tools/Echoes/Beat 2 - Fix Materials", priority = 12)]
        public static void Beat2_FixMaterials(StringBuilder sb = null)
        {
            bool ownLog = sb == null;
            if (sb == null) sb = new StringBuilder();

            Shader std = Shader.Find("Standard");
            Shader unlit = Shader.Find("Unlit/Color");
            Shader unlitTex = Shader.Find("Unlit/Texture");
            Shader particles = Shader.Find("Particles/Standard Unlit") ?? Shader.Find("Sprites/Default");

            // --- Forest Bark ---
            var forestBark = EnsureMaterial("Assets/Painterly/Materials/L2_ForestBark.mat", std, sb);
            var barkTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/forest_bark.png");
            if (barkTex != null && forestBark.mainTexture != barkTex) { forestBark.mainTexture = barkTex; EditorUtility.SetDirty(forestBark); }
            forestBark.color = Color.white;

            // --- Forest Leaves ---
            var forestLeaves = EnsureMaterial("Assets/Painterly/Materials/L2_ForestLeaves.mat", std, sb);
            var leavesTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/forest_leaves.png");
            if (leavesTex != null && forestLeaves.mainTexture != leavesTex) { forestLeaves.mainTexture = leavesTex; EditorUtility.SetDirty(forestLeaves); }
            // Make leaves use cutout for transparency
            forestLeaves.SetOverrideTag("RenderType", "TransparentCutout");
            if (forestLeaves.HasProperty("_Mode")) forestLeaves.SetFloat("_Mode", 1f); // Cutout
            if (forestLeaves.HasProperty("_Cutoff")) forestLeaves.SetFloat("_Cutoff", 0.3f);
            forestLeaves.color = new Color(0.4f, 0.65f, 0.35f);
            EditorUtility.SetDirty(forestLeaves);

            // --- Forest Ground ---
            var forestGround = EnsureMaterial("Assets/Painterly/Materials/L2_ForestGround.mat", std, sb);
            var groundTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Level2/Environment/Forest/textures/bca9eaed0a17233bdf19af2dec67c1e5.jpg");
            if (groundTex != null && forestGround.mainTexture != groundTex) { forestGround.mainTexture = groundTex; EditorUtility.SetDirty(forestGround); }

            // --- Snow Ground ---
            var snowGround = EnsureMaterial("Assets/Painterly/Materials/L2_SnowGround.mat", std, sb);
            snowGround.color = new Color(0.88f, 0.93f, 1f);
            EditorUtility.SetDirty(snowGround);

            // --- Snow Particle (FIXES PINK SQUARES) ---
            var snowParticle = EnsureMaterial("Assets/Painterly/Materials/L2_SnowParticle.mat", particles ?? unlit, sb);
            snowParticle.color = new Color(0.9f, 0.95f, 1f, 0.8f);
            EditorUtility.SetDirty(snowParticle);

            // --- Bat Body ---
            var batBody = EnsureMaterial("Assets/Painterly/Materials/L2_BatBody.mat", std, sb);
            batBody.color = new Color(0.08f, 0.1f, 0.2f);
            EditorUtility.SetDirty(batBody);

            // --- Ice Barrier ---
            var iceBarrier = EnsureMaterial("Assets/Painterly/Materials/L2_IceBarrier.mat", particles ?? unlit, sb);
            iceBarrier.color = new Color(0.5f, 0.8f, 1f, 0.4f);
            EditorUtility.SetDirty(iceBarrier);

            AssetDatabase.SaveAssets();
            sb.AppendLine("  [Beat2] All materials created/fixed.");

            if (ownLog) Debug.Log(sb.ToString());
        }

        // ======================================================================
        // BEAT 3 – Fix the running scene objects: forest scale, materials, Mono
        // ======================================================================
        [MenuItem("Tools/Echoes/Beat 3 - Fix Scene Objects", priority = 13)]
        public static void Beat3_FixScene(StringBuilder sb = null)
        {
            bool ownLog = sb == null;
            if (sb == null) sb = new StringBuilder();

            // Open Level2 scene if not already open
            var activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            bool isLevel2 = activeScene.name == "Level2";
            if (!isLevel2)
            {
                if (File.Exists("Assets/Scenes/Level2.unity"))
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/Level2.unity");
                    sb.AppendLine("  Opened Level2.unity");
                }
                else
                {
                    sb.AppendLine("  ERROR: Level2.unity not found! Run Tools > Echoes > Build Level 2 Scene first.");
                    if (ownLog) Debug.LogError(sb.ToString());
                    return;
                }
            }

            // --- Fix Forest Scale ---
            FixForestSections(sb);

            // --- Fix Materials on all renderers ---
            FixAllRenderers(sb);

            // --- Fix Mono Animator ---
            FixMonoAnimator(sb);

            // --- Fix Snow Particles material ---
            FixSnowParticles(sb);

            // --- Fix InkCrawler appearance ---
            FixInkCrawlers(sb);

            // --- Clear trees clipping easel/painting ---
            FixEaselClearingTrees(sb);

            // Mark dirty and save
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            sb.AppendLine("  [Beat3] Scene saved with all fixes.");

            if (ownLog) Debug.Log(sb.ToString());
        }

        // ------------------------------------------------------------------
        // Forest sections: re-position and scale correctly for 800m map
        // ------------------------------------------------------------------
        private static void FixForestSections(StringBuilder sb)
        {
            // Load forest FBX
            var forestFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Level2/Environment/Forest/forest_map.fbx");
            if (forestFbx == null)
            {
                sb.AppendLine("  WARN: forest_map.fbx not found in Assets");
                return;
            }

            // Destroy all old ForestSection objects
            var oldSections = GameObject.FindObjectsByType<GameObject>()
                .Where(g => g.name.StartsWith("ForestSection_"))
                .ToArray();
            foreach (var g in oldSections) UnityEngine.Object.DestroyImmediate(g);
            sb.AppendLine($"  Removed {oldSections.Length} old forest sections.");

            // Find or create Environment/Forest_Environment
            GameObject envRoot = GameObject.Find("Environment");
            if (envRoot == null) envRoot = new GameObject("Environment");

            GameObject forestRoot = GameObject.Find("Forest_Environment");
            if (forestRoot == null)
            {
                forestRoot = new GameObject("Forest_Environment");
                forestRoot.transform.SetParent(envRoot.transform);
            }

            // Load materials
            var matBark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_ForestBark.mat");
            var matLeaves = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_ForestLeaves.mat");
            var matGround = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_ForestGround.mat");

            // Place forest sections along the 800m path at LARGE scale
            // Forest is in cm -> scale 1 in meta. We scale them LARGE in scene.
            (Vector3 pos, float yRot, float scale)[] sections = new[]
            {
                (new Vector3(-40f,  0f,  80f),   15f, 8f),
                (new Vector3( 35f,  0f, 110f),  -20f, 8f),
                (new Vector3(-55f,  0f, 200f),   45f, 8f),
                (new Vector3( 50f,  0f, 240f),  -35f, 8f),
                (new Vector3(-35f,  0f, 320f),   60f, 8f),
                (new Vector3( 40f,  0f, 360f),  -10f, 8f),
                (new Vector3(-50f,  0f, 430f),   25f, 8f),
                (new Vector3( 45f,  0f, 490f),  -50f, 8f),
                (new Vector3(-40f,  0f, 550f),   70f, 8f),
                (new Vector3( 30f,  0f, 620f),  -25f, 8f),
                (new Vector3(-30f,  0f, 680f),   40f, 8f),
                (new Vector3( 20f,  0f, 760f),  -15f, 8f),
            };

            for (int i = 0; i < sections.Length; i++)
            {
                var (pos, yRot, scale) = sections[i];
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(forestFbx, forestRoot.transform);
                inst.name = $"ForestSection_{i + 1}";
                inst.transform.position = pos;
                inst.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
                inst.transform.localScale = Vector3.one * scale;

                // Assign materials by renderer name keywords
                foreach (var rend in inst.GetComponentsInChildren<Renderer>())
                {
                    string n = rend.name.ToLowerInvariant();
                    if (n.Contains("leaf") || n.Contains("leaves") || n.Contains("kron") || n.Contains("krona"))
                        rend.sharedMaterial = matLeaves;
                    else if (n.Contains("bark") || n.Contains("trunk") || n.Contains("wood") || n.Contains("kora") || n.Contains("drevo") || n.Contains("tree"))
                        rend.sharedMaterial = matBark;
                    else
                        rend.sharedMaterial = matGround ?? matBark;
                }
            }

            sb.AppendLine($"  Placed {sections.Length} forest sections at scale 8x (correct world size).");
        }

        // ------------------------------------------------------------------
        // Fix all scene renderers that have missing (pink) materials
        // ------------------------------------------------------------------
        private static void FixAllRenderers(StringBuilder sb)
        {
            var matBark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_ForestBark.mat");
            var matLeaves = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_ForestLeaves.mat");
            var matSnow = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_SnowGround.mat");
            var matBat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_BatBody.mat");
            var matMono = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_Mono.mat");
            var matInkCrawler = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_InkCrawler.mat");

            int fixed_count = 0;
            foreach (var rend in UnityEngine.Object.FindObjectsByType<Renderer>())
            {
                if (rend.sharedMaterial != null) continue; // already has material

                // Assign based on GameObject name chain
                string goName = rend.gameObject.name.ToLowerInvariant();
                string parentName = rend.transform.parent?.name.ToLowerInvariant() ?? "";

                if (parentName.Contains("mono") || goName.Contains("mono"))
                    rend.sharedMaterial = matMono;
                else if (parentName.Contains("ink") || goName.Contains("ink") || parentName.Contains("crawler"))
                    rend.sharedMaterial = matInkCrawler;
                else if (parentName.Contains("bat") || goName.Contains("bat") || parentName.Contains("smudge"))
                    rend.sharedMaterial = matBat;
                else if (goName.Contains("snow") || goName.Contains("ground") || goName.Contains("floor"))
                    rend.sharedMaterial = matSnow;
                else
                    rend.sharedMaterial = matBark;

                fixed_count++;
            }
            sb.AppendLine($"  Fixed {fixed_count} null-material renderers.");
        }

        // ------------------------------------------------------------------
        // Fix Mono Animator: ensure Animator is on the correct child and
        // the controller has the Speed parameter properly wired.
        // ------------------------------------------------------------------
        private static void FixMonoAnimator(StringBuilder sb)
        {
            var mono = GameObject.Find("Mono");
            if (mono == null) { sb.AppendLine("  WARN: Mono not found in scene."); return; }

            var monoCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/Mono.controller");
            if (monoCtrl == null) { sb.AppendLine("  WARN: Mono.controller not found."); return; }

            // The Animator should be on the Model child (where the SkinnedMeshRenderer is)
            Transform modelChild = mono.transform.Find("Model") ?? mono.transform.GetChild(0);
            Animator anim = mono.GetComponent<Animator>();
            if (anim == null && modelChild != null) anim = modelChild.GetComponent<Animator>();
            if (anim == null) anim = mono.AddComponent<Animator>();

            if (anim.runtimeAnimatorController != monoCtrl)
            {
                anim.runtimeAnimatorController = monoCtrl;
                EditorUtility.SetDirty(anim);
                sb.AppendLine("  Assigned Mono.controller to Mono Animator.");
            }
            else
            {
                sb.AppendLine("  Mono Animator already has correct controller.");
            }

            // Update MonoGuideL2 to look for the animator
            var guide = mono.GetComponent<MonoGuideL2>();
            if (guide != null)
            {
                sb.AppendLine("  MonoGuideL2 found on Mono - animator will be resolved at runtime.");
            }
        }

        // ------------------------------------------------------------------
        // Fix Snow Particle materials to eliminate pink squares
        // ------------------------------------------------------------------
        private static void FixSnowParticles(StringBuilder sb)
        {
            var snowMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/L2_SnowParticle.mat");
            if (snowMat == null)
            {
                sb.AppendLine("  WARN: L2_SnowParticle.mat not found.");
                return;
            }

            int count = 0;
            foreach (var pr in UnityEngine.Object.FindObjectsByType<ParticleSystemRenderer>())
            {
                if (pr.sharedMaterial == null || pr.sharedMaterial.name.Contains("Default-Particle"))
                {
                    pr.sharedMaterial = snowMat;
                    EditorUtility.SetDirty(pr);
                    count++;
                }
            }
            sb.AppendLine($"  Fixed {count} ParticleSystemRenderer materials (no more pink squares).");
        }

        // ------------------------------------------------------------------
        // Fix InkCrawler visuals
        // ------------------------------------------------------------------
        private static void FixInkCrawlers(StringBuilder sb)
        {
            var crawlerMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Painterly/Materials/Cast_InkCrawler.mat");
            if (crawlerMat == null) { sb.AppendLine("  WARN: Cast_InkCrawler.mat not found."); return; }

            var crawlerFbx = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/L1/InkCrawler.fbx");
            var crawlerCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Art/L1/InkCrawler.controller");

            int count = 0;
            foreach (var comp in UnityEngine.Object.FindObjectsByType<InkCrawlerL2AI>())
            {
                GameObject go = comp.gameObject;

                // Fix material on all children
                foreach (var rend in go.GetComponentsInChildren<Renderer>())
                {
                    if (rend.sharedMaterial == null)
                    {
                        rend.sharedMaterial = crawlerMat;
                        EditorUtility.SetDirty(rend);
                    }
                }

                // If there's no Model child (placeholder sphere/capsule), replace with FBX model
                Transform model = go.transform.Find("Model");
                if (model == null && crawlerFbx != null)
                {
                    var modelInst = (GameObject)PrefabUtility.InstantiatePrefab(crawlerFbx, go.transform);
                    modelInst.name = "Model";
                    modelInst.transform.localPosition = Vector3.zero;
                    modelInst.transform.localScale = Vector3.one;

                    // Assign material and animator
                    foreach (var r in modelInst.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = crawlerMat;

                    // Move animator to parent if needed
                    Animator existing = go.GetComponent<Animator>();
                    if (existing == null) existing = go.AddComponent<Animator>();
                    if (crawlerCtrl != null) existing.runtimeAnimatorController = crawlerCtrl;
                    EditorUtility.SetDirty(go);
                }

                // Ensure Animator on parent has controller
                var parentAnim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                if (crawlerCtrl != null && parentAnim.runtimeAnimatorController == null)
                {
                    parentAnim.runtimeAnimatorController = crawlerCtrl;
                    EditorUtility.SetDirty(parentAnim);
                }

                count++;
            }
            sb.AppendLine($"  Fixed {count} InkCrawler instances (model + material + animator).");
        }

        // ------------------------------------------------------------------
        // Painting Ruins Easel: clear trees and branches clipping through canvas
        // ------------------------------------------------------------------
        [MenuItem("Tools/Echoes/Beat 4 - Clear Easel Trees", priority = 14)]
        public static void Beat4_ClearEaselTrees()
        {
            var sb = new System.Text.StringBuilder();
            FixEaselClearingTrees(sb);
            Debug.Log(sb.ToString());
            EditorUtility.DisplayDialog("Clear Easel Trees", sb.ToString(), "OK");
        }

        public static void FixEaselClearingTrees(StringBuilder sb)
        {
            Vector3 easelPos = new Vector3(-22f, 0f, 42f);
            var easel = GameObject.Find("MasterPainting_Easel");
            if (easel != null) easelPos = easel.transform.position;

            var allTransforms = Object.FindObjectsByType<Transform>();
            int movedCount = 0;

            foreach (var t in allTransforms)
            {
                if (t == null || (easel != null && (t.gameObject == easel || t.IsChildOf(easel.transform)))) continue;
                string name = t.name;
                if (name.StartsWith("Pine_") || name.StartsWith("CommonTree_") || name.StartsWith("Rock_"))
                {
                    float d = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(easelPos.x, easelPos.z));
                    if (d < 5.8f)
                    {
                        Undo.RecordObject(t, "Move Tree Away From Easel");
                        if (name.Contains("Pine_4"))
                        {
                            t.position = new Vector3(-29.5f, t.position.y, 42.0f);
                        }
                        else if (name.Contains("Pine_5"))
                        {
                            t.position = new Vector3(-28.5f, t.position.y, 37.5f);
                        }
                        else
                        {
                            Vector2 dir = new Vector2(t.position.x - easelPos.x, t.position.z - easelPos.z);
                            if (dir.sqrMagnitude < 0.01f) dir = new Vector2(-1f, 0f);
                            dir.Normalize();
                            t.position = new Vector3(easelPos.x + dir.x * 7.5f, t.position.y, easelPos.z + dir.y * 7.5f);
                        }
                        movedCount++;
                        sb.AppendLine($"  Moved encroaching tree '{name}' away from painting easel (was {d:F2}m away).");
                    }
                }
            }

            if (movedCount > 0 && !Application.isPlaying)
            {
                var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
                sb.AppendLine($"  Saved scene with {movedCount} trees moved away from painting canvas.");
            }
            else if (movedCount == 0)
            {
                sb.AppendLine("  Painting ruins clearing is fully clear (>6m clearance around easel).");
            }
        }

        // ------------------------------------------------------------------
        // Helper: ensure a material asset exists at path, create if missing
        // ------------------------------------------------------------------
        private static Material EnsureMaterial(string path, Shader shader, StringBuilder sb)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
                sb.AppendLine($"  Created: {path}");
            }
            return mat;
        }
    }
}
