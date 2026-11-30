using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StarterAssets
{
	[RequireComponent(typeof(CharacterController))]
#if ENABLE_INPUT_SYSTEM
	[RequireComponent(typeof(PlayerInput))]
#endif
	public class FirstPersonController : MonoBehaviour
	{
		[Header("Player")]
		[Tooltip("Move speed of the character in m/s")]
		public float MoveSpeed = 4.0f;
		[Tooltip("Sprint speed of the character in m/s")]
		public float SprintSpeed = 6.0f;
		[Tooltip("Rotation speed of the character")]
		public float RotationSpeed = 1.0f;
		[Tooltip("Acceleration and deceleration")]
		public float SpeedChangeRate = 10.0f;

		[Header("Crouch")]
		[Tooltip("Увімкнути можливість присідати")]
		public bool EnableCrouch = true;
		[Tooltip("Якщо увімкнено — присяд перемикається одним натисканням; якщо вимкнено — треба тримати клавішу")]
		public bool ToggleCrouch = false;
#if ENABLE_INPUT_SYSTEM
		[Tooltip("Клавіша присяду")]
		public Key CrouchKey = Key.LeftCtrl;
#else
		[Tooltip("Клавіша присяду")]
		public KeyCode CrouchKey = KeyCode.LeftControl;
#endif
		[Tooltip("Висота колайдера гравця в присяді (стандарт стоячи = 2)")]
		public float CrouchHeight = 1.0f;
		[Tooltip("Множник швидкості в присяді відносно Move Speed (0.5 = удвічі повільніше)")]
		[Range(0.1f, 1.0f)]
		public float CrouchSpeedMultiplier = 0.5f;
		[Tooltip("Швидкість плавного присідання та вставання")]
		public float CrouchTransitionSpeed = 12.0f;

		[Header("Smoothness & Inertia")]
		[Tooltip("Мала плавність камери (0.03 - 0.05 для легкого допливання)")]
		public float CameraSmoothTime = 0.035f;
		[Tooltip("Швидкість зупинки після відпускання клавіш (менше = довша інерція)")]
		public float MoveDeceleration = 12.0f;
		[Tooltip("Сила гальмування при контр-стрейфі (натисканні протилежної клавіші). Більше = миттєвіша зупинка")]
		public float CounterStrafeStrength = 40.0f;
		[Tooltip("Автоматично підбирає гравітацію під висоту стрибка, щоб не було повільного польоту")]
		public bool AutoJumpGravity = true;
		[Tooltip("Час підйому до верхньої точки стрибка в секундах")]
		public float JumpTimeToApex = 0.32f;
		[Tooltip("Прискорення падіння для більш чіткого приземлення")]
		public float FallGravityMultiplier = 1.25f;

		[Header("Camera Bob / Shake")]
		[Tooltip("Увімкнути легку тряску камери при ходьбі та бігу")]
		public bool EnableCameraBob = true;
		[Tooltip("Частота похитування при ходьбі")]
		public float WalkBobFrequency = 9.0f;
		[Tooltip("Амплітуда (сила) тряски при ходьбі")]
		public float WalkBobAmplitude = 1f;
		[Tooltip("Частота похитування при бігу (Shift)")]
		public float SprintBobFrequency = 13.0f;
		[Tooltip("Амплітуда (сила) тряски при бігу (Shift)")]
		public float SprintBobAmplitude = 3f;
		[Tooltip("Плавність переходу тряски")]
		public float BobSmoothness = 10.0f;

		[Space(10)]
		[Tooltip("The height the player can jump")]
		public float JumpHeight = 1.2f;
		[Tooltip("The character uses its own gravity value. The engine default is -9.81f")]
		public float Gravity = -15.0f;

		[Space(10)]
		[Tooltip("Time required to pass before being able to jump again. Set to 0f to instantly jump again")]
		public float JumpTimeout = 0.1f;
		[Tooltip("Time required to pass before entering the fall state. Useful for walking down stairs")]
		public float FallTimeout = 0.15f;

		[Header("Player Grounded")]
		[Tooltip("If the character is grounded or not. Not part of the CharacterController built in grounded check")]
		public bool Grounded = true;
		[Tooltip("Useful for rough ground")]
		public float GroundedOffset = -0.14f;
		[Tooltip("The radius of the grounded check. Should match the radius of the CharacterController")]
		public float GroundedRadius = 0.5f;
		[Tooltip("What layers the character uses as ground")]
		public LayerMask GroundLayers;

		[Header("Cinemachine")]
		[Tooltip("The follow target set in the Cinemachine Virtual Camera that the camera will follow")]
		public GameObject CinemachineCameraTarget;
		[Tooltip("How far in degrees can you move the camera up")]
		public float TopClamp = 90.0f;
		[Tooltip("How far in degrees can you move the camera down")]
		public float BottomClamp = -90.0f;

		// cinemachine / camera smoothing
		private float _targetPitch;
		private float _currentPitch;
		private float _pitchVelocity;
		private float _targetYaw;
		private float _currentYaw;
		private float _yawVelocity;

		// camera bob
		private Vector3 _cameraRootInitialLocalPos;
		private float _bobTimer;

		// crouch
		private bool _isCrouching;
		private bool _crouchToggled;
		private bool _forceCrouch;
		private float _standingHeight;
		private Vector3 _standingCenter;

		public bool IsCrouching => _isCrouching;

		public void SetCrouching(bool crouch)
		{
			_forceCrouch = crouch;
			_crouchToggled = crouch;

			if (crouch)
			{
				_isCrouching = true;
			}
			else if (CanStandUp())
			{
				_isCrouching = false;
			}
		}

		public void SyncRotationFromTransforms()
		{
			_targetYaw = transform.eulerAngles.y;
			_currentYaw = _targetYaw;
			_yawVelocity = 0f;

			if (CinemachineCameraTarget != null)
			{
				float pitch = CinemachineCameraTarget.transform.localEulerAngles.x;
				if (pitch > 180f) pitch -= 360f;
				_targetPitch = pitch;
				_currentPitch = pitch;
				_pitchVelocity = 0f;
			}

			_currentHorizontalVelocity = Vector3.zero;
			_verticalVelocity = 0f;
		}

		// player
		private float _speed;
		private Vector3 _currentHorizontalVelocity;
		private float _verticalVelocity;
		private float _terminalVelocity = 53.0f;

		// timeout deltatime
		private float _jumpTimeoutDelta;
		private float _fallTimeoutDelta;

#if ENABLE_INPUT_SYSTEM
		private PlayerInput _playerInput;
#endif
		private CharacterController _controller;
		private StarterAssetsInputs _input;
		private GameObject _mainCamera;

		private const float _threshold = 0.01f;

		private bool IsCurrentDeviceMouse
		{
			get
			{
#if ENABLE_INPUT_SYSTEM
				return _playerInput.currentControlScheme == "KeyboardMouse";
#else
				return false;
#endif
			}
		}

		private void Awake()
		{
			if (_mainCamera == null)
			{
				_mainCamera = GameObject.FindGameObjectWithTag("MainCamera");
			}
		}

		private void Start()
		{
			_controller = GetComponent<CharacterController>();
			_input = GetComponent<StarterAssetsInputs>();
#if ENABLE_INPUT_SYSTEM
			_playerInput = GetComponent<PlayerInput>();
#else
			Debug.LogError("Starter Assets package is missing dependencies. Please use Tools/Starter Assets/Reinstall Dependencies to fix it");
#endif

			_standingHeight = _controller.height;
			_standingCenter = _controller.center;

			_targetYaw = transform.eulerAngles.y;
			_currentYaw = _targetYaw;

			if (CinemachineCameraTarget != null)
			{
				_cameraRootInitialLocalPos = CinemachineCameraTarget.transform.localPosition;

				float initialPitch = CinemachineCameraTarget.transform.localEulerAngles.x;
				if (initialPitch > 180f) initialPitch -= 360f;
				_targetPitch = initialPitch;
				_currentPitch = initialPitch;
			}

			_jumpTimeoutDelta = JumpTimeout;
			_fallTimeoutDelta = FallTimeout;
		}

		private void Update()
		{
			HandleCrouch();
			JumpAndGravity();
			GroundedCheck();
			Move();
		}

		private void LateUpdate()
		{
			CameraRotation();
			UpdateCameraBob();
		}

		private void HandleCrouch()
		{
			if (_forceCrouch)
			{
				_isCrouching = true;
			}
			else if (!EnableCrouch)
			{
				_isCrouching = false;
				_crouchToggled = false;
			}
			else
			{
				bool wantsToCrouch = _isCrouching;

#if ENABLE_INPUT_SYSTEM
				if (Keyboard.current != null)
				{
					if (ToggleCrouch)
					{
						if (Keyboard.current[CrouchKey].wasPressedThisFrame)
						{
							_crouchToggled = !_crouchToggled;
						}
						wantsToCrouch = _crouchToggled;
					}
					else
					{
						wantsToCrouch = Keyboard.current[CrouchKey].isPressed;
					}
				}
#else
				if (ToggleCrouch)
				{
					if (Input.GetKeyDown(CrouchKey))
					{
						_crouchToggled = !_crouchToggled;
					}
					wantsToCrouch = _crouchToggled;
				}
				else
				{
					wantsToCrouch = Input.GetKey(CrouchKey);
				}
#endif

				if (wantsToCrouch)
				{
					_isCrouching = true;
				}
				else if (_isCrouching && CanStandUp())
				{
					_isCrouching = false;
				}
			}

			float minHeight = _controller.radius * 2.0f;
			float targetHeight = _isCrouching
				? Mathf.Clamp(CrouchHeight, minHeight, _standingHeight)
				: _standingHeight;

			float smoothFactor = 1f - Mathf.Exp(-CrouchTransitionSpeed * Time.deltaTime);
			_controller.height = Mathf.Lerp(_controller.height, targetHeight, smoothFactor);

			if (Mathf.Abs(_controller.height - targetHeight) < 0.005f)
			{
				_controller.height = targetHeight;
			}

			float localBottomY = _standingCenter.y - (_standingHeight * 0.5f);
			Vector3 newCenter = _standingCenter;
			newCenter.y = localBottomY + (_controller.height * 0.5f);
			_controller.center = newCenter;
		}

		private bool CanStandUp()
		{
			float heightDelta = _standingHeight - _controller.height;
			if (heightDelta <= 0.01f) return true;

			float maxHorizontalScale = Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
			float worldRadius = _controller.radius * maxHorizontalScale * 0.9f;

			float localBottomY = _standingCenter.y - (_standingHeight * 0.5f);
			Vector3 currentTopWorld = transform.TransformPoint(new Vector3(_standingCenter.x, localBottomY + _controller.height, _standingCenter.z));
			Vector3 standingTopWorld = transform.TransformPoint(new Vector3(_standingCenter.x, localBottomY + _standingHeight, _standingCenter.z));

			Vector3 point0 = currentTopWorld - Vector3.up * worldRadius;
			Vector3 point1 = standingTopWorld - Vector3.up * worldRadius;
			if (point1.y < point0.y) point1.y = point0.y;

			Collider[] overlaps = Physics.OverlapCapsule(point0, point1, worldRadius, ~0, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < overlaps.Length; i++)
			{
				if (!overlaps[i].transform.IsChildOf(transform))
				{
					return false;
				}
			}

			return true;
		}

		private void GroundedCheck()
		{
			Vector3 spherePosition = new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z);
			Grounded = Physics.CheckSphere(spherePosition, GroundedRadius, GroundLayers, QueryTriggerInteraction.Ignore);
		}

		private void CameraRotation()
		{
			// Блокуємо поворот камери під час взлому скрині
			if (_forceCrouch) return;

			bool hasInput = IsCurrentDeviceMouse
				? _input.look.sqrMagnitude > 0f
				: _input.look.sqrMagnitude >= _threshold;

			if (hasInput)
			{
				float deltaTimeMultiplier = IsCurrentDeviceMouse ? 1.0f : Time.deltaTime;

				_targetPitch += _input.look.y * RotationSpeed * deltaTimeMultiplier;
				_targetYaw += _input.look.x * RotationSpeed * deltaTimeMultiplier;

				_targetPitch = ClampAngle(_targetPitch, BottomClamp, TopClamp);
			}

			if (CameraSmoothTime > 0f)
			{
				_currentPitch = Mathf.SmoothDamp(_currentPitch, _targetPitch, ref _pitchVelocity, CameraSmoothTime);
				_currentYaw = Mathf.SmoothDamp(_currentYaw, _targetYaw, ref _yawVelocity, CameraSmoothTime);
			}
			else
			{
				_currentPitch = _targetPitch;
				_currentYaw = _targetYaw;
			}

			if (_currentYaw > 360f && _targetYaw > 360f)
			{
				_currentYaw -= 360f;
				_targetYaw -= 360f;
			}
			else if (_currentYaw < -360f && _targetYaw < -360f)
			{
				_currentYaw += 360f;
				_targetYaw += 360f;
			}

			CinemachineCameraTarget.transform.localRotation = Quaternion.Euler(_currentPitch, 0.0f, 0.0f);
			transform.rotation = Quaternion.Euler(0.0f, _currentYaw, 0.0f);
		}

		private void UpdateCameraBob()
		{
			if (CinemachineCameraTarget == null) return;

			float crouchDrop = _standingHeight - _controller.height;
			Vector3 targetLocalPos = _cameraRootInitialLocalPos - new Vector3(0.0f, crouchDrop, 0.0f);

			if (EnableCameraBob && (Grounded || _controller.isGrounded) && _speed > 0.1f)
			{
				bool isSprinting = _input.sprint && !_isCrouching && _input.move != Vector2.zero;
				float referenceSpeed = _isCrouching ? MoveSpeed * CrouchSpeedMultiplier : MoveSpeed;
				float speedRatio = Mathf.Clamp01(_speed / Mathf.Max(referenceSpeed, 0.01f));

				float frequency = isSprinting ? SprintBobFrequency : WalkBobFrequency;
				float amplitude = (isSprinting ? SprintBobAmplitude : WalkBobAmplitude) * speedRatio;

				if (_isCrouching)
				{
					frequency *= 0.75f;
					amplitude *= 0.6f;
				}

				_bobTimer += Time.deltaTime * frequency;
				if (_bobTimer > Mathf.PI * 4f) _bobTimer -= Mathf.PI * 4f;

				float offsetY = Mathf.Sin(_bobTimer) * amplitude;
				float offsetX = Mathf.Sin(_bobTimer * 0.5f) * (amplitude * 0.5f);

				targetLocalPos += new Vector3(offsetX, offsetY, 0.0f);
			}
			else
			{
				_bobTimer = 0.0f;
			}

			float smoothFactor = 1f - Mathf.Exp(-BobSmoothness * Time.deltaTime);
			CinemachineCameraTarget.transform.localPosition = Vector3.Lerp(
				CinemachineCameraTarget.transform.localPosition,
				targetLocalPos,
				smoothFactor
			);
		}

		private void Move()
		{
			Vector2 moveInput = _forceCrouch ? Vector2.zero : _input.move;

			float targetSpeed = _isCrouching
				? MoveSpeed * CrouchSpeedMultiplier
				: (_input.sprint ? SprintSpeed : MoveSpeed);

			if (moveInput == Vector2.zero) targetSpeed = 0.0f;

			float inputMagnitude = _input.analogMovement ? moveInput.magnitude : 1f;

			Vector3 localVelocity = transform.InverseTransformDirection(_currentHorizontalVelocity);
			localVelocity.y = 0.0f;

			Vector3 localTargetVelocity = Vector3.zero;
			if (moveInput != Vector2.zero)
			{
				Vector3 localInputDir = new Vector3(moveInput.x, 0.0f, moveInput.y).normalized;
				localTargetVelocity = localInputDir * (targetSpeed * inputMagnitude);
			}

			localVelocity.x = UpdateHorizontalAxis(localVelocity.x, localTargetVelocity.x, targetSpeed);
			localVelocity.z = UpdateHorizontalAxis(localVelocity.z, localTargetVelocity.z, targetSpeed);

			_currentHorizontalVelocity = transform.TransformDirection(localVelocity);
			_currentHorizontalVelocity.y = 0.0f;

			_speed = _currentHorizontalVelocity.magnitude;

			_controller.Move((_currentHorizontalVelocity + new Vector3(0.0f, _verticalVelocity, 0.0f)) * Time.deltaTime);
		}

		private float UpdateHorizontalAxis(float currentVel, float targetVel, float maxSpeed)
		{
			bool isCounterStrafing = Mathf.Abs(targetVel) > 0.01f
				&& Mathf.Abs(currentVel) > 0.05f
				&& Mathf.Sign(targetVel) != Mathf.Sign(currentVel);

			if (isCounterStrafing)
			{
				float brakeStep = Mathf.Max(maxSpeed, 1.0f) * CounterStrafeStrength * Time.deltaTime;
				return Mathf.MoveTowards(currentVel, 0.0f, brakeStep);
			}

			float rate = Mathf.Abs(targetVel) > 0.01f ? SpeedChangeRate : MoveDeceleration;
			float smoothFactor = 1f - Mathf.Exp(-rate * Time.deltaTime);
			float nextVel = Mathf.Lerp(currentVel, targetVel, smoothFactor);

			if (Mathf.Abs(targetVel) <= 0.01f && Mathf.Abs(nextVel) < 0.05f)
			{
				return 0.0f;
			}

			return nextVel;
		}

		private void JumpAndGravity()
		{
			float effectiveGravity = (AutoJumpGravity && JumpHeight > 0.01f && JumpTimeToApex > 0.01f)
				? -(2.0f * JumpHeight) / (JumpTimeToApex * JumpTimeToApex)
				: Gravity;

			if (Grounded)
			{
				_fallTimeoutDelta = FallTimeout;

				if (_verticalVelocity < 0.0f)
				{
					_verticalVelocity = -2f;
				}

				if (!_forceCrouch && _input.jump && _jumpTimeoutDelta <= 0.0f)
				{
					_verticalVelocity = Mathf.Sqrt(JumpHeight * -2f * effectiveGravity);
				}

				if (_jumpTimeoutDelta >= 0.0f)
				{
					_jumpTimeoutDelta -= Time.deltaTime;
				}
			}
			else
			{
				_jumpTimeoutDelta = JumpTimeout;

				if (_fallTimeoutDelta >= 0.0f)
				{
					_fallTimeoutDelta -= Time.deltaTime;
				}

				_input.jump = false;
			}

			float appliedGravity = _verticalVelocity < 0.0f ? effectiveGravity * FallGravityMultiplier : effectiveGravity;

			if (_verticalVelocity > -_terminalVelocity)
			{
				_verticalVelocity += appliedGravity * Time.deltaTime;
			}
		}

		private static float ClampAngle(float lfAngle, float lfMin, float lfMax)
		{
			if (lfAngle < -360f) lfAngle += 360f;
			if (lfAngle > 360f) lfAngle -= 360f;
			return Mathf.Clamp(lfAngle, lfMin, lfMax);
		}

		private void OnDrawGizmosSelected()
		{
			Color transparentGreen = new Color(0.0f, 1.0f, 0.0f, 0.35f);
			Color transparentRed = new Color(1.0f, 0.0f, 0.0f, 0.35f);

			if (Grounded) Gizmos.color = transparentGreen;
			else Gizmos.color = transparentRed;

			Gizmos.DrawSphere(new Vector3(transform.position.x, transform.position.y - GroundedOffset, transform.position.z), GroundedRadius);
		}
	}
}