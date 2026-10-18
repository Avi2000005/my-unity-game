using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using Object = UnityEngine.Object;
using UnityEngine.InputSystem;

namespace Echoes.Painterly
{
    [AddComponentMenu("Echoes/Ari Mover")]
    [RequireComponent(typeof(Animator))]
    public sealed class AriMover : MonoBehaviour
    {
    	[Header("Movement")]
    	[Tooltip("Metres per second on the ground.")]
    	[Min(0f)]
    	[SerializeField]
    	private float walkSpeed = 2.2f;

    	[Tooltip("Metres per second while a sprint input is held.")]
    	[Min(0f)]
    	[SerializeField]
    	private float runSpeed = 5.2f;

    	[Tooltip("Degrees per second when turning to face the direction of travel.")]
    	[Min(1f)]
    	[SerializeField]
    	private float turnRate = 720f;

    	[Header("Ground")]
    	[Tooltip("How far below his feet to look for ground.")]
    	[Min(0.1f)]
    	[SerializeField]
    	private float groundProbe = 1.5f;

    	[Tooltip("Layer mask the ground raycast hits. Empty means everything.")]
    	[SerializeField]
    	private LayerMask groundMask = (-1);

    	[Tooltip("How level a surface must be before he will stand on it.")]
    	[Range(0f, 1f)]
    	[SerializeField]
    	private float minGroundSlope = 0.7f;

    	[Header("Sole offset")]
    	[Tooltip("Distance from this transform down to the soles.")]
    	[SerializeField]
    	private float soleOffset = 0.1717f;

    	[Tooltip("Metres per second he closes a height difference.")]
    	[Min(0.1f)]
    	[SerializeField]
    	private float groundFollow = 6f;

    	[Header("Input")]
    	[Tooltip("Run modifier. Held, it raises the target speed.")]
    	[SerializeField]
    	private Key runKey = Key.LeftShift;

    	[Tooltip("Also honour the on-screen pad.")]
    	[SerializeField]
    	private bool useScreenControls;

    	[Header("Jump")]
    	[Tooltip("Jump.")]
    	[SerializeField]
    	private Key jumpKey = Key.Space;

    	[Tooltip("Peak height of the hop above the surface, in metres.")]
    	[Min(0.1f)]
    	[SerializeField]
    	private float jumpHeight = 1.2f;

    	[Tooltip("Downward acceleration, as a positive number.")]
    	[Min(0.1f)]
    	[SerializeField]
    	private float gravity = 18f;

    	[Tooltip("How much of his ground speed he keeps while off the ground, 0 to 1.")]
    	[Range(0f, 1f)]
    	[SerializeField]
    	private float airControl = 0.6f;

    	[Tooltip("How far above the surface still counts as having landed, in metres.")]
    	[Min(0f)]
    	[SerializeField]
    	private float landTolerance = 0.25f;

    	[Header("Walls")]
    	[Tooltip("Whether he is stopped by the sides of things.")]
    	[SerializeField]
    	private bool collideWithWalls = true;

    	[Tooltip("Radius of the body he pushes around with, in metres.")]
    	[Min(0.05f)]
    	[SerializeField]
    	private float bodyRadius = 0.35f;

    	[Tooltip("Total height of the body, soles to crown.")]
    	[Min(0.5f)]
    	[SerializeField]
    	private float bodyHeight = 1.8f;

    	[Tooltip("How far above his soles the sides of the body start.")]
    	[Min(0f)]
    	[SerializeField]
    	private float bodyBottomLift = 0.1f;

    	[Tooltip("How high a kerb or a single step he walks up without jumping.")]
    	[Min(0f)]
    	[SerializeField]
    	private float stepHeight = 0.35f;

    	[Tooltip("Layer mask the sideways sweep hits.")]
    	[SerializeField]
    	private LayerMask wallMask = (-1);

    	[Header("Animator")]
    	[SerializeField]
    	private string speedParameter = "Speed";

    	[SerializeField]
    	private string jumpParameter = "Jump";

