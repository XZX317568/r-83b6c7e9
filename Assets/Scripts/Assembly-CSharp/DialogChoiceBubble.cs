using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ProbablyStolen.Port;
using System.Collections.Generic;

public class DialogChoiceBubble : MonoBehaviour
{
	public TextMeshProUGUI TMP;

	public int index;

	public int type;

	public const float DISABLED_ALPHA = 0.9f;

	private bool isInteractable = true;

	private CanvasGroup canvasGroup;

	private Button button;

	private ColorBlock originalColors;

	private bool hasOriginalColors;

	private RectTransform choiceRect;
	private ContentSizeFitter sizeFitter;
	private ContentSizeFitter.FitMode originalHorizontalFit, originalVerticalFit;
	private Vector2 originalSize, originalPosition;
	private float originalFontSize;
	private bool touchLayoutApplied;

	private void Awake()
	{
		choiceRect = (RectTransform)transform;
		sizeFitter = GetComponent<ContentSizeFitter>();
		originalSize = choiceRect.sizeDelta;
		originalPosition = choiceRect.anchoredPosition;
		originalFontSize = TMP.fontSize;
		if (sizeFitter != null)
		{
			originalHorizontalFit = sizeFitter.horizontalFit;
			originalVerticalFit = sizeFitter.verticalFit;
		}
	}

	private void RestoreLayout()
	{
		if (!touchLayoutApplied) return;
		touchLayoutApplied = false;
		choiceRect.sizeDelta = originalSize;
		choiceRect.anchoredPosition = originalPosition;
		TMP.fontSize = originalFontSize;
		if (sizeFitter != null)
		{
			sizeFitter.horizontalFit = originalHorizontalFit;
			sizeFitter.verticalFit = originalVerticalFit;
		}
	}

	private void OnDisable() { RestoreLayout(); }

	private void LateUpdate()
	{
		if (!PortInput.TouchMode) { RestoreLayout(); return; }
		if (index != 0) return;
		var choices = type == 0 ? DialogUIManager.Instance.dialogChoiceBubbles : DialoguePhoneUIManager.Instance.dialogChoiceBubbles;
		LayoutTouchChoices(choices);
	}

