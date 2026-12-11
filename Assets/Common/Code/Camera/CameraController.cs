using UnityEngine;

public class CameraController : MonoBehaviour
{
	[SerializeField]
	private GameObject _player;

	[SerializeField]
	private Transform _cameraParent;

	[SerializeField]
	private float _mouseSensitivity;

	[SerializeField]
	private Vector3 _offset;

	private float _verticalRotation;

	[SerializeField]
	private Animator _animator;

	private PlayerController _playerController;
	private CharacterController _characterController;
	private CharacterConfig _config;
	private float _standHeight = 1.8f;
	private float _bobPhase;
	private float _landPunch;
	private bool _wasGrounded = true;
	private bool _hasLastVelocity;
	private Vector3 _lastVelocity;
	private float _lastYaw;
	private Vector3 _reactionOffset;
	private Vector3 _reactionEuler;
	private Vector3 _offsetSmooth;
	private Vector3 _eulerSmooth;
	private Vector3 _stopKick;
	private Vector3 _stopKickVelocity;
	private float _stopPitch;
	private float _stopPitchVelocity;
	private float _turnYaw;
	private float _turnRoll;
	private float _turnYawVelocity;
	private float _turnRollVelocity;
	private float _fallOffset;
	private float _fallPitch;
	private float _fallOffsetVelocity;
	private float _fallPitchVelocity;
	private float _vaultLift;
	private float _vaultPush;
	private float _vaultPitch;
	private float _vaultLiftVelocity;
	private float _vaultPushVelocity;
	private float _vaultPitchVelocity;
	private float _vaultExitGrace;
	private float _ungroundedTime;

	private void Start()
	{
		Cursor.lockState = CursorLockMode.Locked;
		_playerController = _player.GetComponent<PlayerController>();
		_characterController = _player.GetComponent<CharacterController>();
		if (_playerController != null)
			_config = _playerController.Config;
		if (_characterController != null)
			_standHeight = _characterController.height;
		if (_player != null)
			_lastYaw = _player.transform.eulerAngles.y;

		// The authored bob clip and the legacy Animation would overwrite the
		// procedural offsets written in LateUpdate.
		if (_animator != null)
			_animator.enabled = false;

		Animation legacy = _cameraParent.GetComponent<Animation>();
		if (legacy != null)
			legacy.enabled = false;
	}

	private void LateUpdate()
	{
		if (Input.GetKeyDown(KeyCode.Escape))
			Cursor.lockState = Cursor.lockState == CursorLockMode.None ? CursorLockMode.Locked : CursorLockMode.None;

		float mouseX = Input.GetAxis("Mouse X") * _mouseSensitivity;
		float mouseY = Input.GetAxis("Mouse Y") * _mouseSensitivity;

		_verticalRotation -= mouseY;
		_verticalRotation = Mathf.Clamp(_verticalRotation, -90, 90);
		_player.transform.Rotate(Vector3.up * mouseX);

		EvaluateMotionBob(out Vector3 bobPosition, out Vector3 bobEuler);
		_cameraParent.localRotation = Quaternion.Euler(_verticalRotation + bobEuler.x, bobEuler.y, bobEuler.z);
		_cameraParent.localPosition = _offset + bobPosition;

		// Ledge probes read the camera aim, so they run after this frame's look.
		if (_playerController != null)
			_playerController.UpdateLedgeDetection();
	}

