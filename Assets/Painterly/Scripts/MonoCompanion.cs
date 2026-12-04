using UnityEngine.InputSystem;
using Object = UnityEngine.Object;
using System.Collections.Generic;
using UnityEngine;

namespace Echoes.Painterly
{

    [RequireComponent(typeof(Animator))]
    public sealed class MonoCompanion : MonoBehaviour
    {
    	private static readonly int SpeedId = Animator.StringToHash("Speed");

    	private static readonly int TalkId = Animator.StringToHash("Talk");

    	private static readonly int AwakeId = Animator.StringToHash("Awake");

    	public static bool WakeDialogueActive { get; set; }
    	public static bool WakeDialogueCompleted { get; set; }

    	public static void ResetDialogueState()
    	{
    		WakeDialogueActive = false;
    		WakeDialogueCompleted = false;
    	}

    	private int _wakeDialogueIndex = -1;
    	private float _wakeWaitNext = 0f;

    	private static readonly string[] WakeDialogueLines = new string[]
    	{
    		"Light! I felt it through the bark... I am finally awake! Hello, I am Mono. The Color Thief has stolen all the vibrant colors of our world, leaving everything bleak, grey, and cold.",
    		"Ari, with your magic painter's brush, you have the power to restore our world! First, we must find the Fragment of Water — it holds the true, living color of pure water.",
    		"Look towards the ancient stone wall ahead — the water fragment is glowing there! Let us go find it and restore the village fountain!"
    	};

    	[Header("Who he is with")]
    	[Tooltip("Ari. Left empty he will find his by name at Awake.")]
    	[SerializeField]
    	private Transform ari;

    	[Header("Following")]
    	[Tooltip("How far behind Ari he stops. Close enough to talk over his shoulder, far enough that he is not under his feet.")]
    	[Min(0.3f)]
    	[SerializeField]
    	private float followDistance = 2f;

    	[Tooltip("How fast he closes a gap. Deliberately slower than Ari's run: if he can keep up at a sprint he is not being left behind, and the chase stops being a chase.")]
    	[Min(0.2f)]
    	[SerializeField]
    	private float followSpeed = 3f;

    	[Tooltip("How fast he turns. Matches Ari's, for the same reason — two characters rotating at different rates is the first thing that makes a pair look like two characters.")]
    	[Min(30f)]
    	[SerializeField]
    	private float turnRate = 720f;

    	[Tooltip("Whether he walks at all. Off for a beat where he should only hover and comment.")]
    	[SerializeField]
    	private bool follows = true;

    	[Header("Feet")]
    	[Tooltip("Keep him standing on whatever is under him. Off means he keeps whatever height he was authored at, and he was authored floating — a follow that preserves Y preserves that floating for the whole level.")]
    	[SerializeField]
    	private bool walkOnGround = true;

    	[Tooltip("How far below him to look for the floor.")]
    	[Min(0.2f)]
    	[SerializeField]
    	private float groundProbe = 3f;

    	[Tooltip("How far above the floor he may be placed and still be pulled down onto it. Generous, because a beat that parks him on a wall ledge should keep him there rather than drag him off it onto the cobbles underneath.")]
    	[Min(0f)]
    	[SerializeField]
    	private float groundTolerance = 1.2f;

    	[Header("Size")]
    	[Tooltip("Scale him once, on waking, so he stands as tall as Ari's chest. One, because the brief is 'up to Ari's chest', and his authored size is 0.57 m — a thing at Ari's ankle.")]
    	[Min(0f)]
    	[SerializeField]
    	private float chestFraction = 1f;

    	[Tooltip("Where Ari's chest is, as a fraction of Ari's body height. Not a number invented here: it is the same 0.6 that InkCrawler measures Ari's reach from, so there is one chest in this project and not two.")]
    	[Range(0.3f, 0.9f)]
    	[SerializeField]
    	private float chestAt = 0.6f;

    	[SerializeField]
    	private bool logSize = true;