	// Keep the original bubbles, fonts, buttons and callbacks. The exported roots
	// are only 20 units high with 20 units of vertical padding, leaving TMP zero
	// height. Size the whole row and stack it; growing only the hitbox overlaps
	// the next choice. Ordinary mouse mode retains the original layout.
	private void LayoutTouchChoices(List<DialogChoiceBubble> choices)
	{
		var canvas = GetComponentInParent<Canvas>().rootCanvas;
		var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
		Rect safe = Screen.safeArea;
		if (camera != null)
		{
			var viewport = camera.pixelRect;
			safe = Rect.MinMaxRect(Mathf.Max(safe.xMin, viewport.xMin), Mathf.Max(safe.yMin, viewport.yMin),
				Mathf.Min(safe.xMax, viewport.xMax), Mathf.Min(safe.yMax, viewport.yMax));
		}
		float points = TouchInputBridge.Instance.PixelsPerPoint, gap = 8 * points;
		var sizes = new List<Vector2>();
		float widest = 0, totalHeight = 0;
		foreach (var choice in choices)
		{
			if (!choice.gameObject.activeInHierarchy) continue;
			choice.touchLayoutApplied = true;
			choice.choiceRect.anchoredPosition = choice.originalPosition;
			if (choice.sizeFitter != null)
			{
				choice.sizeFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
				choice.sizeFitter.verticalFit = ContentSizeFitter.FitMode.Unconstrained;
			}
			var rect = choice.choiceRect;
			Vector2 origin = RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.zero));
			float sx = Vector2.Distance(origin, RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.right)));
			float sy = Vector2.Distance(origin, RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(Vector3.up)));
			if (sx <= 0 || sy <= 0) return;
			choice.TMP.fontSize = Mathf.Max(choice.originalFontSize, 16 * points / sy);
			var padding = choice.GetComponent<HorizontalLayoutGroup>().padding;
			float width = Mathf.Clamp(choice.TMP.GetPreferredValues(choice.TMP.text).x + padding.horizontal + 1,
				44 * points / sx, safe.width * .45f / sx);
			float height = Mathf.Max(44 * points / sy,
				choice.TMP.GetPreferredValues(choice.TMP.text, width - padding.horizontal, Mathf.Infinity).y + padding.vertical + 1);
			rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
			rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
			sizes.Add(new Vector2(width * sx, height * sy));
			widest = Mathf.Max(widest, width * sx);
			totalHeight += height * sy + gap;
		}
		if (sizes.Count == 0) return;
		totalHeight -= gap;
		Vector2 top = RectTransformUtility.WorldToScreenPoint(camera, choiceRect.TransformPoint(new Vector2(choiceRect.rect.xMin, choiceRect.rect.yMax)));
		top.x = Mathf.Clamp(top.x, safe.xMin + gap, safe.xMax - gap - widest);
		top.y = Mathf.Clamp(top.y, safe.yMin + gap + totalHeight, safe.yMax - gap);
		int row = 0;
		foreach (var choice in choices)
		{
			if (!choice.gameObject.activeInHierarchy) continue;
			var rect = choice.choiceRect;
			Vector3 world;
			if (RectTransformUtility.ScreenPointToWorldPointInRectangle(rect, top, camera, out world))
				rect.position += world - rect.TransformPoint(new Vector2(rect.rect.xMin, rect.rect.yMax));
			LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
			top.y -= sizes[row++].y + gap;
		}
	}


	private const float RECHECK_INTERVAL = 0.2f;

	private float nextRecheck;

	public void OnDialogChoiceClick()
	{
		if (isInteractable)
		{
			Debug.Log("Clicked " + index);
			if (type == 0)
			{
				DialogUIManager.Instance.SelectChoice(index);
			}
			else if (type == 1)
			{
				DialoguePhoneUIManager.Instance.SelectChoice(index);
			}
		}
	}

	public void SetInteractable(bool interactable)
	{
		isInteractable = interactable;
		if (canvasGroup == null)
		{
			canvasGroup = GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = base.gameObject.AddComponent<CanvasGroup>();
			}
		}
		if (button == null)
		{
			button = GetComponent<Button>();
		}
		canvasGroup.alpha = (interactable ? 1f : 0.9f);
		canvasGroup.interactable = interactable;
		canvasGroup.blocksRaycasts = true;
		if (button != null)
		{
			if (!hasOriginalColors)
			{
				originalColors = button.colors;
				hasOriginalColors = true;
			}
			if (interactable)
			{
				button.colors = originalColors;
			}
			else
			{
				ColorBlock colors = originalColors;
				colors.disabledColor = originalColors.normalColor;
				button.colors = colors;
			}
			button.interactable = interactable;
		}
	}

	public bool IsInteractable()
	{
		return isInteractable;
	}

	private void Start()
	{
	}

	private void OnEnable()
	{
		nextRecheck = 0f;
	}

	private void Update()
	{
		if (Time.unscaledTime < nextRecheck)
		{
			return;
		}
		nextRecheck = Time.unscaledTime + 0.2f;
		Dialogue dialogue = ((type != 0) ? ((DialoguePhoneUIManager.Instance != null) ? DialoguePhoneUIManager.Instance.GetCurrentDialog() : null) : ((DialogUIManager.Instance != null) ? DialogUIManager.Instance.GetCurrentDialog() : null));
		if (dialogue != null && index < dialogue.choices.Count)
		{
			bool flag = dialogue.IsChoiceEnabledAt(index);
			if (flag != isInteractable)
			{
				SetInteractable(flag);
			}
		}
	}
}
