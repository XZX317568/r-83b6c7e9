using UnityEngine;
using UnityEngine.UI;

public static class ModWarningUI
{
	public const int TEXT_VERSION = 2;

	public const string ES3_KEY = "modUiWarningAcceptedVersion";

	private const float PANEL_WIDTH = 760f;

	private const float BUTTON_WIDTH = 260f;

	private static readonly Color BACKDROP_COLOR = new Color(0f, 0f, 0f, 0.7f);

	private static GameObject backdrop;

	private static bool dontShowAgain;

	public static bool IsAccepted
	{
		get
		{
			if (ES3.KeyExists("modUiWarningAcceptedVersion"))
			{
				return ES3.Load<int>("modUiWarningAcceptedVersion") >= 2;
			}
			return false;
		}
	}

	public static bool IsOpen => backdrop != null;

	public static void ShowIfNeeded(Transform canvasRoot)
	{
		if (IsOpen || IsAccepted)
		{
			return;
		}
		CustomUIManager instance = CustomUIManager.Instance;
		if (instance == null || canvasRoot == null)
		{
			Debug.LogWarning("[ModWarningUI] Cannot show the mod disclaimer: no CustomUIManager or canvas");
			return;
		}
		dontShowAgain = false;
		backdrop = new GameObject("mod_warning_backdrop", typeof(RectTransform), typeof(Image));
		RectTransform rectTransform = (RectTransform)backdrop.transform;
		rectTransform.SetParent(canvasRoot, worldPositionStays: false);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		rectTransform.SetAsLastSibling();
		Image component = backdrop.GetComponent<Image>();
		component.color = BACKDROP_COLOR;
		component.raycastTarget = true;
		GameObject gameObject = new GameObject("content", typeof(RectTransform));
		RectTransform rectTransform2 = (RectTransform)gameObject.transform;
		rectTransform2.SetParent(rectTransform, worldPositionStays: false);
		rectTransform2.anchorMin = new Vector2(0.5f, 0.5f);
		rectTransform2.anchorMax = new Vector2(0.5f, 0.5f);
		rectTransform2.pivot = new Vector2(0.5f, 0.5f);
		rectTransform2.anchoredPosition = Vector2.zero;
		rectTransform2.sizeDelta = new Vector2(760f, 0f);
		gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
		CustomUIBuilder customUIBuilder = instance.BuildInto(rectTransform2, useMetaPrefabs: true, "mod_warning");
		customUIBuilder.BeginPanel(760f, -1f, TextAnchor.UpperLeft, 24f, 12f, "frame");
		customUIBuilder.AddHeader(LocHelper.GetLocalizedUIOrDefault("ui_mods_warning_title", "WARNING"), "title");
		customUIBuilder.AddWarning(LocHelper.GetLocalizedUI("ui_mods_dll_warning"), "body");
		customUIBuilder.AddSpace(8f);
		customUIBuilder.AddToggle(LocHelper.GetLocalizedUIOrDefault("ui_mods_warning_dont_show", "Don't show this again"), initial: false, (bool v) =>
		{
			dontShowAgain = v;
		}, "dont_show");
		customUIBuilder.BeginRow(0f, TextAnchor.MiddleCenter);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.AddButton(LocHelper.GetLocalizedUIOrDefault("ui_mods_warning_confirm", "I understand"), Confirm, "confirm");
		customUIBuilder.Last.SetFixedWidth(260f);
		customUIBuilder.AddFlexibleSpace();
		customUIBuilder.End();
		customUIBuilder.End();
	}

	private static void Confirm()
	{
		if (dontShowAgain)
		{
			ES3.Save("modUiWarningAcceptedVersion", 2);
		}
		Close();
	}

	public static void Close()
	{
		if (backdrop != null)
		{
			Object.Destroy(backdrop);
		}
		backdrop = null;
	}
}
