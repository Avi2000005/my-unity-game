#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using Echoes.Painterly.Level2;
using Echoes.Painterly.Level3;

namespace Echoes.Painterly.EditorTools
{
    [InitializeOnLoad]
    public static class CreateVoidBrutPrefabTool
    {
        private const string FlagFile = "Temp/create_void_brut.flag";

        static CreateVoidBrutPrefabTool()
        {
            EditorApplication.delayCall += CheckFlag;
            EditorApplication.update += CheckFlag;
        }

        private static void CheckFlag()
        {
            if (File.Exists(FlagFile))
            {
                try { File.Delete(FlagFile); } catch { }
                CreatePrefab();
            }
        }

        [MenuItem("Echoes/Level 3/Create VoidBrut Prefab")]
        public static void CreatePrefab()
        {
            Debug.Log("[Echoes] Building VoidBrut prefab, rig, animations, and textures...");

            string brutFolder = "Assets/Art/Level3/Enemies/VoidBrut";
            string texFolder = brutFolder + "/Textures";
            string baseColorPath = texFolder + "/VoidBrut_BaseColor.png";
            string normalPath = texFolder + "/VoidBrut_Normal.png";

            // 1. Ensure Textures and TextureImporters
            AssetDatabase.Refresh();

            TextureImporter normImporter = AssetImporter.GetAtPath(normalPath) as TextureImporter;
            if (normImporter != null)
            {
                if (normImporter.textureType != TextureImporterType.NormalMap)
                {
                    normImporter.textureType = TextureImporterType.NormalMap;
                    normImporter.sRGBTexture = false;
                    normImporter.maxTextureSize = 2048;
                    normImporter.SaveAndReimport();
                }
            }

            TextureImporter baseImporter = AssetImporter.GetAtPath(baseColorPath) as TextureImporter;
            if (baseImporter != null)
            {
                if (baseImporter.textureType != TextureImporterType.Default || !baseImporter.sRGBTexture)
                {
                    baseImporter.textureType = TextureImporterType.Default;
                    baseImporter.sRGBTexture = true;
                    baseImporter.maxTextureSize = 4096;
                    baseImporter.SaveAndReimport();
                }
            }

            // Copy textures to Resources so runtime fallback can always load them
            string resTexBase = "Assets/Resources/VoidBrut_BaseColor.png";
            string resTexNorm = "Assets/Resources/VoidBrut_Normal.png";
            if (!File.Exists(resTexBase) && File.Exists(baseColorPath))
            {
                File.Copy(baseColorPath, resTexBase, true);
                AssetDatabase.Refresh();
            }
            if (!File.Exists(resTexNorm) && File.Exists(normalPath))
            {
                File.Copy(normalPath, resTexNorm, true);
                AssetDatabase.Refresh();
            }

            Texture2D baseTex = AssetDatabase.LoadAssetAtPath<Texture2D>(baseColorPath);
            Texture2D normTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);

