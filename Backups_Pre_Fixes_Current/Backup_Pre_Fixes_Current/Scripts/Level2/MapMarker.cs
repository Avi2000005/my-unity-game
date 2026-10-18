using System;
using UnityEngine;

namespace Echoes.Painterly.Level2
{
    public enum POIType
    {
        Ambush1,
        Ambush2,
        PaintingRuins,
        MangoTree,
        RestorationShrine
    }

    [AddComponentMenu("Echoes/Level 2/Map Marker")]
    public class MapMarker : MonoBehaviour
    {
        [Header("POI Identity")]
        public POIType poiType;
        public string poiName = "Point of Interest";
        [TextArea(2, 4)]
        public string description = "";
        public float discoveryRadius = 25f;

        [Header("Dynamic State")]
        public bool isDiscovered = false;
        public bool isCurrentObjective = false;

        public static event Action<MapMarker> OnPOIDiscovered;

        private Transform _player;

        private void Start()
        {
            FindPlayer();
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.RegisterMarker(this);
            }
        }

        private void OnEnable()
        {
            if (ObjectiveManager.Instance != null)
            {
                ObjectiveManager.Instance.RegisterMarker(this);
            }
        }

        private void FindPlayer()
        {
            if (_player == null)
            {
                GameObject ari = GameObject.Find("Ari");
                if (ari != null) _player = ari.transform;
            }
        }

        private void Update()
        {
            if (isDiscovered) return;

            if (_player == null)
            {
                FindPlayer();
                if (_player == null) return;
            }

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist <= discoveryRadius)
            {
                Discover();
            }
        }

        public void Discover()
        {
            if (isDiscovered) return;
            isDiscovered = true;
            OnPOIDiscovered?.Invoke(this);
            Debug.Log($"[Echoes] Discovered POI: {poiName} ({poiType})");
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = isCurrentObjective ? Color.yellow : (isDiscovered ? Color.green : new Color(0.2f, 0.7f, 1f));
            Gizmos.DrawWireSphere(transform.position, 1.5f);
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.15f);
            Gizmos.DrawWireSphere(transform.position, discoveryRadius);
        }
    }
}
