using System.Collections.Generic;
using UnityEngine;

public class StoreUI : MonoBehaviour
{
	public bool isPaperUI;

	public string identifier;

	[Header("Zoom (per-save)")]
	public bool zoomable;

	public Transform zoomRoot;

	public float zoomScaleNormal = 1f;

	public float zoomScaleAlt = 0.5f;

	public float zoomScaleAlt2 = 0.75f;

	private const int ZoomLevelCount = 3;

	private int currentZoomLevel = 1;

	private void Start()
	{
	}

	private void Update()
	{
	}

	public void OnEnable()
	{
		if (isPaperUI)
		{
			base.transform.SetAsLastSibling();
		}
		if (zoomable)
		{
			ApplyZoom(GetSavedZoom());
		}
	}

	private int GetSavedZoom()
	{
		if (string.IsNullOrEmpty(identifier) || PlayerStore.Instance == null)
		{
			return currentZoomLevel;
		}
		Dictionary<string, int> storeUIZoomLevels = PlayerStore.Instance.storeUIZoomLevels;
		if (storeUIZoomLevels == null || !storeUIZoomLevels.TryGetValue(identifier, out var value))
		{
			return 1;
		}
		return value;
	}

	public void ToggleZoom()
	{
		int num = GetSavedZoom() % 3 + 1;
		if (!string.IsNullOrEmpty(identifier) && PlayerStore.Instance != null)
		{
			PlayerStore.Instance.storeUIZoomLevels[identifier] = num;
		}
		ApplyZoom(num);
	}

	public void StepTouchZoom(int direction)
	{
		if (!zoomable || direction == 0) return;
		float current = GetSavedZoom() == 2 ? zoomScaleAlt : GetSavedZoom() == 3 ? zoomScaleAlt2 : zoomScaleNormal;
		float best = direction > 0 ? float.PositiveInfinity : float.NegativeInfinity;
		int chosen = GetSavedZoom();
		float[] scales = { zoomScaleNormal, zoomScaleAlt, zoomScaleAlt2 };
		for (int i = 0; i < scales.Length; i++)
			if (direction > 0 ? scales[i] > current && scales[i] < best : scales[i] < current && scales[i] > best)
			{ best = scales[i]; chosen = i + 1; }
		if (!string.IsNullOrEmpty(identifier) && PlayerStore.Instance != null)
			PlayerStore.Instance.storeUIZoomLevels[identifier] = chosen;
		ApplyZoom(chosen);
	}

	private void ApplyZoom(int level)
	{
		currentZoomLevel = level;
		Transform obj = ((zoomRoot != null) ? zoomRoot : base.transform);
		float num = level switch
		{
			3 => zoomScaleAlt2, 
			2 => zoomScaleAlt, 
			_ => zoomScaleNormal, 
		};
		if (obj == base.transform && TryGetComponent<UIDragHandler>(out var component))
		{
			component.SetHomeScale(num);
			num *= component.DockScaleRatio;
		}
		obj.localScale = new Vector3(num, num, obj.localScale.z);
	}

	public void OnDisable()
	{
		if (isPaperUI)
		{
			base.transform.SetAsFirstSibling();
		}
		if (StoreUIManager.Instance != null)
		{
			StoreUIManager.Instance.CloseUI(identifier);
		}
	}
}
