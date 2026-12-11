using UnityEngine;

public class DefaultState : ControllerState
{
	private float _lastGroundTime = 0;
	public DefaultState(ControllerStateArgs args) : base(args)
	{
		moveInfo = args.moveInfo;
		Setup();
	}

	protected virtual void Setup()
	{
		earlyActions.Add(Move);
		earlyActions.Add(UpdateGravity);
		actions.Add(Jump);
		actions.Add(Crouch);
		actions.Add(UpdateCrouching);
        actions.Add(NextSkill);
		actions.Add(PreviousSkill);
		lateActions.Add(Friction);
		lateActions.Add(MoveCharacter);
	}

	public override void Move()
	{
		float hInput = moveInfo.HorizontalInput;
		float vInput = moveInfo.VerticalInput;

		Transform playerTrans = playerController.transform;
		Vector3 inputDir = playerTrans.right * hInput * characterConfig.SidewaysMultiplier;

		var verticalMultiplier = vInput >= 0 ? characterConfig.ForwardMultiplier : characterConfig.BackwardMultiplier;
		inputDir += playerTrans.forward * vInput * verticalMultiplier;

		var controllerState = playerController.currentControllerState;
		var moveSpeedMultiplier = controllerState.GetSpeedMultiplier(moveInfo, characterConfig);

		var xSpeed = inputDir.x * moveSpeedMultiplier;
		var zSpeed = inputDir.z * moveSpeedMultiplier;

		if (moveInfo.IsGrounded)
		{
			xSpeed *= characterConfig.GroundAcceleration;
			zSpeed *= characterConfig.GroundAcceleration;
		}
        else
        {
			xSpeed *= characterConfig.AirAcceleration;
			zSpeed *= characterConfig.AirAcceleration;
		}

		var normalizedHorizontalSpeed = new Vector2(xSpeed, zSpeed);

		playerController.velocity.x += normalizedHorizontalSpeed.x * Time.deltaTime;
		playerController.velocity.z += normalizedHorizontalSpeed.y * Time.deltaTime;

		Vector3 horizontal = new Vector3(playerController.velocity.x, 0f, playerController.velocity.z);
		float maxSpeed = characterConfig.MaxGroundSpeed * moveSpeedMultiplier;
		if (horizontal.sqrMagnitude > maxSpeed * maxSpeed)
		{
			horizontal = horizontal.normalized * maxSpeed;
			playerController.velocity.x = horizontal.x;
			playerController.velocity.z = horizontal.z;
		}
	}

	public override void Jump()
	{
		bool allowJump = Time.time - _lastGroundTime <= characterConfig.JumpGracePeriod;

		if (moveInfo.JumpPressed)
		{
			if (playerController.IsFacingLedge)
			{
				var vaultState = playerController.SetControllerState<VaultState>();
				Vector3 target = playerController.Ledge + Vector3.up * (characterController.height * 0.5f + 0.05f);
				vaultState.Begin(target);
				return;
			}
			if (allowJump)
			{
				// NegativeInfinity consumes the coyote window. Positive infinity would
				// still pass the grace check, because Time.time minus infinity is negative.
				_lastGroundTime = float.NegativeInfinity;
				playerController.velocity.y = characterConfig.JumpImpulse;
			}
		}
	}

	public override float GetSpeedMultiplier(MoveInfo moveInfo, CharacterConfig CharConfig)
	{
		float moveSpeedMultiplier = moveInfo.IsRunning ? CharConfig.RunSpeedMultiplier : CharConfig.WalkSpeedMultiplier;
		moveSpeedMultiplier = moveInfo.CrouchingInput > 0 ? CharConfig.CrouchSpeedMultiplier : moveSpeedMultiplier;
		return moveSpeedMultiplier;
	}

	private void UpdateGravity()
	{
		// A jump step is shorter than the skin width, so isGrounded can stay true.
		// Gravity still has to pull that impulse back down.
		bool rising = playerController.velocity.y > 0f;
		var enableGravity = (!characterController.isGrounded || rising) && !moveInfo.IsClimbing;
		if (enableGravity)
		{
			if (characterController.velocity.y > 0)
			{
				if (characterController.collisionFlags == CollisionFlags.Above)
				{
					playerController.velocity.y = -1f;
				}
			}
			playerController.velocity += Physics.gravity * Time.deltaTime;
		}

		moveInfo.IsGrounded = characterController.isGrounded;

		if (moveInfo.IsGrounded)
		{
			_lastGroundTime = Time.time;
		}
	}

	private void UpdateCrouching()
	{
		if (!moveInfo.IsCrouching && moveInfo.CrouchT == 0)
		{
            moveInfo.IsCrouching = false;
			return;
		}

		var dir = moveInfo.CrouchingInput > 0 ? 1 : -1;

		moveInfo.CrouchT += dir * characterConfig.CrouchTime * Time.deltaTime;
		moveInfo.CrouchT = Mathf.Clamp01(moveInfo.CrouchT);

		float minHeight = characterController.radius * 2f;
		float standHeight = Mathf.Max(characterConfig.StandHeight, minHeight);
		float crouchHeight = Mathf.Max(characterConfig.CrouchHeight, minHeight);
		var targetHeight = Mathf.Lerp(standHeight, crouchHeight, moveInfo.CrouchT);
		characterController.height = targetHeight;
	}

	private void Friction()
	{
		if (moveInfo.IsGrounded)
		{
			playerController.velocity.x = Mathf.Lerp(playerController.velocity.x, 0, characterConfig.GroundFriction * Time.deltaTime);
			playerController.velocity.z = Mathf.Lerp(playerController.velocity.z, 0, characterConfig.GroundFriction * Time.deltaTime);
		}
		else
		{
			playerController.velocity.x = Mathf.Lerp(playerController.velocity.x, 0, characterConfig.AirResistance * Time.deltaTime);
			playerController.velocity.z = Mathf.Lerp(playerController.velocity.z, 0, characterConfig.AirResistance * Time.deltaTime);
		}
	}

	protected override void MoveCharacter()
	{
		base.MoveCharacter();
		if (characterController.isGrounded && playerController.velocity.y <= 0f)
			playerController.velocity.y = 0f;
	}

	private void Crouch()
	{
		if (moveInfo.CrouchingInput > 0)
		{
			moveInfo.IsCrouching = true;
		}
		else if (moveInfo.CrouchingInput == 0)
		{
			moveInfo.IsCrouching = false;
		}
	}

	private void NextSkill()
	{
		if (Input.GetKeyDown(KeyCode.E))
		{
			skillController.NextSkill();
		}
	}

	private void PreviousSkill()
	{
		if (Input.GetKeyDown(KeyCode.Q))
		{
			skillController.PreviousSkill();
		}
	}
}
