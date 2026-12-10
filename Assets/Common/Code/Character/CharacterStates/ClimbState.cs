using UnityEngine;

public class ClimbState : ControllerState
{
	public ClimbState(ControllerStateArgs args) : base(args)
	{
		Setup();
	}

	private void Setup()
	{
		earlyActions.Add(Move);
		actions.Add(Jump);
		lateActions.Add(MoveCharacter);
	}

	public override float GetSpeedMultiplier(MoveInfo moveInfo, CharacterConfig CharConfig)
	{
		return CharConfig.ClimbSpeed;
	}

	public override void Move()
	{
		Collider volume = playerController.CurrentClimbVolume;
		if (volume == null || !TryGetClimbFrame(volume, out Vector3 origin, out Vector3 normal, out Vector3 across, out Vector3 up, out Vector2 halfSize))
		{
			playerController.LeaveClimb(false);
			return;
		}

		playerController.SetClimbNormal(normal);

		float speed = characterConfig.ClimbSpeed;
		Vector3 wish = across * moveInfo.HorizontalInput + up * moveInfo.VerticalInput;
		if (wish.sqrMagnitude > 1f)
			wish.Normalize();

		Vector3 desired = playerController.transform.position + wish * speed * Time.deltaTime;
		Vector3 offset = desired - origin;
		float upDist = Vector3.Dot(offset, up);
		float acrossDist = Vector3.Dot(offset, across);

		bool pastEnd = upDist > halfSize.y || upDist < -halfSize.y;
		if (pastEnd)
		{
			float direction = Mathf.Sign(moveInfo.VerticalInput);
			playerController.velocity = up * direction * speed;
			playerController.LeaveClimb(false);
			return;
		}

		acrossDist = Mathf.Clamp(acrossDist, -halfSize.x, halfSize.x);
		Vector3 stuck = origin + up * upDist + across * acrossDist;
		Vector3 delta = stuck - playerController.transform.position;
		playerController.velocity = delta / Mathf.Max(Time.deltaTime, 0.0001f);
	}

	public override void Jump()
	{
		if (!moveInfo.JumpPressed)
			return;

		moveInfo.JumpPressed = false;
		playerController.velocity = playerController.ClimbNormal * characterConfig.JumpImpulse;
		playerController.LeaveClimb(true);
	}

	private bool TryGetClimbFrame(Collider volume, out Vector3 origin, out Vector3 normal, out Vector3 across, out Vector3 up, out Vector2 halfSize)
	{
		origin = volume.bounds.center;
		normal = Vector3.forward;
		across = Vector3.right;
		up = Vector3.up;
		halfSize = Vector2.one;

		BoxCollider box = volume as BoxCollider;
		if (box == null)
			return false;

		Transform ladder = box.transform;
		Vector3 scale = new Vector3(Mathf.Abs(ladder.lossyScale.x), Mathf.Abs(ladder.lossyScale.y), Mathf.Abs(ladder.lossyScale.z));
		Vector3 size = Vector3.Scale(box.size, scale);
		Vector3[] axes = { ladder.right, ladder.up, ladder.forward };
		float[] lengths = { size.x, size.y, size.z };

		int thin = 0;
		for (int i = 1; i < 3; i++)
		{
			if (lengths[i] < lengths[thin])
				thin = i;
		}

		origin = ladder.TransformPoint(box.center);
		normal = axes[thin];
		if (Vector3.Dot(playerController.transform.position - origin, normal) < 0f)
			normal = -normal;
		normal.Normalize();

		int otherA = (thin + 1) % 3;
		int otherB = (thin + 2) % 3;
		Vector3 axisA = axes[otherA].normalized;
		Vector3 axisB = axes[otherB].normalized;
		bool aIsUp = Mathf.Abs(Vector3.Dot(axisA, Vector3.up)) >= Mathf.Abs(Vector3.Dot(axisB, Vector3.up));
		Vector3 upAxis = aIsUp ? axisA : axisB;
		float upLength = aIsUp ? lengths[otherA] : lengths[otherB];
		float acrossLength = aIsUp ? lengths[otherB] : lengths[otherA];
		if (Vector3.Dot(upAxis, Vector3.up) < 0f)
			upAxis = -upAxis;

		across = Vector3.Cross(normal, upAxis).normalized;
		up = Vector3.Cross(across, normal).normalized;
		halfSize = new Vector2(acrossLength * 0.5f, upLength * 0.5f);
		return across.sqrMagnitude > 0.5f && up.sqrMagnitude > 0.5f;
	}
}
