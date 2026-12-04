using System.Text;
using UnityEngine;

namespace Echoes.Painterly.EditorTools
{
    public static class InspectPlayMono
    {
        public static void Run()
        {
            var mono = GameObject.Find("Mono");
            if (mono == null)
            {
                Debug.LogError("Mono not found in play mode!");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"Playmode Mono: name={mono.name}, pos={mono.transform.position}, scale={mono.transform.localScale}, euler={mono.transform.eulerAngles}");
            var rends = mono.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rends)
            {
                sb.AppendLine($"  Renderer: {r.name}, enabled={r.enabled}, bounds={r.bounds}, mat={r.sharedMaterial?.name}");
                if (r is SkinnedMeshRenderer smr)
                {
                    sb.AppendLine($"    SMR rootBone={smr.rootBone?.name}, bonesCount={smr.bones?.Length}");
                }
            }
            var mc = mono.GetComponent<MonoCompanion>();
            if (mc != null)
            {
                sb.AppendLine($"  MonoCompanion: isAwake={mc.IsAwake}, isFollowing={mc.IsFollowing}, wakeDialogueActive={MonoCompanion.WakeDialogueActive}");
            }
            Debug.Log(sb.ToString());
        }
    }
}