	// Stacked head reactions in camera-parent local space: footsteps, a kick when
	// speed drops, lean from turning and acceleration, lift or drop in the air,
	// a punch on landing, and a flourish while vaulting.
	private void EvaluateMotionBob(out Vector3 position, out Vector3 euler)
	{
		position = Vector3.zero;
		euler = Vector3.zero;
		if (_characterController == null || _playerController == null || _config == null)
			return;

		Vector3 velocity = _playerController.velocity;
		Vector3 horizontal = new Vector3(velocity.x, 0f, velocity.z);
		float speed = horizontal.magnitude;
		bool climbing = _playerController.currentControllerState is ClimbState;
		VaultState vault = _playerController.currentControllerState as VaultState;
		bool vaulting = vault != null;
		bool crouched = _characterController.height < _standHeight * 0.75f;
		bool running = !crouched && speed > _config.MaxGroundSpeed * 1.24f;

		// isGrounded flickers for a frame at the top of a jump and on small steps.
		// Stay grounded until the body has been off the floor briefly.
		if (_characterController.isGrounded || climbing)
			_ungroundedTime = 0f;
		else
			_ungroundedTime += Time.deltaTime;
		bool grounded = _ungroundedTime <= 0f || climbing;
		bool airborne = _ungroundedTime > 0.08f && !climbing && !vaulting;

		float stride = crouched ? _config.BobSneakStride : running ? _config.BobRunStride : _config.BobWalkStride;
		float travel = climbing ? Mathf.Max(speed, Mathf.Abs(velocity.y)) : speed;
		if (!airborne && travel > 0.2f)
			_bobPhase += travel / stride * Mathf.PI * 2f * Time.deltaTime;

		// Two dips per stride. Sideways sway is one cycle, so the head rocks
		// to opposite sides on successive steps.
		float speedBlend = Mathf.Clamp01(travel / 0.7f);
		float amplitude = vaulting ? 0f : crouched ? _config.BobSneakAmplitude : running ? _config.BobRunAmplitude : _config.BobWalkAmplitude;
		float roll = crouched ? _config.BobSneakRoll : running ? _config.BobRunRoll : _config.BobWalkRoll;
		amplitude *= airborne ? 0f : speedBlend;
		float stepDip = (1f - Mathf.Cos(_bobPhase * 2f)) * 0.5f;
		Vector3 stepOffset = new Vector3(Mathf.Sin(_bobPhase) * amplitude * _config.BobSideways, -stepDip * amplitude, 0f);
		float stepRoll = -Mathf.Sin(_bobPhase) * roll * speedBlend;

		float previousVertical = _lastVelocity.y;
		Vector3 previousPlanar = new Vector3(_lastVelocity.x, 0f, _lastVelocity.z);
		Vector3 accel = Vector3.zero;
		if (_hasLastVelocity)
			accel = (velocity - _lastVelocity) / Mathf.Max(Time.deltaTime, 0.0001f);
		_lastVelocity = velocity;
		_hasLastVelocity = true;

		// A hard stop leaves the head traveling in the old direction, then eases it back.
		float previousSpeed = previousPlanar.magnitude;
		if (!vaulting && _hasLastVelocity && previousSpeed - speed > _config.BobStopSpeedDrop && previousSpeed > 0.01f)
		{
			Vector3 localDir = _player.transform.InverseTransformDirection(previousPlanar / previousSpeed);
			float kick = Mathf.Clamp((previousSpeed - speed) * _config.BobStopDistance, 0f, _config.BobStopDistanceLimit);
			_stopKick += localDir * kick;
			_stopPitch += localDir.z * kick * _config.BobStopPitch;
		}

		float stopReturn = Mathf.Max(0.01f, _config.BobStopReturnTime);
		_stopKick = Vector3.SmoothDamp(_stopKick, Vector3.zero, ref _stopKickVelocity, stopReturn);
		_stopPitch = Mathf.SmoothDamp(_stopPitch, 0f, ref _stopPitchVelocity, stopReturn);

		// Yaw lags the body so a quick turn swings the view. Roll banks into the turn.
		float yaw = _player.transform.eulerAngles.y;
		float turnRate = Mathf.DeltaAngle(_lastYaw, yaw) / Mathf.Max(Time.deltaTime, 0.0001f);
		_lastYaw = yaw;
		float turnSmooth = Mathf.Max(0.01f, _config.BobTurnSmoothTime);
		float targetTurnYaw = Mathf.Clamp(-turnRate * _config.BobTurnYaw, -_config.BobTurnYawLimit, _config.BobTurnYawLimit);
		float targetTurnRoll = Mathf.Clamp(turnRate * _config.BobTurnRoll, -_config.BobTurnRollLimit, _config.BobTurnRollLimit);
		_turnYaw = Mathf.SmoothDamp(_turnYaw, targetTurnYaw, ref _turnYawVelocity, turnSmooth);
		_turnRoll = Mathf.SmoothDamp(_turnRoll, targetTurnRoll, ref _turnRollVelocity, turnSmooth);

		Vector3 localAccel = _player.transform.InverseTransformDirection(accel);
		float accelPitch = vaulting ? 0f : Mathf.Clamp(-localAccel.z * _config.BobAccelPitch, -_config.BobAccelLimit, _config.BobAccelLimit);
		float accelRoll = vaulting ? 0f : Mathf.Clamp(-localAccel.x * _config.BobAccelPitch, -_config.BobAccelLimit, _config.BobAccelLimit);

		float fallTarget = 0f;
		float fallPitchTarget = 0f;
		if (airborne)
		{
			if (velocity.y > 0.5f)
			{
				float jump = Mathf.Clamp01(velocity.y / 4.5f);
				fallTarget = _config.BobJumpLift * jump;
				fallPitchTarget = -_config.BobJumpPitch * jump;
			}
			else
			{
				float fall = Mathf.Clamp01(-velocity.y / 9f);
				fallTarget = -_config.BobFallDrop * fall;
				fallPitchTarget = _config.BobFallPitch * fall;
			}
		}

		float fallSmooth = Mathf.Max(0.01f, _config.BobFallSmoothTime);
		_fallOffset = Mathf.SmoothDamp(_fallOffset, fallTarget, ref _fallOffsetVelocity, airborne ? fallSmooth : fallSmooth * 0.55f);
		_fallPitch = Mathf.SmoothDamp(_fallPitch, fallPitchTarget, ref _fallPitchVelocity, airborne ? fallSmooth : fallSmooth * 0.55f);

		// A vault already moves the body. A landing punch as it ends reads as a second impact.
		if (vaulting)
			_vaultExitGrace = 0.25f;
		else
			_vaultExitGrace -= Time.deltaTime;

		if (grounded && !_wasGrounded && !climbing && _vaultExitGrace <= 0f)
			_landPunch = Mathf.Clamp(-previousVertical, 0f, 16f) * _config.BobLandPunch;
		_wasGrounded = grounded;
		_landPunch = Mathf.MoveTowards(_landPunch, 0f, Time.deltaTime * Mathf.Max(0.01f, _config.BobLandRecovery));

		if (climbing)
		{
			float climb = Mathf.Clamp01(Mathf.Abs(velocity.y) / 2f);
			stepOffset.y += Mathf.Sin(_bobPhase) * _config.BobClimbAmplitude * climb;
		}

		Vector3 targetOffset = new Vector3(0f, -_landPunch, 0f);
		Vector3 targetEuler = new Vector3(accelPitch - _landPunch * 28f, 0f, accelRoll);
		_reactionOffset = Vector3.SmoothDamp(_reactionOffset, targetOffset, ref _offsetSmooth, 0.08f);
		_reactionEuler = Vector3.SmoothDamp(_reactionEuler, targetEuler, ref _eulerSmooth, 0.08f);

		float flourish = vaulting ? _config.VaultCameraFlourish(vault.Elapsed, vault.Duration) : 0f;
		float smooth = Mathf.Max(0.01f, _config.VaultCameraSmooth);
		_vaultLift = Mathf.SmoothDamp(_vaultLift, flourish * _config.VaultCameraLift, ref _vaultLiftVelocity, smooth);
		_vaultPush = Mathf.SmoothDamp(_vaultPush, flourish * _config.VaultCameraPush, ref _vaultPushVelocity, smooth);
		_vaultPitch = Mathf.SmoothDamp(_vaultPitch, -flourish * _config.VaultCameraPitch, ref _vaultPitchVelocity, smooth);

		position = stepOffset + _reactionOffset + _stopKick + new Vector3(0f, _fallOffset + _vaultLift, _vaultPush);
		euler = new Vector3(_reactionEuler.x + _fallPitch + _stopPitch + _vaultPitch, _turnYaw, stepRoll + _reactionEuler.z + _turnRoll);
	}
}