    	[Header("Errands")]
    	[Tooltip("How close he has to get to an errand's destination before he stops and hands control back to following. Small, because he is 0.57 m tall and the switch he is sent to is the size of a fist.")]
    	[Min(0.1f)]
    	[SerializeField]
    	private float errandRadius = 0.7f;

    	[Header("Speech")]
    	[Tooltip("The line list. Left empty he still wakes and still follows, he just has nothing to say.")]
    	[SerializeField]
    	private MonoHintLines lines;

    	[Tooltip("How long a line stays up, per character. A typewriter reveal is added on top of this. Four seconds is a long time to read two words of dialogue in a game where nobody else is speaking.")]
    	[Min(1f)]
    	[SerializeField]
    	private float lineSeconds = 4f;

    	[Tooltip("Characters per second for the reveal. Slow enough to be read by a player who is also walking, which is most of the time.")]
    	[Min(5f)]
    	[SerializeField]
    	private float revealPerSecond = 28f;

    	[Tooltip("Where the subtitle sits, in normalised screen space, as the distance from the BOTTOM of the screen to the bottom of the text. (0.5, 0.10) is just under centre, which is where a player already is looking. Anchored to the bottom rather than the top because the block is as tall as the text needs it to be, and that height depends on the font size — which is now five times what it was.")]
    	[SerializeField]
    	private Vector2 subtitleAt = new Vector2(0.5f, 0.1f);

    	[Tooltip("How wide the subtitle is allowed to be, as a fraction of the screen. Wider than it used to be: a narrower box wraps the same words into more lines, and more lines is what makes a big font impossible to fit at all.")]
    	[Range(0.3f, 0.98f)]
    	[SerializeField]
    	private float subtitleWidth = 0.88f;

    	[Tooltip("Draw the subtitle. On by default; off once real UI exists, at which point this whole block goes.")]
    	[SerializeField]
    	private bool drawSubtitle = true;

    	private Animator _animator;

    	private Transform _target;

    	private Transform _errand;

    	private bool _awake;

    	private bool _hasController;

    	private string _current = "";

    	private string _showing = "";

    	private float _reveal;

    	private float _lineUntil = -1f;

    	private readonly List<string> _queued = new List<string>(4);

    	private const int MaxQueued = 4;

    	[SerializeField]
    	private bool log = true;

    	private GUIStyle _style;

    	private int _styleForHeight = -1;

    	public bool IsAwake => _awake;

    	public int Queued => _queued.Count;

    	public bool IsFollowing
    	{
    		get
    		{
    			if (_awake && !WakeDialogueActive)
    			{
    				return follows;
    			}
    			return false;
    		}
    	}

    	public bool OnErrand => (Object)(object)_errand != (Object)null;

    	public float ErrandDistance
    	{
    		get
    		{
    			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
    			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
    			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
    			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
    			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
    			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
    			if ((Object)(object)_errand == (Object)null)
    			{
    				return -1f;
    			}
    			Vector3 position = ((Component)this).transform.position;
    			Vector3 position2 = _errand.position;
    			position.y = 0f;
    			position2.y = 0f;
    			return Vector3.Distance(position, position2);
    		}
    	}

    	public bool ErrandDone
    	{
    		get
    		{
    			if ((Object)(object)_errand != (Object)null)
    			{
    				return ErrandDistance <= errandRadius;
    			}
    			return false;
    		}
    	}

    	public float ErrandRadius => errandRadius;

    	public float DistanceToAri
    	{
    		get
    		{
    			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
    			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
    			if (!((Object)(object)ari == (Object)null))
    			{
    				return Vector3.Distance(((Component)this).transform.position, ari.position);
    			}
    			return float.PositiveInfinity;
    		}
    	}

    	public string CurrentLine => _current;

    	public void SendTo(Transform where)
    	{
    		if ((Object)(object)where == (Object)null)
    		{
    			Recall();
    		}
    		else if (_awake)
    		{
    			_errand = where;
    		}
    	}

    	public void Recall()
    	{
    		_errand = null;
    	}

    	public void WarpTo(Vector3 where)
    	{
    		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
    		_errand = null;
    		((Component)this).transform.position = where;
    		Physics.SyncTransforms();
    	}

