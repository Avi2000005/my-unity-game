using UnityEngine;

namespace Echoes.Painterly.Level2
{
    /// <summary>
    /// ForestObstacleColliders - Ensures all forest environment props (trees, boulders, bushes, rocks)
    /// possess active, solid, physical colliders so that Ari and enemies cannot bypass or clip through them.
    /// Runs automatically upon scene load.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class ForestObstacleColliders : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInit()
        {
            // Only execute in Level 2 / forest scenes
            var env = GameObject.Find("--- ENVIRONMENT ---");
            if (env != null)
            {
                if (env.GetComponent<ForestObstacleColliders>() == null)
                {
                    env.AddComponent<ForestObstacleColliders>();
                }
            }
        }

        private void Awake()
        {
            EnsureAllObstacleColliders();
        }

        public void EnsureAllObstacleColliders()
        {
            int bushesCount = 0;
            int rocksCount = 0;
            int treesCount = 0;

            // 1. Bushes
            var allRenderers = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);
            foreach (var mr in allRenderers)
            {
                if (mr == null) continue;
                GameObject go = mr.gameObject;
                string n = go.name;

                // Bushes
                if (n.Contains("Bush_Common"))
                {
                    Collider col = go.GetComponent<Collider>();
                    if (col == null)
                    {
                        var sc = go.AddComponent<SphereCollider>();
                        float scale = go.transform.lossyScale.x;
                        sc.center = new Vector3(0f, 0.5f, 0f);
                        sc.radius = Mathf.Max(0.5f, 0.65f * scale);
                        sc.isTrigger = false;
                        bushesCount++;
                    }
                }
                // Rocks & Boulders
                else if (n.Contains("Rock_Medium") || n.Contains("RockPath_Round"))
                {
                    Collider col = go.GetComponent<Collider>();
                    if (col == null)
                    {
                        var sc = go.AddComponent<SphereCollider>();
                        float scale = go.transform.lossyScale.x;
                        sc.center = new Vector3(0f, 0.4f, 0f);
                        sc.radius = Mathf.Max(0.5f, 0.7f * scale);
                        sc.isTrigger = false;
                        rocksCount++;
                    }
                }
                // Trees
                else if (n.Contains("Pine_") || n.Contains("CommonTree_"))
                {
                    Collider col = go.GetComponent<Collider>();
                    if (col == null)
                    {
                        var cap = go.AddComponent<CapsuleCollider>();
                        float scale = go.transform.lossyScale.x;
                        cap.direction = 1; // Y-axis
                        cap.center = new Vector3(0f, 4.0f, 0f);
                        cap.radius = Mathf.Max(0.45f, 0.55f * scale);
                        cap.height = 8.0f;
                        cap.isTrigger = false;
                        treesCount++;
                    }
                    else if (col.isTrigger)
                    {
                        col.isTrigger = false;
                    }
                }
            }

            Debug.Log($"[ForestObstacleColliders] Active: verified colliders on {bushesCount} bushes, {rocksCount} rocks, {treesCount} trees.");
        }
    }
}