    	[SerializeField]
    	private string groundedParameter = "Grounded";

    	[SerializeField]
    	private string swingParameter = "Swing";

    	[SerializeField]
    	private string swingingParameter = "Swinging";

    	private Animator _animator;
    	private CapsuleCollider _myCollider;
    	private static readonly Collider[] _overlapBuffer = new Collider[32];

    	private int _speedHash;
    	private int _jumpHash;
    	private int _groundedHash;
    	private int _swingHash;
    	private int _swingingHash;

    	private Vector3 _groundNormal = Vector3.up;

    	[Min(0.05f)]
    	[SerializeField]
    	private float swingSeconds = 0.55f;

    	private float _swingTimer;
    	private float _verticalVelocity;
    	private float _jumpPeakY;

    	public float GroundGap { get; private set; }
    	public float CurrentSpeed { get; private set; }
    	public bool IsGrounded { get; private set; } = true;
    	public float LastJumpHeight { get; private set; }
    	public bool IsAirborne => !IsGrounded;

    	public static AriMover I { get; private set; }
    	public bool Frozen { get; set; }

    	public bool TouchingWall { get; private set; }
    	public string WallName { get; private set; } = "none";

    	public float BodyHeight => bodyHeight;
    	public float BodyRadius => bodyRadius;
    	public float StepHeight => stepHeight;
    	public float LastSweepRatio { get; private set; } = 1f;

    	public bool UseScreenControls
    	{
    		get => useScreenControls;
    		set => useScreenControls = value;
    	}

    	public static Vector2 ScreenMove { get; set; }
    	public static bool ScreenRun { get; set; }
    	public bool IsSwinging => _swingTimer > 0f;

    	public void Teleport(Vector3 where)
    	{
    		_verticalVelocity = 0f;
    		_swingTimer = 0f;
    		_jumpPeakY = where.y;
    		transform.position = where;
    		Physics.SyncTransforms();
    	}

    	public float TryPush(Vector3 delta)
    	{
    		if (delta.sqrMagnitude < 1E-06f)
    		{
    			return 0f;
    		}
    		Vector3 val = new Vector3(delta.x, 0f, delta.z);
    		float magnitude = val.magnitude;
    		if (magnitude < 0.0001f)
    		{
    			return 0f;
    		}
    		Vector3 val2 = val / magnitude;
    		Vector3 position = transform.position;
    		Vector3 val3 = Sweep(position, val2 * magnitude);
    		float magnitude2 = val3.magnitude;
    		if (magnitude2 > 0f)
    		{
    			transform.position = position + val3;
    		}
    		_verticalVelocity = 0f;
    		Physics.SyncTransforms();
    		return magnitude2;
    	}

    	private void Awake()
    	{
    		I = this;
    		Bind();
    		if (!((Behaviour)_animator).enabled)
    		{
    			((Behaviour)_animator).enabled = true;
    		}
    		MeasureSoleOffset();

    		_myCollider = GetComponent<CapsuleCollider>();
    		if (_myCollider == null)
    		{
    			_myCollider = gameObject.AddComponent<CapsuleCollider>();
    			_myCollider.center = new Vector3(0f, 0.9f, 0f);
    			_myCollider.radius = bodyRadius;
    			_myCollider.height = bodyHeight;
    		}
    		if (!gameObject.CompareTag("Player"))
    		{
    			gameObject.tag = "Player";
    		}
    	}

    	private void OnDestroy()
    	{
    		if (I == this) I = null;
    	}

    	private void Bind()
    	{
    		if ((Object)(object)_animator == (Object)null)
    		{
    			_animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
    		}
    		if (!((Object)(object)_animator == (Object)null))
    		{
    			_speedHash = Animator.StringToHash(speedParameter);
    			_jumpHash = Animator.StringToHash(jumpParameter);
    			_groundedHash = Animator.StringToHash(groundedParameter);
    			_swingHash = Animator.StringToHash(swingParameter);
    			_swingingHash = Animator.StringToHash(swingingParameter);
    		}
    	}