    	public static MonoCompanion FindInLevel()
    	{
    		// FindAnyObjectByType with Include finds DISABLED GameObjects too.
    		// Mono starts inactive (disabled) until the sleeping tree is painted.
    		// GameObject.Find() CANNOT find disabled/inactive objects,
    		// so the original code returned null and Mono never appeared in Level 1.
    		MonoCompanion direct = Object.FindAnyObjectByType<MonoCompanion>((FindObjectsInactive)1);
    		if ((Object)(object)direct != (Object)null) return direct;
    		return null;
    	}

    	private void Awake()
    	{
    		Bind();
    		var col = GetComponent<Collider>();
    		if (col != null) col.isTrigger = true;
    		var cc = GetComponent<CharacterController>();
    		if (cc != null) cc.enabled = false;

    		if ((Object)(object)ari == (Object)null)
    		{
    			GameObject val = GameObject.Find("Ari");
    			if ((Object)(object)val != (Object)null)
    			{
    				ari = val.transform;
    			}
    		}
    	}

    	public float GetGroundY(Vector3 pos)
    	{
    		float playerY = (ari != null) ? ari.position.y : pos.y;
    		float startY = playerY + 2.5f;
    		Ray ray = new Ray(new Vector3(pos.x, startY, pos.z), Vector3.down);
    		RaycastHit[] hits = Physics.RaycastAll(ray, 8f, ~0, QueryTriggerInteraction.Ignore);

    		float bestY = float.MinValue;
    		bool foundGround = false;

    		for (int i = 0; i < hits.Length; i++)
    		{
    			Collider c = hits[i].collider;
    			if (c == null || c.isTrigger) continue;
    			if (c.transform == transform || c.transform.IsChildOf(transform)) continue;
    			if (ari != null && (c.transform == ari || c.transform.IsChildOf(ari))) continue;

    			if (hits[i].point.y > bestY)
    			{
    				bestY = hits[i].point.y;
    				foundGround = true;
    			}
    		}

    		if (!foundGround)
    		{
    			bestY = playerY;
    		}

    		return bestY + 0.05f;
    	}

    	private void Start()
    	{
    		Bind();
    		if ((Object)(object)ari == (Object)null)
    		{
    			GameObject val = GameObject.Find("Ari");
    			if ((Object)(object)val != (Object)null)
    			{
    				ari = val.transform;
    			}
    		}

    		// Ensure proper companion scale (~1.2m tall, Ari's chest)
    		transform.localScale = new Vector3(0.75f, 0.75f, 0.75f);

    		// Ensure ColorRestoreTarget is never suppressing Mono's colors
    		ColorRestoreTarget crt = GetComponent<ColorRestoreTarget>();
    		if (crt != null) Destroy(crt);

    		// Apply vibrant Cast_Mono material and clear any property blocks
    		Material monoMat = Resources.Load<Material>("Cast_Mono");
    		Renderer[] rends = GetComponentsInChildren<Renderer>(true);
    		for (int i = 0; i < rends.Length; i++)
    		{
    			rends[i].enabled = true;
    			rends[i].SetPropertyBlock(null);
    			if (monoMat != null)
    			{
    				rends[i].sharedMaterial = monoMat;
    			}
    		}
    	}

    	public void Bind()
    	{
    		if ((Object)(object)_animator == (Object)null)
    		{
    			_animator = ((Component)this).GetComponentInChildren<Animator>();
    		}
    		if (!((Object)(object)_animator == (Object)null))
    		{
    			if ((Object)(object)_animator.runtimeAnimatorController == (Object)null)
    			{
    				RuntimeAnimatorController ctl = Resources.Load<RuntimeAnimatorController>("Mono");
    				if ((Object)(object)ctl != (Object)null)
    				{
    					_animator.runtimeAnimatorController = ctl;
    				}
    			}
    			_animator.applyRootMotion = false;
    			_animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    			_hasController = (Object)(object)_animator.runtimeAnimatorController != (Object)null;
    		}
    	}

