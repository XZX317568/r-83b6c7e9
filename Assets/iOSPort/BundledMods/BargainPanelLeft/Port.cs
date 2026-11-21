// Source: Mods/议价面板移动到左侧/BargainPanelLeft.dll v1.1.0 (decompiled)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using UnityEngine;
using UnityEngine.UI;

namespace ProbablyStolen.Port.BundledMods.BargainPanelLeft
{
	public sealed class BargainPanelLeftMod : IMod
	{
		public void Init(ModManifest manifest)
		{
			Log.Info("Init: " + manifest.ID + " v" + manifest.ModVersion);
		}

		public void OnEnable()
		{
			Log.Info("Enabled.");
		}

		public void OnDisable()
		{
			PanelMirror.Restore();
			Log.Info("Disabled.");
		}
	}
	internal static class Log
	{
		private const string Tag = "[BargainPanelLeft] ";

		public static void Info(string msg)
		{
			UnityEngine.Debug.Log("[BargainPanelLeft] " + msg);
		}

		public static void Warn(string msg)
		{
			UnityEngine.Debug.LogWarning("[BargainPanelLeft] " + msg);
		}

		public static void Error(string msg)
		{
			UnityEngine.Debug.LogError("[BargainPanelLeft] " + msg);
		}
	}
	internal static class DockToTabletPatch
	{
		internal static void Postfix(BargainUIManager __instance)
		{
			try
			{
				PanelMirror.Apply(__instance);
			}
			catch (Exception ex)
			{
				Log.Error("Mirror failed: " + ex);
			}
		}
	}
	internal static class KeepTabletArtPatch
	{
		internal static void Postfix(NegociationUIManager __instance)
		{
			try
			{
				PanelMirror.PinTabletArt(__instance);
			}
			catch (Exception ex)
			{
				Log.Error("PinTabletArt failed: " + ex);
			}
		}
	}
	internal static class OpenUIPatch
	{
		internal static void Postfix(BargainUIManager __instance)
		{
			try
			{
				PanelMirror.EnsureCloseButton(__instance);
			}
			catch (Exception ex)
			{
				Log.Error("EnsureCloseButton failed: " + ex);
			}
		}
	}
	internal static class CloseUIPatch
	{
		internal static void Postfix(BargainUIManager __instance)
		{
			try
			{
				PanelMirror.HideCloseButton();
			}
			catch (Exception ex)
			{
				Log.Error("HideCloseButton failed: " + ex);
			}
		}
	}
	internal static class PanelMirror
	{
		private struct ChildSpec
		{
			public readonly string Name;

			public readonly float X;

			public readonly float Width;

			public readonly bool MirrorArt;

			public ChildSpec(string name, float x, float width, bool mirrorArt)
			{
				Name = name;
				X = x;
				Width = width;
				MirrorArt = mirrorArt;
			}
		}

		private const float StockOffset = 476f;

		private const float PanelWidth = 400f;

		private const float PanelHeight = 622f;

		private const float CloseButtonSize = 24f;

		private const float CloseButtonLeft = 346f;

		private const float CloseButtonTop = -6f;

		private const string CloseButtonName = "ModCloseButton";