    	private void OnDisable()
    	{
    		if (!((Object)(object)_animator == (Object)null))
    		{
    			_animator.ResetTrigger(_jumpHash);
    			_animator.ResetTrigger(_swingHash);
    			_animator.SetBool(_swingingHash, false);
    		}
    	}

    	public bool PlaySwing()
    	{
    		Bind();
    		if ((Object)(object)_animator == (Object)null)
    		{
    			return false;
    		}
    		_animator.ResetTrigger(_swingHash);
    		_animator.SetTrigger(_swingHash);
    		_animator.SetBool(_swingingHash, true);
    		_swingTimer = swingSeconds;
    		return true;
    	}

    	private void MeasureSoleOffset()
    	{
    		SkinnedMeshRenderer componentInChildren = GetComponentInChildren<SkinnedMeshRenderer>();
    		if ((Object)(object)componentInChildren == (Object)null || (Object)(object)componentInChildren.sharedMesh == (Object)null)
    		{
    			return;
    		}
    		_animator.Update(0f);
    		Mesh val = new Mesh();
    		componentInChildren.BakeMesh(val);
    		Vector3[] vertices = val.vertices;
    		if (vertices.Length == 0)
    		{
    			Object.Destroy(val);
    			return;
    		}
    		Matrix4x4 localToWorldMatrix = componentInChildren.transform.localToWorldMatrix;
    		float num = float.MaxValue;
    		for (int i = 0; i < vertices.Length; i++)
    		{
    			float y = localToWorldMatrix.MultiplyPoint3x4(vertices[i]).y;
    			if (y < num)
    			{
    				num = y;
    			}
    		}
    		Object.Destroy(val);
    		soleOffset = 0.0f; // Firmly grounded on ground surface
    	}

    	private void Update()
    	{
    		Vector3 val = KeyboardInput();
    		Vector3 val2 = new Vector3(ScreenMove.x, 0f, ScreenMove.y);
    		bool flag = useScreenControls && val2.sqrMagnitude > 0.0001f;
    		Vector3 wish;
    		if (val.sqrMagnitude > 0.0001f)
    		{
    			wish = val;
    		}
    		else
    		{
    			wish = (flag ? val2 : Vector3.zero);
    		}
    		bool running = IsRunHeld() || KeyHeld(runKey);
    		bool jump = JumpPressed();
    		Step(wish, running, Time.deltaTime, jump);
    	}

    	private bool JumpPressed()
    	{
    		bool pressed = Keyboard.current?[jumpKey].wasPressedThisFrame ?? false;
    		if (!pressed)
    		{
    			try { pressed = Input.GetKeyDown(KeyCode.Space); } catch { }
    		}
    		return pressed;
    	}