            // 2. Ensure Material
            string matPath = "Assets/Painterly/Materials/VoidBrut_Mat.mat";
            Material brutMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (brutMat == null)
            {
                Shader shader = Shader.Find("Echoes/PainterlyLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                brutMat = new Material(shader);
                brutMat.name = "VoidBrut_Mat";
                AssetDatabase.CreateAsset(brutMat, matPath);
            }

            if (baseTex != null)
            {
                if (brutMat.HasProperty("_BaseMap")) brutMat.SetTexture("_BaseMap", baseTex);
                if (brutMat.HasProperty("_MainTex")) brutMat.SetTexture("_MainTex", baseTex);
            }
            if (normTex != null)
            {
                if (brutMat.HasProperty("_BumpMap")) brutMat.SetTexture("_BumpMap", normTex);
                brutMat.EnableKeyword("_NORMALMAP");
            }
            if (brutMat.HasProperty("_ColorRestore")) brutMat.SetFloat("_ColorRestore", 1.0f);
            if (brutMat.HasProperty("_RestoreBoost")) brutMat.SetFloat("_RestoreBoost", 1.0f);
            if (brutMat.HasProperty("_BaseColor")) brutMat.SetColor("_BaseColor", Color.white);
            if (brutMat.HasProperty("_Smoothness")) brutMat.SetFloat("_Smoothness", 0.35f);
            if (brutMat.HasProperty("_Metallic")) brutMat.SetFloat("_Metallic", 0.05f);

            EditorUtility.SetDirty(brutMat);
            AssetDatabase.SaveAssets();

            // Also save a copy into Resources
            string resMatPath = "Assets/Resources/VoidBrut_Mat.mat";
            AssetDatabase.CopyAsset(matPath, resMatPath);
            AssetDatabase.SaveAssets();

            // 3. Configure Animation FBXs with Humanoid rig & loop settings
            ConfigureClip(brutFolder + "/void_brut_walking.fbx", "VoidBrut_Walk", true);
            ConfigureClip(brutFolder + "/void_brut_standing_360_attack.fbx", "VoidBrut_Attack360", false);
            ConfigureClip(brutFolder + "/void_brut_standing_magic_attack.fbx", "VoidBrut_MagicAttack", false);
            ConfigureClip(brutFolder + "/void_brut_death.fbx", "VoidBrut_Death", false);

            AnimationClip walkClip = LoadAnimationClip(brutFolder + "/void_brut_walking.fbx");
            AnimationClip attack360Clip = LoadAnimationClip(brutFolder + "/void_brut_standing_360_attack.fbx");
            AnimationClip magicAttackClip = LoadAnimationClip(brutFolder + "/void_brut_standing_magic_attack.fbx");
            AnimationClip deathClip = LoadAnimationClip(brutFolder + "/void_brut_death.fbx");

            // 4. Create Animator Controller
            string animCtrlPath = "Assets/Resources/VoidBrutController.controller";
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(animCtrlPath);

            ctrl.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("Attack360", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("MagicAttack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("Die", AnimatorControllerParameterType.Trigger);

            var rootSm = ctrl.layers[0].stateMachine;

            // Walk State (Default)
            var walkState = rootSm.AddState("Walk");
            walkState.motion = walkClip;
            rootSm.defaultState = walkState;

            // Attack 360 State
            var attack360State = rootSm.AddState("Attack360");
            attack360State.motion = attack360Clip;

            // Magic Attack (Rock throw) State
            var magicState = rootSm.AddState("MagicAttack");
            magicState.motion = magicAttackClip;

            // Death State
            var deathState = rootSm.AddState("Death");
            deathState.motion = deathClip;

            // Transitions from AnyState
            var toAttack360 = rootSm.AddAnyStateTransition(attack360State);
            toAttack360.AddCondition(AnimatorConditionMode.If, 0, "Attack360");
            toAttack360.duration = 0.15f;
            toAttack360.canTransitionToSelf = false;

            var fromAttack360 = attack360State.AddTransition(walkState);
            fromAttack360.hasExitTime = true;
            fromAttack360.exitTime = 0.90f;
            fromAttack360.duration = 0.2f;

            var toMagic = rootSm.AddAnyStateTransition(magicState);
            toMagic.AddCondition(AnimatorConditionMode.If, 0, "MagicAttack");
            toMagic.duration = 0.15f;
            toMagic.canTransitionToSelf = false;

            var fromMagic = magicState.AddTransition(walkState);
            fromMagic.hasExitTime = true;
            fromMagic.exitTime = 0.90f;
            fromMagic.duration = 0.2f;

            var toDeath = rootSm.AddAnyStateTransition(deathState);
            toDeath.AddCondition(AnimatorConditionMode.If, 0, "Die");
            toDeath.duration = 0.1f;
            toDeath.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();

            // 5. Build Prefab
            // Use void_brut_walking.fbx as the visual model because it has the exact Mixamo-rigged mesh matching all animations
            string charFbxPath = brutFolder + "/void_brut_walking.fbx";
            GameObject charFbx = AssetDatabase.LoadAssetAtPath<GameObject>(charFbxPath);
            Avatar avatar = LoadAvatar(charFbxPath);

            GameObject root = new GameObject("VoidBrut");

            GameObject visual;
            if (charFbx != null)
            {
                visual = Object.Instantiate(charFbx, root.transform);
                visual.name = "Visual";
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                // Hulk Size: 3 times the size of Ari!
                visual.transform.localScale = new Vector3(3.0f, 3.0f, 3.0f);

                // Apply material to all meshes
                foreach (var r in visual.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = brutMat;
                }
            }
            else
            {
                visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                visual.name = "Visual";
                visual.transform.SetParent(root.transform, false);
                visual.transform.localScale = new Vector3(3.0f, 3.0f, 3.0f);
                visual.GetComponent<Renderer>().sharedMaterial = brutMat;
            }

            // Character Collider matching 3x Hulk size
            CapsuleCollider col = root.AddComponent<CapsuleCollider>();
            col.center = new Vector3(0f, 3.0f, 0f);
            col.radius = 1.8f;
            col.height = 6.0f;

            // Health System (50 HP = exactly 5 hits from Ari)
            HealthSystem hp = root.AddComponent<HealthSystem>();
            hp.SetMaxHealth(50);

            // Void Brut AI
            VoidBrutAI ai = root.AddComponent<VoidBrutAI>();

            // Setup Animator
            Animator anim = visual.GetComponent<Animator>();
            if (anim == null) anim = root.AddComponent<Animator>();
            if (avatar != null) anim.avatar = avatar;
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;

            string prefabPath = "Assets/Resources/VoidBrut.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);

            string artPrefabPath = brutFolder + "/VoidBrut.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, artPrefabPath);

            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            Debug.Log("[Echoes] VoidBrut 3x Hulk Prefab and Humanoid Animator successfully built!");
        }

        private static void ConfigureClip(string fbxPath, string clipName, bool loop)
        {
            ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (importer == null) return;

            bool dirty = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                dirty = true;
            }

            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips == null || clips.Length == 0)
            {
                clips = new ModelImporterClipAnimation[1];
                clips[0] = new ModelImporterClipAnimation();
                clips[0].takeName = "mixamo.com";
                dirty = true;
            }

            if (clips[0].name != clipName || clips[0].loopTime != loop)
            {
                clips[0].name = clipName;
                clips[0].loopTime = loop;
                clips[0].loopPose = loop;
                importer.clipAnimations = clips;
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
        }

        private static Avatar LoadAvatar(string fbxPath)
        {
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (var asset in allAssets)
            {
                if (asset is Avatar av) return av;
            }
            return null;
        }

        private static AnimationClip LoadAnimationClip(string fbxPath)
        {
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            foreach (var asset in allAssets)
            {
                if (asset is AnimationClip clip && !clip.name.StartsWith("__preview__"))
                {
                    return clip;
                }
            }
            return null;
        }
    }
}
#endif
