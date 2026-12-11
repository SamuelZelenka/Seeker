using UnityEngine;

[CreateAssetMenu(menuName = "CharacterConfig/Character Config", fileName = "New Character Config")]
public class CharacterConfig : ScriptableObject
{
	[Header("External Forces")]
	[SerializeField]
	private float _airResistance;

	public float AirResistance => _airResistance;

	[SerializeField]
	private float _groundFriction;

	public float GroundFriction => _groundFriction;

	[Header("Acceleration")]
	[SerializeField]
	private float _airAcceleration;

	public float AirAcceleration => _airAcceleration;

	[SerializeField]
	private float _groundAcceleration;

	public float GroundAcceleration => _groundAcceleration;

	[Header("Jump")]
	[SerializeField]
	private float _jumpImpulse;

	public float JumpImpulse => _jumpImpulse;

	[SerializeField]
	private float _jumpGracePeriod;

	public float JumpGracePeriod => _jumpGracePeriod;

	[Header("Directional Multiplier")]
	[SerializeField]
	[Range(0.1f, 1f)]
	private float _forwardMultiplier;

	public float ForwardMultiplier => _forwardMultiplier;

	[SerializeField]
	[Range(0.1f, 1f)]
	private float _backwardMultiplier;

	public float BackwardMultiplier => _backwardMultiplier;

	[SerializeField]
	[Range(0.1f, 1f)]
	private float _sidewaysMultiplier;

	public float SidewaysMultiplier => _sidewaysMultiplier;

	[Header("Scaling")]
	[SerializeField]
	[Range(0.1f, 2)]
	private float radius;
	public float Radius => radius;

	[SerializeField]
	[Range(0.1f, 2f)]
	private float _standHeight;

	public float StandHeight => _standHeight;

	[SerializeField]
	[Range(0.1f, 2f)]
	private float _crouchHeight;

	public float CrouchHeight => _crouchHeight;

	[Header("Speed")]
	[SerializeField]
	private float _runSpeedMultiplier = 2f;

	public float RunSpeedMultiplier => _runSpeedMultiplier;

	[SerializeField]
	private float _crouchSpeedMultiplier = 0.8f;

	public float CrouchSpeedMultiplier => _crouchSpeedMultiplier;

	[SerializeField]
	private float _crouchTime;

	public float CrouchTime => _crouchTime;


	[SerializeField]
	private float _walkSpeedMultiplier = 1f;

	public float WalkSpeedMultiplier => _walkSpeedMultiplier;

	[Header("Speed Limit")]
	[SerializeField]
	private float _maxGroundSpeed = 2.5f;

	public float MaxGroundSpeed => _maxGroundSpeed;

	[Header("Climbing")]

	[SerializeField]
	private float _climbSpeedMultiplier = 1f;

	public float ClimbSpeedMultiplier => _climbSpeedMultiplier;

	public float ClimbSpeed => _climbSpeedMultiplier;

	[Header("Vault")]
	[SerializeField]
	private AnimationCurve _vaultSpeed;

	[SerializeField]
	private float _vaultMinSpeed = 0.8f;

	[SerializeField]
	private float _vaultMaxSpeed = 1.6f;

	[SerializeField]
	private float _vaultCameraLift = 0.04f;

	[SerializeField]
	private float _vaultCameraPush = 0.025f;

	[SerializeField]
	private float _vaultCameraPitch = 3.5f;

	[SerializeField]
	private float _vaultCameraSmooth = 0.18f;

	public float VaultCameraLift => _vaultCameraLift;

	public float VaultCameraPush => _vaultCameraPush;

	public float VaultCameraPitch => _vaultCameraPitch;

	public float VaultCameraSmooth => _vaultCameraSmooth;

	public float VaultCurveDuration
	{
		get
		{
			if (_vaultSpeed == null || _vaultSpeed.length == 0)
				return 0.01f;

			return Mathf.Max(0.01f, _vaultSpeed.keys[_vaultSpeed.length - 1].time);
		}
	}

	// Short hops play the speed curve quickly. A rise near stand height uses the
	// slow end so a tall vault does not snap over the lip.
	public float VaultDurationForRise(float rise)
	{
		const float shortest = 0.3f;
		float tall = Mathf.Max(shortest + 0.01f, StandHeight);
		float height = Mathf.InverseLerp(shortest, tall, Mathf.Max(0f, rise));
		float slow = Mathf.Max(0.01f, _vaultMinSpeed);
		float fast = Mathf.Max(0.01f, _vaultMaxSpeed);
		float speed = Mathf.Lerp(fast, slow, height);
		return VaultCurveDuration / speed;
	}

	public float VaultProgress(float elapsed, float duration)
	{
		float curveDuration = VaultCurveDuration;
		float span = Mathf.Max(0.01f, duration);
		if (_vaultSpeed == null || _vaultSpeed.length == 0)
			return Mathf.Clamp01(elapsed / span);

		float curveTime = curveDuration * Mathf.Clamp01(elapsed / span);
		float traveled = IntegrateVaultSpeed(curveTime);
		float total = IntegrateVaultSpeed(curveDuration);
		if (total <= 0.0001f)
			return Mathf.Clamp01(elapsed / span);

		return Mathf.Clamp01(traveled / total);
	}

