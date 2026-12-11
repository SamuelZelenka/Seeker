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
	private static readonly Collider[] OverlapBuffer = new Collider[16];
	private Vector3 _gizmoFeet;
	private Vector3 _gizmoForward;
	private float _gizmoRange;
	private float _gizmoStandHeight;
	private bool _gizmoHasTop;
	private Vector3 _gizmoTopOrigin;
	private Vector3 _gizmoTopPoint;
	private Vector3 _markerVelocity;
	private GameObject _markerQuad;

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

	// Runs from CameraController.LateUpdate so the aim matches this frame's look.
	public void UpdateLedgeDetection()
	{
		Vector3 top = transform.position;
		bool climbing = currentControllerState is ClimbState;
		IsFacingLedge = !climbing && CheckFacingLedge(out top);
		if (_ledgeMarker == null)
			return;

		if (!IsFacingLedge)
		{
			_ledgeMarker.SetActive(false);
			if (_markerQuad != null)
				_markerQuad.SetActive(false);
			_markerVelocity = Vector3.zero;
			return;
		}

		PlaceLedgeMarker(top);
	}

	private void PlaceLedgeMarker(Vector3 surface)
	{
		Transform graphic = _ledgeMarker.transform;
		if (graphic is RectTransform rect)
			rect.anchoredPosition3D = Vector3.zero;

		Transform marker = MarkerTransform(graphic);
		EnsureMarkerQuad(marker);
		if (_markerQuad != null)
			_markerQuad.SetActive(true);

		Vector3 target = surface + Vector3.up * MarkerLift(graphic);
		float gap = Vector3.Distance(marker.position, target);
		// Snap when the marker was hidden or the ledge jumped. Smooth only while it tracks one surface.
		if (!_ledgeMarker.activeSelf || gap > 0.4f)
		{
			marker.position = target;
			_markerVelocity = Vector3.zero;
			_ledgeMarker.SetActive(true);
			return;
		}

		marker.position = Vector3.SmoothDamp(marker.position, target, ref _markerVelocity, 0.08f);
	}

	private static Transform MarkerTransform(Transform graphic)
	{
		Transform marker = graphic;
		Transform current = graphic;
		while (current != null)
		{
			if (current.GetComponent<FaceCamera>() != null)
				marker = current;
			current = current.parent;
		}

		return marker;
	}

	// The marker is a UI image on a screen-space canvas, which HDRP does not draw
	// in the world. Hide that canvas and hang an unlit quad on the camera-facing root.
	private void EnsureMarkerQuad(Transform markerRoot)
	{
		if (_markerQuad != null)
			return;

		Shader shader = Shader.Find("HDRP/Unlit");
		if (shader == null)
			return;

		var image = _ledgeMarker.GetComponent<UnityEngine.UI.Image>();
		Texture texture = image != null && image.sprite != null ? image.sprite.texture : null;

		Canvas canvas = _ledgeMarker.GetComponentInParent<Canvas>();
		if (canvas != null)
			canvas.enabled = false;
		if (image != null)
			image.enabled = false;

		_markerQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
		_markerQuad.name = "LedgeMarkerQuad";
		Collider quadCollider = _markerQuad.GetComponent<Collider>();
		if (quadCollider != null)
			Destroy(quadCollider);

		_markerQuad.layer = markerRoot.gameObject.layer;
		_markerQuad.transform.SetParent(markerRoot, false);
		_markerQuad.transform.localPosition = Vector3.zero;
		_markerQuad.transform.localRotation = Quaternion.identity;
		float parentScale = Mathf.Max(0.0001f, markerRoot.lossyScale.y);
		_markerQuad.transform.localScale = Vector3.one * (0.28f / parentScale);

		var material = new Material(shader);
		material.SetColor("_UnlitColor", Color.white);
		material.SetFloat("_AlphaCutoffEnable", 1f);
		material.SetFloat("_AlphaCutoff", 0.4f);
		material.SetFloat("_Cutoff", 0.4f);
		material.EnableKeyword("_ALPHATEST_ON");
		material.SetFloat("_DoubleSidedEnable", 1f);
		material.SetInt("_CullMode", (int)UnityEngine.Rendering.CullMode.Off);
		material.SetInt("_OpaqueCullMode", (int)UnityEngine.Rendering.CullMode.Off);
		material.SetFloat("_EmissiveExposureWeight", 0f);
		if (texture != null)
		{
			material.SetTexture("_UnlitColorMap", texture);
			material.SetTexture("_MainTex", texture);
		}

		material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
		MeshRenderer renderer = _markerQuad.GetComponent<MeshRenderer>();
		renderer.sharedMaterial = material;
		renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
		renderer.receiveShadows = false;
	}

	private static float MarkerLift(Transform graphic)
	{
		const float gap = 0.03f;
		if (graphic is RectTransform rect)
			return gap + rect.rect.height * graphic.lossyScale.y * 0.5f;
		return gap + 0.1f;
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
		_gizmoHasTop = false;
		if (_characterConfig == null || _characterController == null)
			return false;

		if (!TryGetAim(out Vector3 aimOrigin, out Vector3 aimDir))
			return false;

		float range = _characterConfig.LedgeDetectionRange;
		float standHeight = _characterConfig.StandHeight;
		float bodyRadius = _characterController.radius;
		float halfHeight = _characterController.height * 0.5f;
		Vector3 feet = transform.position - Vector3.up * halfHeight;
		int mask = LayerMask.GetMask("Climbable");

		_gizmoFeet = new Vector3(aimOrigin.x, feet.y, aimOrigin.z);
		_gizmoForward = aimDir;
		_gizmoRange = range;
		_gizmoStandHeight = standHeight;

		// Probe dead ahead and at each edge of the detection cone. Keep the hit
		// closest to the aim line so a wider obstacle off to the side does not
		// steal a ledge the player is looking at.
		float halfAngle = _characterConfig.LedgeDetectionAngle * 0.5f;
		float bestLateral = float.MaxValue;
		float bestAlong = float.MaxValue;
		bool found = false;

		ConsiderDirection(feet, aimOrigin, aimDir, aimDir, range, standHeight, bodyRadius, mask, ref found, ref bestLateral, ref bestAlong, ref topPoint);
		if (halfAngle > 1f)
		{
			ConsiderDirection(feet, aimOrigin, aimDir, Quaternion.AngleAxis(halfAngle, Vector3.up) * aimDir, range, standHeight, bodyRadius, mask, ref found, ref bestLateral, ref bestAlong, ref topPoint);
			ConsiderDirection(feet, aimOrigin, aimDir, Quaternion.AngleAxis(-halfAngle, Vector3.up) * aimDir, range, standHeight, bodyRadius, mask, ref found, ref bestLateral, ref bestAlong, ref topPoint);
		}

		if (!found)
			return false;

		Ledge = topPoint;
		return true;
	}

	private bool TryGetAim(out Vector3 origin, out Vector3 direction)
	{
		Transform aim = transform;
		if (_cameraController != null)
		{
			Camera camera = _cameraController.GetComponent<Camera>();
			if (camera != null)
				aim = camera.transform;
		}
		else if (Camera.main != null)
			aim = Camera.main.transform;

		origin = aim.position;
		// Horizontal aim. Looking straight up or down falls back to body facing
		// so a ledge in front of the player still registers.
		direction = Vector3.ProjectOnPlane(aim.forward, Vector3.up);
		if (direction.sqrMagnitude < 0.04f)
			direction = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
		if (direction.sqrMagnitude < 0.0001f)
			return false;

		direction.Normalize();
		return true;
	}

	private void ConsiderDirection(Vector3 feet, Vector3 aimOrigin, Vector3 aimDir, Vector3 probeDir, float range, float standHeight, float bodyRadius, int mask, ref bool found, ref float bestLateral, ref float bestAlong, ref Vector3 topPoint)
	{
		if (!TryDetectLedge(feet, aimOrigin, aimDir, probeDir, range, standHeight, bodyRadius, mask, out Vector3 surface))
			return;

		Vector3 flat = Vector3.ProjectOnPlane(surface - aimOrigin, Vector3.up);
		float along = Vector3.Dot(flat, aimDir);
		if (along <= 0.05f)
			return;

		float lateral = Mathf.Abs(Vector3.Dot(flat, Vector3.Cross(Vector3.up, aimDir)));
		const float slack = 0.08f;
		bool closerToAim = lateral < bestLateral - slack;
		bool sameLineAndNearer = Mathf.Abs(lateral - bestLateral) <= slack && along < bestAlong;
		if (found && !closerToAim && !sameLineAndNearer)
			return;

		bestLateral = lateral;
		bestAlong = along;
		topPoint = surface;
		found = true;
		_gizmoHasTop = true;
		_gizmoTopPoint = surface;
		_gizmoTopOrigin = surface + Vector3.up * 0.4f;
	}

	// A waist-high obstacle has a front face. Geometry that continues above
	// head height is a wall. A low top the face cast misses is the fallback.
	private bool TryDetectLedge(Vector3 feet, Vector3 aimOrigin, Vector3 aimDir, Vector3 direction, float range, float standHeight, float bodyRadius, int mask, out Vector3 surface)
	{
		surface = feet;
		float probeRadius = Mathf.Clamp(bodyRadius * 0.5f, 0.08f, 0.2f);
		const float minRise = 0.3f;

		if (TryFindFrontFace(feet, direction, range, standHeight, probeRadius, mask, out RaycastHit face))
		{
			bool tooTall = ObstacleBlocksAbove(feet, direction, range, standHeight, probeRadius, face, mask);
			if (!tooTall
				&& TryDowncastTop(feet, direction, standHeight, face, mask, minRise, out RaycastHit topHit)
				&& TryAcceptTop(feet, aimOrigin, aimDir, range, bodyRadius, topHit, mask, out surface))
				return true;
			if (tooTall)
				return false;
		}

		if (!TryFindLowSurface(feet, direction, range, standHeight, probeRadius, mask, minRise, out RaycastHit lowTop))
			return false;

		return TryAcceptTop(feet, aimOrigin, aimDir, range, bodyRadius, lowTop, mask, out surface);
	}

	// Several heights, because one cast at chest level misses both low crates and high lips.
	private static bool TryFindFrontFace(Vector3 feet, Vector3 direction, float range, float standHeight, float probeRadius, int mask, out RaycastHit face)
	{
		face = default;
		float best = float.MaxValue;
		bool found = false;
		float[] heights = { 0.4f, standHeight * 0.55f, standHeight * 0.8f };

		for (int i = 0; i < heights.Length; i++)
		{
			Vector3 origin = feet + Vector3.up * heights[i];
			if (!Physics.SphereCast(origin, probeRadius, direction, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
				continue;
			if (hit.normal.y > 0.4f)
				continue;
			if (Vector3.Dot(hit.normal, direction) > -0.2f)
				continue;
			if (hit.distance >= best)
				continue;

			best = hit.distance;
			face = hit;
			found = true;
		}

		return found;
	}

	// A face that is still there above stand height is a wall, not a vaultable lip.
	private static bool ObstacleBlocksAbove(Vector3 feet, Vector3 direction, float range, float standHeight, float probeRadius, RaycastHit face, int mask)
	{
		Vector3 origin = feet + Vector3.up * (standHeight + 0.05f);
		if (!Physics.SphereCast(origin, probeRadius, direction, out RaycastHit hit, range, mask, QueryTriggerInteraction.Ignore))
			return false;

		return hit.distance <= face.distance + 0.2f && hit.normal.y < 0.45f;
	}

	private bool TryDowncastTop(Vector3 feet, Vector3 direction, float standHeight, RaycastHit face, int mask, float minRise, out RaycastHit topHit)
	{
		topHit = default;
		Vector3 outward = Vector3.ProjectOnPlane(face.normal, Vector3.up);
		if (outward.sqrMagnitude < 0.0001f)
			outward = -direction;
		outward.Normalize();

		const float inset = 0.05f;
		Vector3 origin = face.point - outward * inset;
		origin.y = feet.y + standHeight + 0.2f;

		float drop = standHeight + 0.5f;
		if (!Physics.Raycast(origin, Vector3.down, out topHit, drop, mask, QueryTriggerInteraction.Ignore))
			return false;
		if (topHit.normal.y < 0.55f)
			return false;

		Vector3 gap = Vector3.ProjectOnPlane(topHit.point - face.point, Vector3.up);
		if (gap.magnitude > 0.35f)
			return false;

		float rise = topHit.point.y - feet.y;
		return rise >= minRise && rise <= standHeight;
	}

	private static bool TryFindLowSurface(Vector3 feet, Vector3 direction, float range, float standHeight, float probeRadius, int mask, float minRise, out RaycastHit topHit)
	{
		topHit = default;
		Vector3 origin = feet + Vector3.up * (standHeight * 0.45f);
		if (!Physics.SphereCast(origin, probeRadius, direction, out topHit, range, mask, QueryTriggerInteraction.Ignore))
			return false;
		if (topHit.normal.y < 0.55f)
			return false;

		float rise = topHit.point.y - feet.y;
		return rise >= minRise && rise <= standHeight;
	}

	private bool TryAcceptTop(Vector3 feet, Vector3 aimOrigin, Vector3 aimDir, float range, float bodyRadius, RaycastHit topHit, int mask, out Vector3 surface)
	{
		surface = ClosestLipToAim(aimOrigin, aimDir, range, topHit, mask);

		Vector3 toSurface = Vector3.ProjectOnPlane(surface - feet, Vector3.up);
		if (Vector3.Dot(toSurface, aimDir) <= 0.05f)
			return false;
		if (toSurface.magnitude > range + bodyRadius + 0.5f)
			return false;
		return HasStandingRoom(surface, topHit.collider);
	}

	// The near lip on this ledge that sits on the aim line, or the closest point of that lip when the aim misses it.
	private static Vector3 ClosestLipToAim(Vector3 aimOrigin, Vector3 aimDir, float range, RaycastHit topHit, int mask)
	{
		Vector3 top = topHit.point;
		Collider landing = topHit.collider;
		float castRange = range + 0.75f;
		Vector3 side = Vector3.Cross(Vector3.up, aimDir);

		if (TryLipAlongRay(aimOrigin, aimDir, Vector3.zero, top.y, landing, castRange, mask, out Vector3 lip))
			return lip;

		float bestOffset = float.MaxValue;
		Vector3 best = top;
		const float step = 0.08f;
		float maxSide = Mathf.Max(range, 1.2f);
		for (float offset = step; offset <= maxSide; offset += step)
		{
			bool hit = false;
			if (TryLipAlongRay(aimOrigin, aimDir, side * offset, top.y, landing, castRange, mask, out lip))
			{
				bestOffset = offset;
				best = lip;
				hit = true;
			}

			if (TryLipAlongRay(aimOrigin, aimDir, side * -offset, top.y, landing, castRange, mask, out lip) && offset < bestOffset)
			{
				bestOffset = offset;
				best = lip;
				hit = true;
			}

			if (hit)
				break;
		}

		return best;
	}

	private static bool TryLipAlongRay(Vector3 aimOrigin, Vector3 aimDir, Vector3 lateral, float topY, Collider landing, float castRange, int mask, out Vector3 lip)
	{
		lip = default;
		Vector3 origin = new Vector3(aimOrigin.x, topY - 0.04f, aimOrigin.z) + lateral;
		if (!Physics.Raycast(origin, aimDir, out RaycastHit hit, castRange, mask, QueryTriggerInteraction.Ignore))
			return false;
		if (!SameObstacle(hit.collider, landing))
			return false;
		if (hit.normal.y < 0.55f && Mathf.Abs(hit.point.y - topY) > 0.25f)
			return false;

		lip = SnapOntoTop(hit, topY, aimDir, mask);
		return true;
	}

	private static bool SameObstacle(Collider hit, Collider landing)
	{
		if (hit == null || landing == null)
			return false;
		if (hit == landing)
			return true;

		Transform hitTransform = hit.transform;
		Transform landingTransform = landing.transform;
		return hitTransform == landingTransform
			|| hitTransform.IsChildOf(landingTransform)
			|| landingTransform.IsChildOf(hitTransform);
	}

	private static Vector3 SnapOntoTop(RaycastHit edgeHit, float topY, Vector3 aimDir, int mask)
	{
		if (edgeHit.normal.y >= 0.55f)
		{
			Vector3 onTop = edgeHit.point;
			onTop.y = topY;
			return onTop;
		}

		Vector3 outward = Vector3.ProjectOnPlane(edgeHit.normal, Vector3.up);
		if (outward.sqrMagnitude < 0.0001f)
			outward = -aimDir;
		outward.Normalize();

		Vector3 sample = edgeHit.point - outward * 0.03f;
		sample.y = topY + 0.25f;
		if (Physics.Raycast(sample, Vector3.down, out RaycastHit snap, 0.5f, mask, QueryTriggerInteraction.Ignore)
			&& snap.normal.y >= 0.55f
			&& Mathf.Abs(snap.point.y - topY) <= 0.15f)
			return snap.point;

		Vector3 lip = edgeHit.point - outward * 0.03f;
		lip.y = topY;
		return lip;
	}

	private bool HasStandingRoom(Vector3 surface, Collider landing)
	{
		float halfHeight = _characterController.height * 0.5f;
		float radius = _characterController.radius;
		const float skin = 0.06f;
		float inner = Mathf.Max(0.05f, radius * 0.85f);
		Vector3 center = surface + Vector3.up * (halfHeight + skin);
		Vector3 bottom = center - Vector3.up * (halfHeight - inner);
		Vector3 top = center + Vector3.up * (halfHeight - inner);

		int count = Physics.OverlapCapsuleNonAlloc(bottom, top, inner, OverlapBuffer, ~0, QueryTriggerInteraction.Ignore);
		// A full buffer means the query was truncated, so treat the landing as blocked.
		if (count == OverlapBuffer.Length)
			return false;

		for (int i = 0; i < count; i++)
		{
			Collider hit = OverlapBuffer[i];
			if (hit == landing)
				continue;
			if (hit.transform == transform || hit.transform.IsChildOf(transform))
				continue;
			return false;
		}

		return true;
	}

	private void OnDrawGizmos()
	{
		if (_characterConfig == null || _gizmoRange <= 0f)
			return;

		Gizmos.color = Color.yellow;
		float[] heights = { 0.4f, _gizmoStandHeight * 0.55f, _gizmoStandHeight * 0.8f };
		for (int i = 0; i < heights.Length; i++)
		{
			Vector3 origin = _gizmoFeet + Vector3.up * heights[i];
			Gizmos.DrawLine(origin, origin + _gizmoForward * _gizmoRange);
		}

		if (!_gizmoHasTop)
			return;

		Gizmos.color = Color.cyan;
		Gizmos.DrawLine(_gizmoTopOrigin, _gizmoTopPoint);
		Gizmos.color = Color.red;
		Gizmos.DrawSphere(Ledge, 0.05f);
	}
}
