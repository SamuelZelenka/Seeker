using UnityEngine;

public partial class PlayerController : MonoBehaviour
{
	[HideInInspector]
	public bool IsFacingLedge;

	[HideInInspector]
	public Vector3 Ledge;

	[Header("Climbing")]
	[SerializeField]
	private GameObject _ledgeMarker;

	public Collider CurrentClimbVolume => _climbVolume;
	public Vector3 ClimbNormal => _climbNormal;

	private Collider _climbVolume;
	private Vector3 _climbNormal = Vector3.back;
	private int _climbableOverlaps;
	private bool _suppressClimbEnter;
	private int _climbableLayer = -1;
	private Ray _ray;

	public void SetClimbNormal(Vector3 normal)
	{
		if (normal.sqrMagnitude > 0.0001f)
			_climbNormal = normal.normalized;
	}

	public void LeaveClimb(bool suppressReentry)
	{
		_suppressClimbEnter = suppressReentry;
		if (currentControllerState is ClimbState)
			SetControllerState<DefaultState>();
	}

	private void UpdateLedgeDetection()
	{
		Vector3 top = transform.position;
		bool climbing = currentControllerState is ClimbState;
		IsFacingLedge = !climbing && CheckFacingLedge(out top);
		if (_ledgeMarker == null)
			return;

		_ledgeMarker.SetActive(IsFacingLedge);
		if (IsFacingLedge)
			_ledgeMarker.transform.position = top;
	}

	private void SetupClimbable()
	{
		_climbableLayer = LayerMask.NameToLayer("Climbable");

		TriggerEnter += (c) =>
		{
			if (!IsClimbable(c))
				return;

			_climbableOverlaps++;
			_climbVolume = c;
			if (_suppressClimbEnter || currentControllerState is VaultState || currentControllerState is ClimbState)
				return;

			velocity = Vector3.zero;
			SetControllerState<ClimbState>();
		};

		TriggerExit += (c) =>
		{
			if (!IsClimbable(c))
				return;

			_climbableOverlaps = Mathf.Max(0, _climbableOverlaps - 1);
			if (_climbableOverlaps > 0)
				return;

			_climbVolume = null;
			_suppressClimbEnter = false;
			if (currentControllerState is ClimbState)
				SetControllerState<DefaultState>();
		};
	}

	private bool IsClimbable(Collider collider)
	{
		return collider.gameObject.layer == _climbableLayer;
	}

	private bool CheckFacingLedge(out Vector3 topPoint)
	{
		topPoint = transform.position;
		if (_cameraController == null || _characterConfig == null || _characterController == null)
			return false;

		_ray = new Ray(_cameraController.transform.position, _cameraController.transform.forward);
		float range = _characterConfig.LedgeDetectionRange;
		int mask = LayerMask.GetMask("Climbable");

		if (Vector3.Angle(_cameraController.transform.forward, _characterController.transform.forward) > _characterConfig.LedgeDetectionAngle)
			return false;

		if (!Physics.Raycast(_ray, out RaycastHit faceHit, range, mask))
			return false;

		Vector3 dropStart = faceHit.point + Vector3.up * (_characterConfig.StandHeight + 0.5f);
		float dropDistance = _characterConfig.StandHeight + 1f;
		if (!Physics.Raycast(dropStart, Vector3.down, out RaycastHit topHit, dropDistance, mask))
			return false;

		topPoint = topHit.point;
		Vector3 toTop = topPoint - transform.position;
		float horizontal = Vector3.ProjectOnPlane(toTop, Vector3.up).magnitude;
		bool inReach = horizontal <= range && toTop.y <= _characterConfig.StandHeight && toTop.y > -0.2f;
		if (!inReach)
			return false;

		Ledge = topPoint;
		return true;
	}

	private void OnDrawGizmos()
	{
		if (_characterConfig == null)
			return;

		Gizmos.DrawLine(_ray.origin, _ray.GetPoint(_characterConfig.LedgeDetectionRange));
		Gizmos.color = Color.red;
		Gizmos.DrawSphere(Ledge, 0.05f);
	}
}