    	public void Wake()
    	{
    		Bind();
    		if (!_awake)
    		{
    			_awake = true;
    			((Component)this).gameObject.SetActive(true);

    			if ((Object)(object)ari == (Object)null)
    			{
    				GameObject ariGo = GameObject.Find("Ari");
    				if (ariGo != null) ari = ariGo.transform;
    			}

    			Transform self = ((Component)this).transform;

    			// Position Mono clearly in front of Ari, facing him on the ground
    			if ((Object)(object)ari != (Object)null)
    			{
    				Vector3 spawn = ari.position + (ari.forward * 1.8f) + (ari.right * 0.9f);
    				spawn.y = GetGroundY(spawn);
    				self.position = spawn;

    				Vector3 lookDir = (ari.position - spawn);
    				lookDir.y = 0f;
    				if (lookDir.sqrMagnitude > 0.01f)
    				{
    					self.rotation = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
    				}
    			}

    			// Reset any wildly tilted child bones
    			foreach (Transform child in self.GetComponentsInChildren<Transform>(true))
    			{
    				if (child == self) continue;
    				Vector3 e = child.localEulerAngles;
    				float ax = e.x > 180f ? e.x - 360f : e.x;
    				float az = e.z > 180f ? e.z - 360f : e.z;
    				if (Mathf.Abs(ax) > 60f || Mathf.Abs(az) > 60f)
    				{
    					child.localRotation = Quaternion.identity;
    				}
    			}

    			// Companion scale (reaches Ari's chest, ~1.2m tall)
    			self.localScale = new Vector3(0.75f, 0.75f, 0.75f);

    			// Remove ColorRestoreTarget from Mono so he is never forced to greyscale
    			ColorRestoreTarget crt = self.GetComponent<ColorRestoreTarget>();
    			if (crt != null) Destroy(crt);

    			// Apply vibrant Cast_Mono material to all renderers and clear any property blocks
    			Material monoMat = Resources.Load<Material>("Cast_Mono");
    			Renderer[] rends = self.GetComponentsInChildren<Renderer>(true);
    			for (int i = 0; i < rends.Length; i++)
    			{
    				rends[i].enabled = true;
    				rends[i].SetPropertyBlock(null);
    				if (monoMat != null)
    				{
    					rends[i].sharedMaterial = monoMat;
    				}
    			}

    			BeatPrompt.AlsoClearOnSkip(SkipLine);
    			if ((Object)(object)_animator != (Object)null && _hasController)
    			{
    				_animator.SetTrigger(AwakeId);
    			}
    			StartWakeDialogue();
    		}
    	}
    	public void StartWakeDialogue()
    	{
    		WakeDialogueActive = true;
    		WakeDialogueCompleted = false;
    		_wakeDialogueIndex = 0;
    		_wakeWaitNext = 0.5f;

    		if ((Object)(object)AriMover.I != (Object)null)
    		{
    			AriMover.I.Frozen = true;
    		}
    		else if ((Object)(object)ari != (Object)null)
    		{
    			AriMover m = ((Component)ari).GetComponent<AriMover>();
    			if ((Object)(object)m != (Object)null) m.Frozen = true;
    		}

    		if ((Object)(object)ari != (Object)null)
    		{
    			Vector3 toMono = ((Component)this).transform.position - ari.position;
    			toMono.y = 0f;
    			if (toMono.sqrMagnitude > 0.01f) ari.forward = toMono.normalized;

    			Vector3 toAri = ari.position - ((Component)this).transform.position;
    			toAri.y = 0f;
    			if (toAri.sqrMagnitude > 0.01f) ((Component)this).transform.forward = toAri.normalized;
    		}

    		PlayWakeLine(0);
    	}

    	private void PlayWakeLine(int index)
    	{
    		_wakeDialogueIndex = index;
    		string text = WakeDialogueLines[index];
    		_current = text;
    		_showing = "";
    		_reveal = 0f;
    		_lineUntil = Time.time + 999f; // wake dialogue never auto-expires

    		AudioClip clip = VoiceoverManager.Instance.PlayVoiceForLine("Mono", text);
    		if (clip != null && clip.length > 0.5f)
    		{
    			revealPerSecond = Mathf.Max(6f, (float)text.Length / Mathf.Max(0.5f, clip.length - 0.25f));
    		}
    		else
    		{
    			revealPerSecond = 26f;
    		}

    		if ((Object)(object)_animator != (Object)null && _hasController)
    		{
    			_animator.SetTrigger(TalkId);
    		}
    		AriAnim.PlayTalk();
    	}

