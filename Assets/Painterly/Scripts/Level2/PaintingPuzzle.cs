using UnityEngine;

namespace Echoes.Painterly.Level2
{
    [AddComponentMenu("Echoes/Level 2/Painting Puzzle")]
    public class PaintingPuzzle : MonoBehaviour
    {
        [SerializeField] private Transform socket1;
        [SerializeField] private Transform socket2;
        [SerializeField] private LivingPainting livingPainting;
        [SerializeField] private FragmentPickup fragment3Prefab;
        [SerializeField] private float interactDistance = 3.0f;

        public bool Socket1Filled { get; private set; }
        public bool Socket2Filled { get; private set; }
        public bool IsPuzzleCompleted => Socket1Filled && Socket2Filled;

        public static event System.Action OnPuzzleSolved;

        private Transform _player;
        private bool _dialogueTriggered;

        private void Start()
        {
            GameObject ari = GameObject.Find("Ari");
            if (ari != null) _player = ari.transform;

            if (livingPainting == null) livingPainting = GetComponentInChildren<LivingPainting>();
        }

        private void Update()
        {
            if (IsPuzzleCompleted) return;

            if (_player != null && Vector3.Distance(transform.position, _player.position) <= interactDistance)
            {
                bool pressed = false;
                if (UnityEngine.InputSystem.Keyboard.current != null && (UnityEngine.InputSystem.Keyboard.current.eKey.wasPressedThisFrame || UnityEngine.InputSystem.Keyboard.current.fKey.wasPressedThisFrame))
                {
                    pressed = true;
                }
                if (UnityEngine.InputSystem.Gamepad.current != null && UnityEngine.InputSystem.Gamepad.current.buttonSouth.wasPressedThisFrame)
                {
                    pressed = true;
                }

                if (pressed)
                {
                    TryPlaceFragments();
                }
            }
        }

        public void TryPlaceFragments()
        {
            int collected = FragmentPickup.FragmentsCollected;

            if (collected < 1)
            {
                DialogueUIL2.ShowDialogueDirect("Mono", "We need to find the painting fragments in the forest first!");
                return;
            }

            if (!Socket1Filled && collected >= 1)
            {
                Socket1Filled = true;
                SpawnSocketVisual(socket1);
                DialogueUIL2.ShowDialogueDirect("Mono", "Fragment 1 restored into the socket! Place the next one!");
            }

            if (!Socket2Filled && collected >= 2)
            {
                Socket2Filled = true;
                SpawnSocketVisual(socket2);
                DialogueUIL2.ShowDialogueDirect("Mono", "Both fragments are placed! The painting is awakening!");
            }

            if (Socket1Filled && Socket2Filled)
            {
                SolvePuzzle();
            }
        }

        private void SpawnSocketVisual(Transform socket)
        {
            if (socket == null) return;
            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            gem.transform.SetParent(socket, false);
            gem.transform.localScale = Vector3.one * 0.35f;
            Collider c = gem.GetComponent<Collider>();
            if (c != null) Destroy(c);

            Renderer r = gem.GetComponent<Renderer>();
            if (r != null)
            {
                Shader s = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (s != null)
                {
                    Material m = new Material(s);
                    m.color = new Color(0.2f, 0.9f, 1f);
                    r.material = m;
                }
            }
        }

        private void SolvePuzzle()
        {
            if (livingPainting != null)
            {
                livingPainting.RevealColorAndComeAlive();
            }

            // Old Gardener Dialogue
            DialogueUIL2.ShowDialogueSequence(new DialogueUIL2.DialogueLine[]
            {
                new DialogueUIL2.DialogueLine("The Old Gardener", "Nature never dies, Ari. You only have to remind it of a color."),
                new DialogueUIL2.DialogueLine("The Old Gardener", "In the heart of the jungle stands a great Mango Tree. Fix the last fragment into its roots, and only then will the green return.")
            }, onComplete: () =>
            {
                // Reveal Fragment 3
                if (fragment3Prefab != null)
                {
                    fragment3Prefab.gameObject.SetActive(true);
                }
                CheckpointManagerL2.SetCheckpoint(3);
                OnPuzzleSolved?.Invoke();
            });
        }
    }
}
