using UnityEngine;

[DefaultExecutionOrder(100)]
public class BargainPanelDock : MonoBehaviour
{
	public Transform tablet;

	private int layoutWidth;

	private int layoutHeight;

	private float layoutScale;

	private readonly Vector3[] corners = new Vector3[4];

	private void OnEnable()
	{
		layoutWidth = 0;
	}

	private void LateUpdate()
	{
		if (!(tablet == null) && !(tablet.parent != base.transform.parent))
		{
			// ZoomFollower has already positioned the attached panel. Fit the pair
			// only on open/resize/zoom, without fighting the user's normal dragging.
			if (layoutWidth != Screen.width || layoutHeight != Screen.height || !Mathf.Approximately(layoutScale, tablet.localScale.x))
			{
				FitPairToViewport();
				layoutWidth = Screen.width;
				layoutHeight = Screen.height;
				layoutScale = tablet.localScale.x;
			}
			int siblingIndex = tablet.GetSiblingIndex();
			int siblingIndex2 = base.transform.GetSiblingIndex();
			if (siblingIndex2 > siblingIndex)
			{
				base.transform.SetSiblingIndex(siblingIndex);
			}
			else if (siblingIndex2 < siblingIndex - 1)
			{
				base.transform.SetSiblingIndex(siblingIndex - 1);
			}
		}
	}

	private void FitPairToViewport()
	{
		var parent = tablet.parent as RectTransform;
		var master = tablet as RectTransform;
		var attached = transform as RectTransform;
		var canvas = GetComponentInParent<Canvas>();
		if (parent == null || master == null || attached == null || canvas == null) return;
		canvas = canvas.rootCanvas;
		var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		// LetterboxManager owns the UI camera's pixelRect, including docked panels.
		Rect viewport = camera == null ? new Rect(0f, 0f, Screen.width, Screen.height) : camera.pixelRect;
		Rect safe = Screen.safeArea;
		viewport = Rect.MinMaxRect(Mathf.Max(viewport.xMin, safe.xMin), Mathf.Max(viewport.yMin, safe.yMin),
			Mathf.Min(viewport.xMax, safe.xMax), Mathf.Min(viewport.yMax, safe.yMax));
		var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
		var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
		Measure(master, camera, ref min, ref max);
		Measure(attached, camera, ref min, ref max);
		var offset = new Vector2(FitOffset(min.x, max.x, viewport.xMin, viewport.xMax),
			FitOffset(min.y, max.y, viewport.yMin, viewport.yMax));
		if (offset.sqrMagnitude < 0.01f) return;
		var center = (min + max) * 0.5f;
		if (RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, center, camera, out var from) &&
			RectTransformUtility.ScreenPointToWorldPointInRectangle(parent, center + offset, camera, out var to))
		{
			master.position += to - from;
			attached.position += to - from;
		}
	}

	private void Measure(RectTransform rect, Camera camera, ref Vector2 min, ref Vector2 max)
	{
		rect.GetWorldCorners(corners);
		foreach (var corner in corners)
		{
			var point = RectTransformUtility.WorldToScreenPoint(camera, corner);
			min = Vector2.Min(min, point);
			max = Vector2.Max(max, point);
		}
	}

	private static float FitOffset(float min, float max, float viewportMin, float viewportMax)
	{
		if (max - min > viewportMax - viewportMin) return (viewportMin + viewportMax - min - max) * 0.5f;
		if (max > viewportMax) return viewportMax - max;
		if (min < viewportMin) return viewportMin - min;
		return 0f;
	}
}