    	private void AdvanceWakeDialogue()
    	{
    		_wakeDialogueIndex++;
    		if (_wakeDialogueIndex < WakeDialogueLines.Length)
    		{
    			PlayWakeLine(_wakeDialogueIndex);
    		}
    		else
    		{
    			FinishWakeDialogue();
    		}
    	}

    	public void SkipWakeDialogue()
    	{
    		FinishWakeDialogue();
    	}

    	private void FinishWakeDialogue()
    	{
    		WakeDialogueActive = false;
    		WakeDialogueCompleted = true;
    		_wakeDialogueIndex = -1;
    		ClearLine();

    		if ((Object)(object)AriMover.I != (Object)null)
    		{
    			AriMover.I.Frozen = false;
    		}
    		else if ((Object)(object)ari != (Object)null)
    		{
    			AriMover m = ((Component)ari).GetComponent<AriMover>();
    			if ((Object)(object)m != (Object)null) m.Frozen = false;
    		}

    		BeatPrompt.Show("Objective: Find the Blue Water Fragment near the wall!", 5.5f);
    		Debug.Log((object)"[Echoes] Mono wake interaction complete. Player free to explore and find the water fragment.");
    	}

    	public void SayDirect(string text)
    	{
    		if (string.IsNullOrEmpty(text) || !_awake) return;
    		_current = text;
    		_showing = "";
    		_reveal = 0f;

    		AudioClip clip = VoiceoverManager.Instance.PlayVoiceForLine("Mono", text);
    		if (clip != null && clip.length > 0.5f)
    		{
    			revealPerSecond = Mathf.Max(6f, (float)text.Length / Mathf.Max(0.5f, clip.length - 0.25f));
    			_lineUntil = Time.time + clip.length + 1.2f;
    		}
    		else
    		{
    			revealPerSecond = 26f;
    			_lineUntil = Time.time + 5.5f;
    		}

    		if ((Object)(object)_animator != (Object)null && _hasController)
    		{
    			_animator.SetTrigger(TalkId);
    		}
    		AriAnim.PlayTalk();
    	}


    	private void FitToAribust()
    	{
    		if (chestFraction <= 0f || (Object)(object)ari == (Object)null)
    		{
    			return;
    		}
    		float num = AriChest();
    		Renderer val = SkinHeight.BodyOf(((Component)this).gameObject);
    		if ((Object)(object)val == (Object)null)
    		{
    			return;
    		}
    		float num2 = SkinHeight.Measure(val, out var _, out var _);
    		if (num2 > 0.0001f && Mathf.Abs(num2 - num) < 0.02f)
    		{
    			if (logSize)
    			{
    				Debug.Log((object)("[Echoes] Mono is " + num2.ToString("0.00") + " m, already at Ari's chest (" + num.ToString("0.00") + " m) — not rescaled"), (Object)(object)this);
    			}
    		}
    		else
    		{
    			float num3 = SkinHeight.FitToHeight(((Component)this).transform, val, num, out var why2);
    			if (logSize)
    			{
    				Debug.Log((object)("[Echoes] Mono sized to Ari's chest: " + why2), (Object)(object)this);
    			}
    			if (num3 <= 0f)
    			{
    				Debug.LogWarning((object)("[Echoes] Mono could not be sized — " + why2 + ". He stays at his authored size, which is about Ari's ankle."), (Object)(object)this);
    			}
    		}
    	}

    	public float AriChest()
    	{
    		AriMover ariMover = Object.FindAnyObjectByType<AriMover>((FindObjectsInactive)1);
    		return (((Object)(object)ariMover != (Object)null) ? ariMover.BodyHeight : 1.8f) * chestAt * chestFraction;
    	}

