using UnityEngine;

public class VaultState : ControllerState
{
	private Vector3 _startPos;
	private Vector3 _targetPos;
	private float _elapsed;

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
		playerController.velocity = Vector3.zero;
	}

	public override float GetSpeedMultiplier(MoveInfo moveInfo, CharacterConfig CharConfig)
	{
		return CharConfig.ClimbSpeed;
	}

	public override void Move()
	{
		_elapsed += Time.deltaTime;
		float duration = Mathf.Max(0.01f, characterConfig.VaultDuration);
		float t = Mathf.Clamp01(_elapsed / duration);
		float shaped = characterConfig.VaultProgress(t);
		Vector3 next = Vector3.Lerp(_startPos, _targetPos, shaped);
		Vector3 delta = next - playerController.transform.position;
		characterController.Move(delta);

		if (t >= 1f)
			playerController.SetControllerState<DefaultState>();
	}

	public override void Jump()
	{
	}
}
