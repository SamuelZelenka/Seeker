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

	[SerializeField]
	private float _vaultDuration = 0.45f;

	public float VaultDuration => _vaultDuration;

	[SerializeField]
	private AnimationCurve _vaultSpeed;

	public float VaultProgress(float normalizedTime)
	{
		if (_vaultSpeed == null || _vaultSpeed.length == 0)
			return Mathf.Clamp01(normalizedTime);

		float traveled = IntegrateVaultSpeed(normalizedTime);
		float total = IntegrateVaultSpeed(1f);
		if (total <= 0.0001f)
			return Mathf.Clamp01(normalizedTime);

		return Mathf.Clamp01(traveled / total);
	}

	float IntegrateVaultSpeed(float normalizedTime)
	{
		normalizedTime = Mathf.Clamp01(normalizedTime);
		if (normalizedTime <= 0f)
			return 0f;

		const int steps = 24;
		float step = normalizedTime / steps;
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
}