    	public void Unwake()
    	{
    		_awake = false;
    		((Component)this).gameObject.SetActive(false);
    		ClearLine();
    		_queued.Clear();
    		Recall();
    		if ((Object)(object)lines != (Object)null)
    		{
    			lines.ResetMemory();
    		}
    	}

    	public void Say(MonoHintLines.Line line)
    	{
    		if (line == null || !_awake || string.IsNullOrEmpty(line.text))
    		{
    			return;
    		}
    		if ((Object)(object)lines != (Object)null)
    		{
    			lines.Consume(line);
    		}
    		if ((Object)(object)_animator != (Object)null && _hasController)
    		{
    			_animator.SetTrigger(TalkId);
    		}
    		if (_current != "" && Time.time < _lineUntil)
    		{
    			if (_queued.Contains(line.text))
    			{
    				return;
    			}
    			if (_queued.Count >= 4)
    			{
    				if (log)
    				{
    					Debug.LogWarning((object)("[Echoes] Mono's speech queue is full at " + 4 + "; dropping '" + line.id + "'. Something is firing lines faster than he can say them."), (Object)(object)this);
    				}
    			}
    			else
    			{
    				_queued.Add(line.text);
    			}
    		}
    		else
    		{
    			Begin(line.text);
    			// AriAnim.PlayTalk(); // Do not trigger Ari full-body talk during gameplay movement
    		}
    	}

    	public void SaySomething()
    	{
    		if (!((Object)(object)lines == (Object)null) && _awake)
    		{
    			MonoHintLines.Line line = lines.NextAmbient(Time.time);
    			if (line != null)
    			{
    				Say(line);
    			}
    		}
    	}

    	public void SayBeat(string id)
    	{
    		if (!((Object)(object)lines == (Object)null))
    		{
    			Say(lines.Beat(id));
    		}
    	}

    	public bool SayBeatIfPresent(string id)
    	{
    		if (string.IsNullOrEmpty(id))
    		{
    			return false;
    		}
    		if ((Object)(object)lines == (Object)null)
    		{
    			if (log)
    			{
    				Debug.LogWarning((object)("[Echoes] Mono was asked to say '" + id + "' but has no line list at all, so nothing was said."), (Object)(object)this);
    			}
    			return false;
    		}
    		MonoHintLines.Line line = lines.Beat(id);
    		if (line == null)
    		{
    			if (log)
    			{
    				Debug.LogWarning((object)("[Echoes] Mono was asked to say '" + id + "' and his line list has no beat line with that id. Nothing was said."), (Object)(object)this);
    			}
    			return false;
    		}
    		Say(line);
    		return true;
    	}

    	public bool SayNextHint()
    	{
    		if ((Object)(object)lines == (Object)null)
    		{
    			return false;
    		}
    		MonoHintLines.Line line = lines.NextHint();
    		if (line == null)
    		{
    			return false;
    		}
    		Say(line);
    		return true;
    	}

    	private void Begin(string text)
    	{
    		_current = text;
    		_showing = "";
    		_reveal = 0f;
    		_lineUntil = Time.time + lineSeconds + (float)text.Length / revealPerSecond;
    	}

    	public void SkipLine()
    	{
    		if (!(_current == ""))
    		{
    			ClearLine();
    		}
    	}

    	private void ClearLine()
    	{
    		VoiceoverManager.Instance.StopVoice();
    		_current = "";
    		_showing = "";
    		_reveal = 0f;
    		_lineUntil = -1f;
    	}

    	private void NextQueued()
    	{
    		if (_queued.Count != 0 && (!(_current != "") || !(Time.time < _lineUntil)))
    		{
    			string text = _queued[0];
    			_queued.RemoveAt(0);
    			Begin(text);
    			if ((Object)(object)_animator != (Object)null && _hasController)
    			{
    				_animator.SetTrigger(TalkId);
    			}
    			// AriAnim.PlayTalk(); // Do not trigger Ari full-body talk during gameplay movement
    		}
    	}

    	private void OnDisable()
    	{
    		BeatPrompt.AlsoClearOnSkip(null);
    	}