    	private static Vector3 KeyboardInput()
    	{
    		float num = 0f;
    		float num2 = 0f;

    		Keyboard current = Keyboard.current;
    		if (current != null)
    		{
    			if (current.aKey.isPressed || current.leftArrowKey.isPressed || current.qKey.isPressed)
    			{
    				num--;
    			}
    			if (current.dKey.isPressed || current.rightArrowKey.isPressed)
    			{
    				num++;
    			}
    			if (current.wKey.isPressed || current.upArrowKey.isPressed)
    			{
    				num2++;
    			}
    			if (current.sKey.isPressed || current.downArrowKey.isPressed)
    			{
    				num2--;
    			}
    		}

    		if (Mathf.Approximately(num, 0f) && Mathf.Approximately(num2, 0f))
    		{
    			try
    			{
    				if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.Q)) num--;
    				if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) num++;
    				if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) num2++;
    				if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) num2--;
    			}
    			catch { }
    		}

    		Vector3 result = new Vector3(num, 0f, num2);
    		if (!(result.sqrMagnitude > 1f))
    		{
    			return result;
    		}
    		return result.normalized;
    	}

    	public static bool IsRunHeld()
    	{
    		Keyboard kb = Keyboard.current;
    		if (kb != null)
    		{
    			if (kb.leftShiftKey.isPressed ||
    			    kb.rightShiftKey.isPressed ||
    			    kb.rightCommandKey.isPressed ||
    			    kb.leftCommandKey.isPressed)
    			{
    				return true;
    			}
    		}
    		try
    		{
    			if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) return true;
    		}
    		catch { }
    		return ScreenRun;
    	}

    	private static bool KeyHeld(Key key)
    	{
    		Keyboard current = Keyboard.current;
    		if (current == null)
    		{
    			return false;
    		}
    		return current[key].isPressed;
    	}

    	public void Step(Vector3 wish, bool running, float dt)
    	{
    		Step(wish, running, dt, false);
    	}

    	public void Step(Vector3 wish, bool running, float dt, bool jump)
    	{
    		Bind();
    		if ((Object)(object)_animator == (Object)null)
    		{
    			return;
    		}
    		if (Frozen || ((Object)(object)AriHealth.I != (Object)null && AriHealth.I.IsDead))
    		{
    			wish = Vector3.zero;
    			running = false;
    			jump = false;
    		}
    		if (_swingTimer > 0f)
    		{
    			_swingTimer -= dt;
    			wish = Vector3.zero;
    			running = false;
    			if (_swingTimer <= 0f)
    			{
    				_swingTimer = 0f;
    				_animator.SetBool(_swingingHash, false);
    			}
    		}

    		// Depenetrate from any obstacles Ari might be touching
    		Vector3 currentPos = transform.position;
    		Depenetrate(ref currentPos);
    		transform.position = currentPos;

    		Vector3 val = new Vector3(wish.x, 0f, wish.z);
    		Camera main = Camera.main;
    		if ((Object)(object)main != (Object)null && val.sqrMagnitude > 0.0001f)
    		{
    			Vector3 forward = main.transform.forward;
    			Vector3 right = main.transform.right;
    			forward.y = 0f;
    			right.y = 0f;
    			if (forward.sqrMagnitude < 1E-06f)
    			{
    				forward = Vector3.forward;
    			}
    			if (right.sqrMagnitude < 1E-06f)
    			{
    				right = Vector3.right;
    			}
    			forward.Normalize();
    			right.Normalize();
    			val = forward * val.z + right * val.x;
    			if (val.sqrMagnitude > 0.0001f)
    			{
    				val.Normalize();
    			}
    		}
    		float num = (CurrentSpeed = ((!(val.sqrMagnitude > 0.0001f)) ? 0f : (running ? runSpeed : walkSpeed)));
    		Vector3 val2 = val * num;
    		Transform t = transform;
    		Vector3 delta = val2 * dt;
    		Vector3 val3 = Sweep(t.position, delta);
    		LastSweepRatio = ((delta.sqrMagnitude < 1E-08f) ? 1f : Mathf.Clamp01(val3.magnitude / delta.magnitude));
    		Vector3 val4 = t.position + val3;

    		if (IsGrounded && jump)
    		{
    			_verticalVelocity = Mathf.Sqrt(2f * gravity * jumpHeight);
    			_jumpPeakY = t.position.y;
    			IsGrounded = false;
    			_animator.SetTrigger(_jumpHash);
    		}

    		if (IsGrounded)
    		{
    			if (TryGround(val4, out var y, out _groundNormal))
    			{
    				float num3 = y + soleOffset;
    				val4.y = Mathf.MoveTowards(t.position.y, num3, groundFollow * dt);
    			}
    		}
    		else
    		{
    			Vector3 delta2 = val2 * airControl * dt;
    			val4 = t.position + Sweep(t.position, delta2);
    			_verticalVelocity -= gravity * dt;
    			val4.y += _verticalVelocity * dt;
    			if (val4.y > _jumpPeakY)
    			{
    				_jumpPeakY = val4.y;
    			}
    			if (_verticalVelocity <= 0f && TryGround(val4, out var y2, out _groundNormal) && val4.y <= y2 + soleOffset + landTolerance)
    			{
    				val4.y = y2 + soleOffset;
    				_verticalVelocity = 0f;
    				IsGrounded = true;
    				LastJumpHeight = _jumpPeakY - (y2 + soleOffset);
    			}
    		}

    		// Depenetrate new position against solid objects (trees, rocks, barriers)
    		Depenetrate(ref val4);

    		// Keep clamped inside closed FrostBarrier arena
    		ClampInsideFrostBarrier(ref val4);

    		t.position = val4;

    		if (val.sqrMagnitude > 0.0001f)
    		{
    			Quaternion val5 = Quaternion.LookRotation(val, Vector3.up);
    			float num4 = turnRate * dt;
    			t.rotation = Quaternion.RotateTowards(t.rotation, val5, num4);
    		}
    		else if (AriAnim.Talking)
    		{
    			Vector3 val6 = AriAnim.TalkFacing - t.position;
    			val6.y = 0f;
    			if (val6.sqrMagnitude > 0.0004f)
    			{
    				float num5 = turnRate * 0.6f * dt;
    				t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.LookRotation(val6.normalized, Vector3.up), num5);
    			}
    		}
    		_animator.SetFloat(_speedHash, CurrentSpeed);
    		_animator.SetBool(_groundedHash, IsGrounded);
    		AriAnim.SetRun(running && num > 0f);
    	}

    	private void CapsuleAt(Vector3 at, out Vector3 bottom, out Vector3 top)
    	{
    		float num = at.y - soleOffset;
    		bottom = new Vector3(at.x, num + bodyBottomLift + bodyRadius, at.z);
    		top = new Vector3(at.x, num + bodyHeight - bodyRadius, at.z);
    		if (top.y < bottom.y)
    		{
    			top = bottom;
    		}
    	}

    	private Vector3 Sweep(Vector3 from, Vector3 delta)
    	{
    		TouchingWall = false;
    		WallName = "none";
    		delta.y = 0f;
    		if (!collideWithWalls || delta.sqrMagnitude < 1E-08f)
    		{
    			return delta;
    		}

    		Vector3 currentFrom = from;
    		Vector3 currentDelta = delta;
    		Vector3 acceptedMove = Vector3.zero;

    		for (int iter = 0; iter < 3; iter++)
    		{
    			float moveDist = currentDelta.magnitude;
    			if (moveDist < 0.0001f) break;

    			if (!Blocked(currentFrom, currentDelta, out RaycastHit hit))
    			{
    				acceptedMove += currentDelta;
    				break;
    			}

    			TouchingWall = true;
    			if (WallName == "none" && hit.collider != null)
    			{
    				WallName = hit.collider.name;
    			}

    			// Check if we can step up onto it
    			if (iter == 0 && TryStepUp(currentFrom, currentDelta, out Vector3 stepped))
    			{
    				acceptedMove += stepped;
    				break;
    			}

    			// Move safely up to contact surface (skin width 2cm)
    			float safeAdvance = Mathf.Max(0f, hit.distance - 0.02f);
    			Vector3 advanceVec = currentDelta.normalized * safeAdvance;
    			acceptedMove += advanceVec;
    			currentFrom += advanceVec;

    			float remainingDist = moveDist - hit.distance;
    			if (remainingDist <= 0.001f) break;

    			// Calculate tangent slide vector
    			Vector3 normal = hit.normal;
    			normal.y = 0f;
    			if (normal.sqrMagnitude < 0.001f) normal = -currentDelta.normalized;
    			normal.Normalize();

    			Vector3 slideDir = Vector3.ProjectOnPlane(currentDelta.normalized, normal);
    			slideDir.y = 0f;
    			if (slideDir.sqrMagnitude < 0.001f) break;
    			slideDir.Normalize();

    			float slideScale = Vector3.Dot(currentDelta.normalized, slideDir);
    			if (slideScale <= 0.001f) break;

    			currentDelta = slideDir * (remainingDist * slideScale);
    		}

    		return acceptedMove;
    	}

    	private void Depenetrate(ref Vector3 pos)
    	{
    		if (_myCollider == null) _myCollider = GetComponent<CapsuleCollider>();
    		if (_myCollider == null) return;

    		bool wasEnabled = _myCollider.enabled;
    		_myCollider.enabled = false;

    		CapsuleAt(pos, out Vector3 bottom, out Vector3 top);
    		int count = Physics.OverlapCapsuleNonAlloc(bottom, top, bodyRadius + 0.04f, _overlapBuffer, wallMask, QueryTriggerInteraction.Ignore);

    		for (int i = 0; i < count; i++)
    		{
    			Collider other = _overlapBuffer[i];
    			if (other == null || other.isTrigger || other == _myCollider || other.transform == transform) continue;

    			if (Physics.ComputePenetration(_myCollider, pos, transform.rotation, other, other.transform.position, other.transform.rotation, out Vector3 dir, out float dist))
    			{
    				dir.y = 0f; // Only resolve horizontal penetration
    				if (dir.sqrMagnitude > 0.0001f && dist > 0.0001f)
    				{
    					dir.Normalize();
    					pos += dir * (dist + 0.015f);
    				}
    			}
    		}

    		_myCollider.enabled = wasEnabled;
    	}

    	private void ClampInsideFrostBarrier(ref Vector3 pos)
    	{
    		var barriers = Echoes.Painterly.Level2.FrostBarrier.ActiveBarriers;
    		if (barriers != null)
    		{
    			for (int i = 0; i < barriers.Count; i++)
    			{
    				var b = barriers[i];
    				if (b != null && b.IsClosed)
    				{
    					Vector3 toCenter = pos - b.transform.position;
    					toCenter.y = 0f;
    					float maxR = b.Radius - 0.7f;
    					if (toCenter.magnitude > maxR && toCenter.magnitude > 0.001f)
    					{
    						pos = b.transform.position + toCenter.normalized * maxR + Vector3.up * pos.y;
    					}
    				}
    			}
    		}
    	}

    	private bool TryStepUp(Vector3 from, Vector3 delta, out Vector3 accepted)
    	{
    		accepted = Vector3.zero;
    		if (stepHeight <= 0f)
    		{
    			return false;
    		}
    		Vector3 val = from + Vector3.up * stepHeight;
    		if (Blocked(val, delta, out var _))
    		{
    			return false;
    		}
    		if (!TryGround(val + delta, out var y, out var normal))
    		{
    			return false;
    		}
    		if (normal.y < minGroundSlope)
    		{
    			return false;
    		}
    		float num = y - (from.y - soleOffset);
    		if (num <= 0.001f || num > stepHeight)
    		{
    			return false;
    		}
    		accepted = delta;
    		return true;
    	}

    	private bool Blocked(Vector3 from, Vector3 delta, out RaycastHit hit)
    	{
    		CapsuleAt(from, out var bottom, out var top);
    		bool wasEnabled = false;
    		if (_myCollider != null)
    		{
    			wasEnabled = _myCollider.enabled;
    			_myCollider.enabled = false;
    		}
    		bool result = Physics.CapsuleCast(bottom, top, bodyRadius, delta.normalized, out hit, delta.magnitude, wallMask, QueryTriggerInteraction.Ignore);
    		if (_myCollider != null)
    		{
    			_myCollider.enabled = wasEnabled;
    		}
    		return result;
    	}

    	private bool TryGround(Vector3 at, out float y, out Vector3 normal)
    	{
    		Vector3 val = at + Vector3.up * groundProbe;
    		RaycastHit val2;
    		if (Physics.Raycast(val, Vector3.down, out val2, groundProbe * 2.5f, groundMask, QueryTriggerInteraction.Ignore))
    		{
    			if (val2.normal.y >= minGroundSlope)
    			{
    				y = val2.point.y;
    				normal = val2.normal;
    				GroundGap = 0f;
    				return true;
    			}
    		}
    		y = at.y;
    		normal = Vector3.up;
    		GroundGap = float.NaN;
    		return false;
    	}

    	public AriMover()
    	{
    	}
    }
}