		private static readonly System.Reflection.FieldInfo FollowerField = typeof(BargainUIManager).GetField("follower", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

		private static readonly FieldInfo BaseOffsetField = typeof(ZoomFollower).GetField("baseLocalOffset", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

		private static readonly System.Reflection.FieldInfo FrameField = typeof(NegociationUIManager).GetField("frame", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

		// Record applied state so OnDisable can restore the right-side layout.
		private static BargainUIManager _applied;
		private static bool _baselineFlipped;
		private static Vector3 _baselineOriginal;
		private static float _panelX;

		private static readonly ChildSpec[] Children = new ChildSpec[6]
		{
			new ChildSpec("Plate", 0f, 350f, mirrorArt: false),
			new ChildSpec("Line", 350f, 2f, mirrorArt: false),
			new ChildSpec("Spine", 352f, 48f, mirrorArt: true),
			new ChildSpec("Inner", 18f, 314f, mirrorArt: false),
			new ChildSpec("Scanlines", 0f, 350f, mirrorArt: false),
			new ChildSpec("Frame", 15.5f, 318f, mirrorArt: false)
		};

		internal static void Apply(BargainUIManager mgr)
		{
			if (mgr == null)
			{
				return;
			}
			RectTransform rectTransform = PanelRoot(mgr);
			if (rectTransform == null)
			{
				Log.Warn("Could not find the BargainPanel RectTransform; nothing moved.");
				return;
			}
			RectTransform rectTransform2 = TabletRoot();
			if (rectTransform2 == null)
			{
				Log.Warn("Could not find the NegotiationTablet RectTransform; nothing moved.");
				return;
			}
			// DockToTablet resets the panel to the right side and calls follower.SetTarget
			// (which recomputes baseLocalOffset) on every open, so re-dock and re-flip every
			// call. Capture the restore snapshot only on the first Apply after a Restore so
			// the original right-side layout survives repeated opens.
			bool firstApply = _applied == null || _applied != mgr;
			bool flag = FlipBaseline(mgr, firstApply);
			Vector2 anchoredPosition = rectTransform.anchoredPosition;
			if (firstApply)
			{
				_panelX = anchoredPosition.x;
			}
			anchoredPosition.x = rectTransform2.anchoredPosition.x - 476f * rectTransform2.localScale.x;
			rectTransform.anchoredPosition = anchoredPosition;
			_applied = mgr;
			_baselineFlipped = flag;
			MirrorChildren(rectTransform);
			Log.Info("Panel docked left at x=" + anchoredPosition.x.ToString("0.#") + " (tablet x=" + rectTransform2.anchoredPosition.x.ToString("0.#") + ", baseline flipped=" + flag + ").");
		}

		private static bool FlipBaseline(BargainUIManager mgr, bool captureSnapshot)
		{
			ZoomFollower zoomFollower = (ZoomFollower)FollowerField?.GetValue(mgr);
			if (zoomFollower == null || BaseOffsetField == null)
			{
				Log.Warn("ZoomFollower/baseline not found; the panel may snap back to the right.");
				return false;
			}
			Vector3 vector = (Vector3)BaseOffsetField.GetValue(zoomFollower);
			if (captureSnapshot)
			{
				_baselineOriginal = vector;
			}
			vector.x = 0f - vector.x;
			BaseOffsetField.SetValue(zoomFollower, vector);
			return true;
		}

		private static void MirrorChildren(RectTransform panel)
		{
			Dictionary<string, Transform> dictionary = IndexChildren(panel);
			for (int i = 0; i < Children.Length; i++)
			{
				ChildSpec childSpec = Children[i];
				if (!dictionary.TryGetValue(childSpec.Name, out var value) || value == null)
				{
					Log.Warn("Child '" + childSpec.Name + "' not found; skipped.");
					continue;
				}
				RectTransform rectTransform = value as RectTransform;
				if (!(rectTransform == null))
				{
					Vector2 anchoredPosition = rectTransform.anchoredPosition;
					anchoredPosition.x = 400f - childSpec.X - childSpec.Width;
					rectTransform.anchoredPosition = anchoredPosition;
					if (childSpec.MirrorArt)
					{
						ApplyArtMirror(rectTransform, anchoredPosition.x);
					}
				}
			}
		}

		private static void ApplyArtMirror(RectTransform rt, float mirroredX)
		{
			Vector3 localScale = rt.localScale;
			localScale.x = 0f - Mathf.Abs(localScale.x);
			rt.localScale = localScale;
			Vector2 anchoredPosition = rt.anchoredPosition;
			anchoredPosition.x = mirroredX + rt.sizeDelta.x;
			rt.anchoredPosition = anchoredPosition;
		}

		internal static void PinTabletArt(NegociationUIManager nego)
		{
			if (!(nego == null))
			{
				NegotiationTabletFrame negotiationTabletFrame = (NegotiationTabletFrame)FrameField?.GetValue(nego);
				if (!(negotiationTabletFrame == null) && !(negotiationTabletFrame.art == null) && negotiationTabletFrame.artNormal != null && negotiationTabletFrame.art.sprite != negotiationTabletFrame.artNormal)
				{
					negotiationTabletFrame.art.sprite = negotiationTabletFrame.artNormal;
				}
			}
		}

		internal static void EnsureCloseButton(BargainUIManager mgr)
		{
			if (mgr == null || mgr.uiObject == null || PanelRoot(mgr) == null)
			{
				return;
			}
			RectTransform rectTransform = TabletRoot();
			if (rectTransform == null)
			{
				Log.Warn("No tablet RectTransform; close button skipped.");
				return;
			}
			Button button = TabletSourceCloseButton();
			Transform transform = rectTransform.Find("ModCloseButton");
			if (transform != null)
			{
				if (!transform.gameObject.activeSelf)
				{
					transform.gameObject.SetActive(value: true);
				}
				PlaceCloseButton(transform as RectTransform, rectTransform);
				return;
			}
			GameObject gameObject = BuildCloseButton(rectTransform, button);
			if (!(gameObject == null))
			{
				Button component = gameObject.GetComponent<Button>();
				if (component != null)
				{
					component.onClick.RemoveAllListeners();
					component.onClick.AddListener(CloseViaTabletButton);
					TabletUI.NoKeyboardFocus(component);
				}
				Log.Info("Close button added to the bargain panel" + ((button != null) ? " (reusing the tablet's sprites)." : " (no source button found)."));
			}
		}

		private static void CloseViaTabletButton()
		{
			BargainUIManager instance = BargainUIManager.Instance;
			if (instance == null)
			{
				return;
			}
			try
			{
				NegociationUIManager instance2 = NegociationUIManager.Instance;
				if (((instance2 != null) ? (NegotiationTabletFrame)FrameField?.GetValue(instance2) : null) != null && instance.IsOpen)
				{
					instance.ToggleUI();
					MethodInfo methodInfo = typeof(NegociationUIManager).GetMethod("RefreshBargainControl", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
					if (methodInfo != null)
					{
						methodInfo.Invoke(instance2, null);
					}
					return;
				}
			}
			catch (Exception ex)
			{
				Log.Warn("Bargain-button route failed, falling back to CloseUI: " + ex.Message);
			}
			instance.CloseUI();
		}

		internal static void HideCloseButton()
		{
			RectTransform rectTransform = TabletRoot();
			if (!(rectTransform == null))
			{
				Transform transform = rectTransform.Find("ModCloseButton");
				if (transform != null && transform.gameObject.activeSelf)
				{
					transform.gameObject.SetActive(value: false);
				}
			}
		}

		private static Button TabletSourceCloseButton()
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if (instance == null)
			{
				return null;
			}
			NegotiationTabletFrame negotiationTabletFrame = (NegotiationTabletFrame)FrameField?.GetValue(instance);
			if (!(negotiationTabletFrame != null))
			{
				return null;
			}
			return negotiationTabletFrame.closeButton;
		}

		private static GameObject BuildCloseButton(RectTransform tablet, Button source)
		{
			GameObject gameObject = new GameObject("ModCloseButton", typeof(RectTransform));
			RectTransform rectTransform = (RectTransform)gameObject.transform;
			rectTransform.SetParent(tablet, worldPositionStays: false);
			rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
			rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
			rectTransform.pivot = new Vector2(0f, 1f);
			rectTransform.localScale = Vector3.one;
			rectTransform.localRotation = Quaternion.identity;
			gameObject.transform.SetAsLastSibling();
			Image image = gameObject.AddComponent<Image>();
			image.raycastTarget = true;
			Button button = gameObject.AddComponent<Button>();
			button.targetGraphic = image;
			if (source != null)
			{
				Image image2 = source.targetGraphic as Image;
				if (image2 == null)
				{
					image2 = source.GetComponent<Image>();
				}
				if (image2 != null)
				{
					image.sprite = image2.sprite;
					image.type = image2.type;
					image.fillCenter = image2.fillCenter;
					image.preserveAspect = image2.preserveAspect;
					image.color = Color.white;
				}
				button.transition = source.transition;
				button.spriteState = source.spriteState;
				button.colors = source.colors;
				button.animationTriggers = source.animationTriggers;
			}
			else
			{
				image.color = new Color(1f, 1f, 1f, 0.9f);
			}
			PlaceCloseButton(rectTransform, tablet);
			return gameObject;
		}

		private static void PlaceCloseButton(RectTransform rt, RectTransform tablet)
		{
			if (!(rt == null) && !(tablet == null))
			{
				float x = -330f;
				float y = 305f;
				rt.sizeDelta = new Vector2(24f, 24f);
				rt.anchoredPosition = new Vector2(x, y);
				rt.SetAsLastSibling();
			}
		}

		private static Dictionary<string, Transform> IndexChildren(RectTransform root)
		{
			Dictionary<string, Transform> dictionary = new Dictionary<string, Transform>(StringComparer.Ordinal);
			for (int i = 0; i < root.childCount; i++)
			{
				Transform child = root.GetChild(i);
				if (!(child == null) && !dictionary.ContainsKey(child.name))
				{
					dictionary.Add(child.name, child);
				}
			}
			return dictionary;
		}

		private static RectTransform PanelRoot(BargainUIManager mgr)
		{
			GameObject uiObject = mgr.uiObject;
			if (uiObject != null)
			{
				return uiObject.transform as RectTransform;
			}
			GameObject gameObject = GameObject.Find("BargainPanel");
			if (!(gameObject != null))
			{
				return null;
			}
			return gameObject.transform as RectTransform;
		}


		internal static void Restore()
		{
			try
			{
				if (_applied != null)
				{
					RectTransform panel = PanelRoot(_applied);
					if (panel != null)
					{
						Vector2 p = panel.anchoredPosition;
						p.x = _panelX;
						panel.anchoredPosition = p;
						UnmirrorChildren(panel);
					}
					if (_baselineFlipped)
					{
						ZoomFollower f = (ZoomFollower)FollowerField?.GetValue(_applied);
						if (f != null && BaseOffsetField != null)
							BaseOffsetField.SetValue(f, _baselineOriginal);
					}
				}
				HideCloseButton();
			}
			catch (System.Exception ex)
			{
				Log.Warn("Restore failed: " + ex.Message);
			}
			finally
			{
				_applied = null;
				_baselineFlipped = false;
			}
		}

		private static void UnmirrorChildren(RectTransform panel)
		{
			Dictionary<string, Transform> dictionary = IndexChildren(panel);
			for (int i = 0; i < Children.Length; i++)
			{
				ChildSpec childSpec = Children[i];
				if (!dictionary.TryGetValue(childSpec.Name, out var value) || value == null)
				{
					continue;
				}
				RectTransform rectTransform = value as RectTransform;
				if (rectTransform == null) continue;
				Vector2 anchoredPosition = rectTransform.anchoredPosition;
				anchoredPosition.x = childSpec.X;
				rectTransform.anchoredPosition = anchoredPosition;
				if (childSpec.MirrorArt)
				{
					Vector3 localScale = rectTransform.localScale;
					localScale.x = Mathf.Abs(localScale.x);
					rectTransform.localScale = localScale;
					anchoredPosition.x = childSpec.X;
					rectTransform.anchoredPosition = anchoredPosition;
				}
			}
		}

		private static RectTransform TabletRoot()
		{
			NegociationUIManager instance = NegociationUIManager.Instance;
			if (instance != null && instance.uiObject != null)
			{
				return instance.uiObject.transform as RectTransform;
			}
			GameObject gameObject = GameObject.Find("NegotiationTablet");
			if (!(gameObject != null))
			{
				return null;
			}
			return gameObject.transform as RectTransform;
		}
	}

	// Static hook entry points injected by tools/BundledModHooks.
	internal static class Hook
	{
		internal static void OnDockToTablet(BargainUIManager mgr)
		{
			if (!StaticPort.Enabled) return;
			DockToTabletPatch.Postfix(mgr);
		}
		internal static void OnRefreshBargainControl(NegociationUIManager mgr)
		{
			if (!StaticPort.Enabled) return;
			KeepTabletArtPatch.Postfix(mgr);
		}
		internal static void OnOpenUI(BargainUIManager mgr)
		{
			if (!StaticPort.Enabled) return;
			OpenUIPatch.Postfix(mgr);
		}
		internal static void OnCloseUI(BargainUIManager mgr)
		{
			if (!StaticPort.Enabled) return;
			CloseUIPatch.Postfix(mgr);
		}
	}
}