	// How far the speed curve sits above a straight ramp from its first key to its
	// last. Peaks mid-vault nudge the camera; the ends stay still.
	public float VaultCameraFlourish(float elapsed, float duration)
	{
		if (_vaultSpeed == null || _vaultSpeed.length == 0)
			return 0f;

		float u = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration));
		float start = _vaultSpeed.keys[0].value;
		float end = _vaultSpeed.keys[_vaultSpeed.length - 1].value;
		float sample = u <= 0f || u >= 1f
			? Mathf.Lerp(start, end, u)
			: _vaultSpeed.Evaluate(VaultCurveDuration * u);
		return sample - Mathf.Lerp(start, end, u);
	}

	float IntegrateVaultSpeed(float time)
	{
		float duration = VaultCurveDuration;
		time = Mathf.Clamp(time, 0f, duration);
		if (time <= 0f)
			return 0f;

		const int steps = 32;
		float step = time / steps;
		float sum = 0f;
		float previous = _vaultSpeed.Evaluate(0f);
		for (int i = 1; i <= steps; i++)
		{
			float sample = _vaultSpeed.Evaluate(i * step);
			sum += (previous + sample) * 0.5f * step;
			previous = sample;
		}

		return sum;
	}

	[Range(0,180)]
	[SerializeField]
	private float _LedgeDetectionAngle;
	public float LedgeDetectionAngle => _LedgeDetectionAngle;

	[SerializeField]
	private float _ledgeDetectionRange;
	public float LedgeDetectionRange => _ledgeDetectionRange;

	[Header("Camera Steps")]
	[SerializeField]
	private float _bobSneakAmplitude = 0.003f;
	public float BobSneakAmplitude => _bobSneakAmplitude;

	[SerializeField]
	private float _bobWalkAmplitude = 0.006f;
	public float BobWalkAmplitude => _bobWalkAmplitude;

	[SerializeField]
	private float _bobRunAmplitude = 0.011f;
	public float BobRunAmplitude => _bobRunAmplitude;

	[SerializeField]
	private float _bobSneakStride = 1.8f;
	public float BobSneakStride => _bobSneakStride;

	[SerializeField]
	private float _bobWalkStride = 2.6f;
	public float BobWalkStride => _bobWalkStride;

	[SerializeField]
	private float _bobRunStride = 3.4f;
	public float BobRunStride => _bobRunStride;

	[SerializeField]
	private float _bobSideways = 0.4f;
	public float BobSideways => _bobSideways;

	[SerializeField]
	private float _bobSneakRoll = 0.6f;
	public float BobSneakRoll => _bobSneakRoll;

	[SerializeField]
	private float _bobWalkRoll = 1.2f;
	public float BobWalkRoll => _bobWalkRoll;

	[SerializeField]
	private float _bobRunRoll = 2f;
	public float BobRunRoll => _bobRunRoll;

	[SerializeField]
	private float _bobClimbAmplitude = 0.006f;
	public float BobClimbAmplitude => _bobClimbAmplitude;

	[Header("Camera Jump And Fall")]
	[SerializeField]
	private float _bobJumpLift = 0.025f;
	public float BobJumpLift => _bobJumpLift;

	[SerializeField]
	private float _bobJumpPitch = 1.1f;
	public float BobJumpPitch => _bobJumpPitch;

	[SerializeField]
	private float _bobFallDrop = 0.055f;
	public float BobFallDrop => _bobFallDrop;

	[SerializeField]
	private float _bobFallPitch = 3.2f;
	public float BobFallPitch => _bobFallPitch;

	[SerializeField]
	private float _bobFallSmoothTime = 0.18f;
	public float BobFallSmoothTime => _bobFallSmoothTime;

	[SerializeField]
	private float _bobLandPunch = 0.0032f;
	public float BobLandPunch => _bobLandPunch;

	[SerializeField]
	private float _bobLandRecovery = 0.18f;
	public float BobLandRecovery => _bobLandRecovery;

	[Header("Camera Turning")]
	[SerializeField]
	private float _bobTurnYaw = 0.014f;
	public float BobTurnYaw => _bobTurnYaw;

	[SerializeField]
	private float _bobTurnYawLimit = 4.5f;
	public float BobTurnYawLimit => _bobTurnYawLimit;

	[SerializeField]
	private float _bobTurnRoll = 0.01f;
	public float BobTurnRoll => _bobTurnRoll;

	[SerializeField]
	private float _bobTurnRollLimit = 3.5f;
	public float BobTurnRollLimit => _bobTurnRollLimit;

	[SerializeField]
	private float _bobTurnSmoothTime = 0.09f;
	public float BobTurnSmoothTime => _bobTurnSmoothTime;

	[Header("Camera Sudden Stop")]
	[SerializeField]
	private float _bobStopSpeedDrop = 1.8f;
	public float BobStopSpeedDrop => _bobStopSpeedDrop;

	[SerializeField]
	private float _bobStopDistance = 0.016f;
	public float BobStopDistance => _bobStopDistance;

	[SerializeField]
	private float _bobStopDistanceLimit = 0.075f;
	public float BobStopDistanceLimit => _bobStopDistanceLimit;

	[SerializeField]
	private float _bobStopPitch = 42f;
	public float BobStopPitch => _bobStopPitch;

	[SerializeField]
	private float _bobStopReturnTime = 0.22f;
	public float BobStopReturnTime => _bobStopReturnTime;

	[Header("Camera Acceleration")]
	[SerializeField]
	private float _bobAccelPitch = 0.008f;
	public float BobAccelPitch => _bobAccelPitch;

	[SerializeField]
	private float _bobAccelLimit = 1.2f;
	public float BobAccelLimit => _bobAccelLimit;
}