    	private void Update()
    	{
    		if (!_awake)
    		{
    			return;
    		}

    		if (WakeDialogueActive)
    		{
    			if ((Object)(object)AriMover.I != (Object)null)
    			{
    				AriMover.I.Frozen = true;
    			}

    			_wakeWaitNext -= Time.deltaTime;

    			Keyboard kb = Keyboard.current;
    			if (kb != null)
    			{
    				if (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
    				{
    					SkipWakeDialogue();
    					return;
    				}

    				if (_wakeWaitNext <= 0f && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
    				{
    					_wakeWaitNext = 0.2f;
    					if (_showing.Length < _current.Length)
    					{
    						_reveal = (float)_current.Length;
    						_showing = _current;
    					}
    					else
    					{
    						AdvanceWakeDialogue();
    					}
    				}
    			}
    		}
    		if ((Object)(object)_target == (Object)null && (Object)(object)ari != (Object)null)
    		{
    			_target = ari;
    		}
    		if (_current != "")
    		{
    			_reveal += revealPerSecond * Time.deltaTime;
    			int length = Mathf.Clamp(Mathf.FloorToInt(_reveal), 0, _current.Length);
    			_showing = _current.Substring(0, length);
    			if (Time.time >= _lineUntil)
    			{
    				ClearLine();
    				NextQueued();
    			}
    		}
    		else
    		{
    			NextQueued();
    		}
    		if (IsFollowing && ((Object)(object)_errand != (Object)null || (Object)(object)_target != (Object)null))
    		{
    			Follow(Time.deltaTime);
    		}
    		else
    		{
    			ReportSpeed(0f);
    		}
    	}

    	private void Follow(float dt)
    	{
    		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
    		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
    		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
    		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
    		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
    		Transform transform = ((Component)this).transform;
    		if ((Object)(object)_errand != (Object)null)
    		{
    			Vector3 val = _errand.position - transform.position;
    			val.y = 0f;
    			if (val.magnitude <= errandRadius)
    			{
    				Recall();
    			}
    			else
    			{
    				Move(transform, val.normalized, followSpeed, dt);
    			}
    			return;
    		}
    		if ((Object)(object)_target == (Object)null)
    		{
    			ReportSpeed(0f);
    			return;
    		}
    		// Follow beside Ari (1.35m to the right, slightly back) so Mono is always in view and never inside Ari
    		Vector3 desiredTarget = _target.position + (_target.right * 1.35f) - (_target.forward * 0.4f);
    		Vector3 toDesired = desiredTarget - transform.position;
    		toDesired.y = 0f;
    		float dist = toDesired.magnitude;
    		if (dist > 0.45f)
    		{
    			float speed = Mathf.Min(followSpeed, dist * 2.0f);
    			Move(transform, toDesired.normalized, speed, dt);
    		}
    		else
    		{
    			ReportSpeed(0f);
    			StandOnGround(transform);
    		}
    	}

    	private void Move(Transform t, Vector3 direction, float speed, float dt)
    	{
    		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
    		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
    		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
    		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
    		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
    		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
    		direction.y = 0f;
    		if (direction.sqrMagnitude < 1E-06f)
    		{
    			ReportSpeed(0f);
    			return;
    		}
    		direction.Normalize();
    		t.position += direction * (speed * dt);
    		StandOnGround(t);
    		Quaternion val = Quaternion.LookRotation(direction, Vector3.up);
    		t.rotation = Quaternion.RotateTowards(t.rotation, val, turnRate * dt);
    		ReportSpeed(speed);
    	}

    	private void StandOnGround(Transform t)
    	{
    		if (walkOnGround)
    		{
    			float gY = GetGroundY(t.position);
    			Vector3 position = t.position;
    			position.y = gY;
    			t.position = position;
    		}
    	}

    	private void ReportSpeed(float speed)
    	{
    		if (!((Object)(object)_animator == (Object)null) && _hasController)
    		{
    			_animator.SetFloat(SpeedId, speed);
    		}
    	}

    	private void OnGUI()
    	{
    		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0079: Expected Obj, but got Unknown
    		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
    		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
    		//IL_00b2: Expected Obj, but got Unknown
    		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
    		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
    		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0173: Expected Obj, but got Unknown
    		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
    		if (drawSubtitle && !string.IsNullOrEmpty(_current) && !string.IsNullOrEmpty(_showing) && _awake)
    		{
    			EnsureStyle();
    			float boxW = Mathf.Min((float)Screen.width * 0.86f, 960f);
    			int fontSize = BeatText.SubtitleTarget;
    			GUIStyle textStyle = new GUIStyle(_style)
    			{
    				fontSize = fontSize,
    				alignment = TextAnchor.MiddleCenter,
    				wordWrap = true
    			};

    			// Calculate full height based on _current so the box does not jump as letters type
    			float fullTextH = textStyle.CalcHeight(new GUIContent(_current), boxW - 60f);
    			float boxH = Mathf.Max(68f, fullTextH + 34f);
    			float boxX = ((float)Screen.width - boxW) * 0.5f;
    			float boxY = (float)Screen.height - boxH - (WakeDialogueActive ? 52f : 24f);

    			Rect boxRect = new Rect(boxX, boxY, boxW, boxH);

    			// Dark translucent backdrop
    			Color prevColor = GUI.color;
    			GUI.color = new Color(0.04f, 0.05f, 0.08f, 0.92f);
    			GUI.DrawTexture(boxRect, Texture2D.whiteTexture);

    			// Top cyan accent line
    			GUI.color = new Color(0.25f, 0.75f, 1f, 0.85f);
    			GUI.DrawTexture(new Rect(boxRect.x, boxRect.y, boxRect.width, 2.5f), Texture2D.whiteTexture);

    			// Mono Name Tag Badge
    			Rect nameRect = new Rect(boxX + 20f, boxY - 13f, 85f, 22f);
    			GUI.color = new Color(0.12f, 0.35f, 0.55f, 0.95f);
    			GUI.DrawTexture(nameRect, Texture2D.whiteTexture);
    			GUI.color = prevColor;

    			GUIStyle nameStyle = BeatText.Make(TextAnchor.MiddleCenter, Mathf.RoundToInt(12f * BeatText.ScreenScale), true, new Color(0.4f, 0.95f, 1f));
    			GUI.Label(nameRect, "MONO", nameStyle);

    			// Subtitle text with soft shadow
    			Rect textRect = new Rect(boxX + 30f, boxY + 16f, boxW - 60f, fullTextH);
    			GUIStyle shadowStyle = new GUIStyle(textStyle);
    			shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.95f);
    			GUI.Label(new Rect(textRect.x + 1.5f, textRect.y + 1.5f, textRect.width, textRect.height), _showing, shadowStyle);
    			GUI.Label(textRect, _showing, textStyle);
    		}

    		if (WakeDialogueActive)
    		{
    			string hint = "[Space / E] Next   •   [Tab / Esc] Skip";
    			GUIStyle hintStyle = BeatText.Make(TextAnchor.MiddleCenter, Mathf.RoundToInt(14f * BeatText.ScreenScale), false, new Color(0.95f, 0.95f, 0.9f, 0.95f));
    			float hintW = 380f;
    			float hintH = 26f;
    			Rect hintRect = new Rect(((float)Screen.width - hintW) * 0.5f, (float)Screen.height - 40f, hintW, hintH);
    			Color prevColor = GUI.color;
    			GUI.color = new Color(0.04f, 0.04f, 0.06f, 0.85f);
    			GUI.DrawTexture(hintRect, Texture2D.whiteTexture);
    			GUI.color = prevColor;
    			GUI.Label(hintRect, hint, hintStyle);
    		}
    	}

    	private void EnsureStyle()
    	{
    		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
    		if (_style == null || _styleForHeight != Screen.height)
    		{
    			_styleForHeight = Screen.height;
    			_style = BeatText.Make((TextAnchor)4, BeatText.SubtitleTarget, wordWrap: true, new Color(0.94f, 0.94f, 0.92f));
    		}
    	}

    	public MonoCompanion()
    	{
    		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
    		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
    	}
    }
}
