using UnityEngine;

public class VaultState : ControllerState
{
	private Vector3 _startPos;
	private Vector3 _targetPos;
	private float _elapsed;
	private float _duration;

	public float Elapsed => _elapsed;

	public float Duration => _duration;

	public VaultState(ControllerStateArgs args) : base(args)
	{
		Setup();
	}

	private void Setup()
	{
		earlyActions.Add(Move);
	}

	public void Begin(Vector3 targetPos)
	{
		_startPos = playerController.transform.position;
		_targetPos = targetPos;
		_elapsed = 0f;
		// Duration scales with the rise so a low hop and a full-height vault share one curve.
		float rise = _targetPos.y - _startPos.y;
		_duration = characterConfig.VaultDurationForRise(rise);
		playerController.velocity = Vector3.zero;
	}

	public override float GetSpeedMultiplier(MoveInfo moveInfo, CharacterConfig CharConfig)
	{
		return CharConfig.ClimbSpeed;
	}

	public override void Move()
	{
		_elapsed += Time.deltaTime;
		float shaped = characterConfig.VaultProgress(_elapsed, _duration);
		Vector3 next = VaultPoint(shaped);
		characterController.Move(next - playerController.transform.position);

		if (_elapsed >= _duration)
			playerController.SetControllerState<DefaultState>();
	}

	// A straight lerp crosses the solid while the capsule is still below the lip.
	// Move refuses that, the missed distance piles up, and the frame the lip
	// clears dumps it all at once. Get above the ledge before moving onto it.
	Vector3 VaultPoint(float t)
	{
		float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.62f));
		float across = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t));
		float y = Mathf.Lerp(_startPos.y, _targetPos.y + characterController.skinWidth, rise);
		float settle = Mathf.InverseLerp(0.75f, 1f, across);
		y = Mathf.Lerp(y, _targetPos.y, settle);
		return new Vector3(
			Mathf.Lerp(_startPos.x, _targetPos.x, across),
			y,
			Mathf.Lerp(_startPos.z, _targetPos.z, across));
	}

	public override void Jump()
	{
	}
}
