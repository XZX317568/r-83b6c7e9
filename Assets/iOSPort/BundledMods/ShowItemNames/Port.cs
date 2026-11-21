// Source: Mods/物品名称常显/ShowItemNames.dll (decompiled with ilspycmd, Harmony patches converted to static calls)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Touch-aware input: on iPad PortInput maps pointer taps to mouse buttons
// and the on-screen keyboard / pulses to key events.
using Input = ProbablyStolen.Port.PortInput;

namespace ShowItemNames
{
	public static class Api
	{
		public const string ModId = "ShowItemNames";

		public const string TagLock = "QS_LOCK";

		public const string TagColor = "QS_COLOR";

		public const string TagPageBadge = "QS_PAGE_BADGE";

		public const string TagFont = "SNDS_FONT";

		public const string PrefFontScale = "snd.fontScale";

		public static bool IsReady => ModEntry.Ready;

		public static float FontScale => Settings.FontScale;

		public static bool IsSettingsOpen => SettingsWindow.IsOpen;

		internal static bool HasClearNamesSubscriber => Api.ClearNamesRequested != null;

		public static event Action ClearNamesRequested;

		public static TMP_FontAsset ResolveFont(int role)
		{
			return LabelOverlay.ResolveFontForApi(role);
		}

		public static void SetFont(GameItem item, int font)
		{
			if (item != null)
			{
				ItemStyle.SetFont(item, font);
			}
		}

		public static void ReloadSettings()
		{
			Settings.Load();
		}

		public static void RefreshLockBadge(GameItemElement e)
		{
			if (e != null)
			{
				LabelOverlay.RefreshLockBadge(e);
			}
		}

		public static void RefreshPageBadge(GameItemElement e)
		{
			if (e != null)
			{
				LabelOverlay.RefreshPageBadge(e);
			}
		}

		public static void CloseSettings()
		{
			SettingsWindow.CloseFromEscape();
		}

		internal static void RequestClearNames()
		{
			Api.ClearNamesRequested?.Invoke();
		}
	}
	internal static class BadgeIcons
	{
		private static Sprite _lock;

		private static Sprite _page;

		private static bool _tried;

		internal static Sprite Lock
		{
			get
			{
				Ensure();
				return _lock;
			}
		}

		internal static Sprite Page
		{
			get
			{
				Ensure();
				return _page;
			}
		}

		internal static bool HasLock => Lock != null;

		internal static bool HasPage => Page != null;

		private static void Ensure()
		{
			if (!_tried)
			{
				_tried = true;
				_lock = Load("Badge_Lock.png");
				_page = Load("Badge_Page.png");
				if (_lock == null && _page == null)
				{
					ModEntry.Log?.Log("[BADGE] icon resources missing, falling back to text badges");
				}
			}
		}

		private static Sprite Load(string resource)
		{
			try
			{
				using Stream stream = typeof(BadgeIcons).Assembly.GetManifestResourceStream("ShowItemNames.Assets." + resource);
				if (stream == null)
				{
					return null;
				}
				using MemoryStream memoryStream = new MemoryStream();
				stream.CopyTo(memoryStream);
				byte[] data = memoryStream.ToArray();
				Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false);
				if (!texture2D.LoadImage(data))
				{
					UnityEngine.Object.Destroy(texture2D);
					return null;
				}
				texture2D.wrapMode = TextureWrapMode.Clamp;
				texture2D.filterMode = FilterMode.Bilinear;
				return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f, 0u, SpriteMeshType.FullRect);
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Log("[BADGE] load " + resource + ": " + ex.Message);
				return null;
			}
		}

		internal static bool ApplyLock(Image plate, TMP_Text text)
		{
			return Apply(Lock, plate, text);
		}

		internal static bool ApplyPage(Image plate, TMP_Text text)
		{
			return Apply(Page, plate, text);
		}

		private static bool Apply(Sprite icon, Image plate, TMP_Text text)
		{
			if (icon == null || plate == null)
			{
				return false;
			}
			if (plate.sprite != icon)
			{
				plate.sprite = icon;
			}
			plate.type = Image.Type.Simple;
			plate.color = Color.white;
			plate.enabled = true;
			if (text != null && text.enabled)
			{
				text.enabled = false;
			}
			return true;
		}
	}
	internal static class ItemStyle
	{
		internal struct Resolved
		{
			internal int Position;

			internal Color Text;

			internal Color Plate;

			internal float Alpha;

			internal int Font;

			internal float Scale;
		}

		private const string TagPosition = "SNDS_POS";

		private const string TagText = "SNDS_TEXT";

		private const string TagPlate = "SNDS_PLATE";

		private const string TagFont = "SNDS_FONT";

		private const string TagScale = "SNDS_SIZE";

		private const string TagAlpha = "SNDS_ALPHA";

		internal const string LockTag = "QS_LOCK";

		private const string PrefKey = "snd.styles2";

		private static Dictionary<string, string[]> StyleMemory;

		private static bool _dirty;

		internal static Resolved For(GameItem item)
		{
			Resolved resolved = default(Resolved);
			resolved.Position = Settings.Position;
			resolved.Text = Settings.TextColor;
			resolved.Plate = Settings.PlateColor;
			resolved.Alpha = Settings.PlateAlpha;
			resolved.Font = Settings.FontIndex;
			resolved.Scale = Settings.FontScale;
			Resolved style = resolved;
			if (TryInt(item, "SNDS_POS", out var value))
			{
				style.Position = value;
			}
			string text = Read(item, "SNDS_TEXT");
			if (!string.IsNullOrEmpty(text) && TryParse(text, out var color))
			{
				style.Text = color;
			}
			text = Read(item, "SNDS_PLATE");
			if (!string.IsNullOrEmpty(text) && TryParse(text, out var color2))
			{
				style.Plate = color2;
			}
			if (TryInt(item, "SNDS_FONT", out value))
			{
				style.Font = ((value == 1) ? 1 : 0);
				if (value != style.Font)
				{
					MigrateFont(item, style.Font);
				}
			}
			else
			{
				string text2 = Read(item, "SNDS_FONT");
				if (!string.IsNullOrEmpty(text2))
				{
					style.Font = MapLegacyFont(text2, Settings.FontIndex);
					MigrateFont(item, style.Font);
				}
			}
			if (TryFloat(item, "SNDS_SIZE", out var value2))
			{
				style.Scale = value2;
			}
			if (TryFloat(item, "SNDS_ALPHA", out value2))
			{
				style.Alpha = Mathf.Clamp01(value2);
			}
			RestoreFromMemory(item, ref style);
			return style;
		}

		internal static bool IsLocked(GameItem item)
		{
			try
			{
				if (item == null || !item.IsTag("QS_LOCK"))
				{
					return false;
				}
				return item.GetTagReadonly("QS_LOCK").valueString != "0";
			}
			catch
			{
				return false;
			}
		}

		internal static int Signature(GameItem item)
		{
			if (item == null)
			{
				return 0;
			}
			return ((((((17 * 31 + ((Read(item, "SNDS_POS") != null) ? 1 : 0)) * 31 + (Read(item, "SNDS_TEXT") ?? "").GetHashCode()) * 31 + (Read(item, "SNDS_PLATE") ?? "").GetHashCode()) * 31 + (Read(item, "SNDS_FONT") ?? "").GetHashCode()) * 31 + (Read(item, "SNDS_SIZE") ?? "").GetHashCode()) * 31 + (Read(item, "SNDS_ALPHA") ?? "").GetHashCode()) * 31 + (IsLocked(item) ? 7 : 3);
		}

		internal static bool HasAny(GameItem item)
		{
			if (Read(item, "SNDS_POS") == null && Read(item, "SNDS_TEXT") == null && Read(item, "SNDS_PLATE") == null && Read(item, "SNDS_FONT") == null && Read(item, "SNDS_SIZE") == null)
			{
				return Read(item, "SNDS_ALPHA") != null;
			}
			return true;
		}

		private static string KeyOf(GameItem item)
		{
			if (item == null)
			{
				return null;
			}
			string text = "";
			try
			{
				text = item.identifier ?? "";
			}
			catch
			{
			}
			try
			{
				if (GeneralHelper.HasCustomName(item))
				{
					GeneralHelper.GetCustomName(item);
				}
			}
			catch
			{
			}
			if (string.IsNullOrEmpty(text))
			{
				return null;
			}
			return text + "|";
		}

		private static void EnsureLoaded()
		{
			if (StyleMemory != null)
			{
				return;
			}
			StyleMemory = new Dictionary<string, string[]>(StringComparer.Ordinal);
			try
			{
				string @string = PlayerPrefs.GetString("snd.styles2", "");
				if (string.IsNullOrEmpty(@string))
				{
					return;
				}
				string[] array = @string.Split('\n');
				foreach (string text in array)
				{
					int num = text.IndexOf('\t');
					if (num <= 0)
					{
						continue;
					}
					string key = text.Substring(0, num);
					string[] array2 = text.Substring(num + 1).Split('|');
					if (array2.Length == 6)
					{
						if (TryLegacyFont(array2[3], out var font))
						{
							array2[3] = font.ToString();
						}
						StyleMemory[key] = array2;
					}
				}
			}
			catch
			{
			}
		}

		private static void Save()
		{
			if (StyleMemory == null)
			{
				return;
			}
			try
			{
				StringBuilder stringBuilder = new StringBuilder();
				foreach (KeyValuePair<string, string[]> item in StyleMemory)
				{
					if (stringBuilder.Length > 0)
					{
						stringBuilder.Append('\n');
					}
					stringBuilder.Append(item.Key).Append('\t').Append(string.Join("|", item.Value));
				}
				PlayerPrefs.SetString("snd.styles2", stringBuilder.ToString());
				PlayerPrefs.Save();
			}
			catch
			{
			}
		}

		private static void Remember(GameItem item, int index, string value)
		{
			string text = KeyOf(item);
			if (!string.IsNullOrEmpty(text))
			{
				EnsureLoaded();
				if (!StyleMemory.TryGetValue(text, out var value2))
				{
					value2 = new string[6];
					StyleMemory[text] = value2;
				}
				if (index >= 0)
				{
					value2[index] = value;
				}
				_dirty = true;
			}
		}

		private static void RememberSave()
		{
			if (_dirty)
			{
				_dirty = false;
				Save();
			}
		}

		internal static void SetPosition(GameItem item, int pos)
		{
			Write(item, "SNDS_POS", pos.ToString());
			Remember(item, 0, pos.ToString());
			RememberSave();
		}

		internal static void SetText(GameItem item, Color color)
		{
			Write(item, "SNDS_TEXT", ToHex(color));
			Remember(item, 1, ToHex(color));
			RememberSave();
		}

		internal static void SetPlate(GameItem item, Color color)
		{
			Write(item, "SNDS_PLATE", ToHex(color));
			Remember(item, 2, ToHex(color));
			RememberSave();
		}

		internal static void SetFont(GameItem item, int font)
		{
			Write(item, "SNDS_FONT", font.ToString());
			Remember(item, 3, font.ToString());
			RememberSave();
		}

		internal static int FontOf(GameItem item)
		{
			if (TryInt(item, "SNDS_FONT", out var value))
			{
				return (value == 1) ? 1 : 0;
			}
			string text = KeyOf(item);
			if (!string.IsNullOrEmpty(text))
			{
				EnsureLoaded();
				if (StyleMemory.TryGetValue(text, out var value2) && TryLegacyFont(value2[3], out var font))
				{
					return font;
				}
			}
			return Settings.FontIndex;
		}

		internal static void SetScale(GameItem item, float scale)
		{
			scale = Mathf.Clamp(scale, 0.01f, 1.2f);
			string value = scale.ToString("0.00", CultureInfo.InvariantCulture);
			Write(item, "SNDS_SIZE", value);
			Remember(item, 4, value);
			RememberSave();
		}

		internal static void SetAlpha(GameItem item, float alpha)
		{
			string value = alpha.ToString("0.00", CultureInfo.InvariantCulture);
			Write(item, "SNDS_ALPHA", value);
			Remember(item, 5, value);
			RememberSave();
		}

		private static void RestoreFromMemory(GameItem item, ref Resolved style)
		{
			string text = KeyOf(item);
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			EnsureLoaded();
			if (StyleMemory.TryGetValue(text, out var value))
			{
				bool flag = false;
				if (!TryInt(item, "SNDS_POS", out var value2) && int.TryParse(value[0], out var result))
				{
					style.Position = result;
					Write(item, "SNDS_POS", result.ToString());
					flag = true;
				}
				if (Read(item, "SNDS_TEXT") == null && TryParse(value[1], out var color))
				{
					style.Text = color;
					Write(item, "SNDS_TEXT", value[1]);
					flag = true;
				}
				if (Read(item, "SNDS_PLATE") == null && TryParse(value[2], out var color2))
				{
					style.Plate = color2;
					Write(item, "SNDS_PLATE", value[2]);
					flag = true;
				}
				if (!TryInt(item, "SNDS_FONT", out value2) && TryLegacyFont(value[3], out var font))
				{
					style.Font = font;
					Write(item, "SNDS_FONT", font.ToString());
					flag = true;
				}
				if (!TryFloat(item, "SNDS_SIZE", out var value3) && float.TryParse(value[4], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
				{
					style.Scale = result2;
					Write(item, "SNDS_SIZE", value[4]);
					flag = true;
				}
				if (!TryFloat(item, "SNDS_ALPHA", out value3) && float.TryParse(value[5], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3))
				{
					style.Alpha = result3;
					Write(item, "SNDS_ALPHA", value[5]);
					flag = true;
				}
				if (flag)
				{
					ModEntry.Log?.Log("[STYLE] restored for " + text);
				}
			}
		}

		internal static void Clear(GameItem item)
		{
			ClearTag(item, "SNDS_POS");
			ClearTag(item, "SNDS_TEXT");
			ClearTag(item, "SNDS_PLATE");
			ClearTag(item, "SNDS_FONT");
			ClearTag(item, "SNDS_SIZE");
			ClearTag(item, "SNDS_ALPHA");
			string text = KeyOf(item);
			if (!string.IsNullOrEmpty(text))
			{
				EnsureLoaded();
				if (StyleMemory.Remove(text))
				{
					Save();
				}
			}
		}

		internal static string ToHex(Color color)
		{
			return "#" + Mathf.Clamp(Mathf.RoundToInt(color.r * 255f), 0, 255).ToString("X2") + Mathf.Clamp(Mathf.RoundToInt(color.g * 255f), 0, 255).ToString("X2") + Mathf.Clamp(Mathf.RoundToInt(color.b * 255f), 0, 255).ToString("X2");
		}

		internal static bool TryParse(string hex, out Color color)
		{
			color = Color.white;
			if (string.IsNullOrEmpty(hex))
			{
				return false;
			}
			if (hex.Length == 6)
			{
				hex = "#" + hex;
			}
			if (hex.Length < 7 || hex[0] != '#')
			{
				return false;
			}
			try
			{
				color = new Color((float)Convert.ToInt32(hex.Substring(1, 2), 16) / 255f, (float)Convert.ToInt32(hex.Substring(3, 2), 16) / 255f, (float)Convert.ToInt32(hex.Substring(5, 2), 16) / 255f, 1f);
				return true;
			}
			catch
			{
				return false;
			}
		}

		private static bool TryLegacyFont(string raw, out int font)
		{
			font = 0;
			if (string.IsNullOrEmpty(raw))
			{
				return false;
			}
			string text = raw.Trim();
			if (text.Length == 0)
			{
				return false;
			}
			if (int.TryParse(text, out var result))
			{
				font = ((result == 1) ? 1 : 0);
				return true;
			}
			if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
			{
				font = ((Mathf.RoundToInt(result2) == 1) ? 1 : 0);
				return true;
			}
			return false;
		}

		private static int MapLegacyFont(string raw, int fallback)
		{
			if (!TryLegacyFont(raw, out var font))
			{
				return Mathf.Clamp(fallback, 0, 1);
			}
			return font;
		}

		private static void MigrateFont(GameItem item, int font)
		{
			Write(item, "SNDS_FONT", font.ToString());
			Remember(item, 3, font.ToString());
			RememberSave();
		}

		private static string Read(GameItem item, string tag)
		{
			try
			{
				return (item != null && item.IsTag(tag)) ? item.GetTagReadonly(tag).valueString : null;
			}
			catch
			{
				return null;
			}
		}

		private static bool TryInt(GameItem item, string tag, out int value)
		{
			value = 0;
			string text = Read(item, tag);
			if (!string.IsNullOrEmpty(text))
			{
				return int.TryParse(text, out value);
			}
			return false;
		}

		private static bool TryFloat(GameItem item, string tag, out float value)
		{
			value = 0f;
			string text = Read(item, tag);
			if (!string.IsNullOrEmpty(text))
			{
				return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
			}
			return false;
		}

		private static void Write(GameItem item, string tag, string value)
		{
			try
			{
				item.ModifyTag(tag, delegate(TagState state)
				{
					state.Enable().SetString(value);
				});
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("style tag " + tag + ": " + ex.Message);
			}
		}

		private static void ClearTag(GameItem item, string tag)
		{
			try
			{
				item.DisableTag(tag);
			}
			catch
			{
			}
		}
	}
	internal static class LabelOverlay
	{
		private sealed class Entry
		{
			internal TreeNodeRender Root;

			internal TMP_Text Text;

			internal TreeNodeRender LockRoot;

			internal TMP_Text LockText;

			internal TreeNodeRender PageRoot;

			internal TMP_Text PageText;

			internal TreeNodeRender FakeRoot;

			internal TMP_Text FakeText;

			internal string LastName;

			internal int LastStyle = -1;

			internal Rect LastBounds;

			internal Vector3 LastWorld;

			internal Vector2 LastLockPos;

			internal bool LockPosValid;

			internal Vector2 LastPagePos;

			internal bool PagePosValid;

			internal bool LockBadgeOn;

			internal bool PageBadgeOn;

			internal ItemStyle.Resolved Style;

			internal Color WantedColor = Color.white;

			internal bool StyleValid;

			internal float LastFontSize = -1f;

			internal string LastIdentifier;

			internal string FitText;

			internal float FitFont = -1f;

			internal float FitWidth = -1f;

			internal float FitFontResult = -1f;

			internal int BadFrames;

			internal int HealStage;

			internal int LastTrackFrame = -1;

			internal int DiagFrame = -1;
		}

		private const string LabelName = "SND_Label";

		private const float MinFontSize = 7f;

		private const float MaxFontSize = 30f;

		private const float CleanupInterval = 5f;

		private static readonly ConditionalWeakTable<GameItemElement, Entry> Cache = new ConditionalWeakTable<GameItemElement, Entry>();

		private static readonly List<GameItemElement> Live = new List<GameItemElement>();

		private static readonly List<GameItemElement> Walk = new List<GameItemElement>();

		private static readonly Vector3[] Corners = new Vector3[4];

		private static bool _dirty = true;

		private static bool _busy;

		private static int _hideTick;

		private static bool _wasDragging;

		private static readonly List<GameItemElement> AllElements = new List<GameItemElement>();

		private static readonly HashSet<GameItemElement> AllElementSet = new HashSet<GameItemElement>();

		private const int StaggerPeriod = 10;

		private static int _frame;

		private static bool _errorLogged;

		private static int _errorCount;

		private static float _nextCleanup;

		private static int _created;

		private static float _lastLoggedScale = -1f;

		private static TMP_FontAsset _bodyFont;

		private static TMP_FontAsset _lubriFont;

		private static TMP_FontAsset _factoryFont;

		private static bool _factoryFontLogged;

		private static bool _factoryFontHasCjk;

		private static bool _factoryFontHasCjkChecked;

		private const string ItemNameProbe = "水食物模组材料能量电池酒精工具识别卡医疗品日用品化学用品";

		private static HashSet<string> _probeLogged;

		private static readonly Dictionary<int, TMP_FontAsset> StaticCopies = new Dictionary<int, TMP_FontAsset>();

		private static bool _probedAllFonts;

		private static string _fontDiagLastTag;

		private const float BadgeFontSize = 10f;

		private const float MinWrapFontSize = 6f;

		private const int EmptyFramesBeforeHeal = 4;

		private const int MaxHealStages = 2;

		private const int DiagDelayFrames = 20;

		private static Sprite _softPlate;

		private static readonly Dictionary<GameItemElement, GameObject> DragBadges = new Dictionary<GameItemElement, GameObject>();

		private static readonly List<GameItemElement> Locked = new List<GameItemElement>();

		private static TreeNodeRender _dragBadge;

		private static TMP_Text _dragBadgeText;

		private static Canvas _dragCanvas;

		private static readonly List<GameItemElement> DraggedScratch = new List<GameItemElement>();

		private static readonly List<GameItemElement> PagedDraggedScratch = new List<GameItemElement>();

		private static readonly Dictionary<GameItemElement, GameObject> DragPageBadges = new Dictionary<GameItemElement, GameObject>();

		internal static bool AnyDragging { get; private set; }

		internal static void MarkDirty()
		{
			_dirty = true;
		}

		internal static void Refresh(GameItemElement element)
		{
			if (element == null)
			{
				return;
			}
			try
			{
				RefreshCore(element);
			}
			catch (Exception e)
			{
				ReportError(e);
			}
		}

		private static void RefreshCore(GameItemElement element)
		{
			if (element.handler == null || element.isDebugMenu)
			{
				Remove(element);
				return;
			}
			string text = null;
			if (Settings.Enabled && GeneralHelper.HasCustomName(element))
			{
				text = GeneralHelper.GetCustomName(element);
			}
			if (string.IsNullOrEmpty(text))
			{
				Remove(element);
				return;
			}
			RefreshLockBadge(element);
			if (TryGetBounds(element, out var bounds) && !AnyDragging && !Input.GetMouseButton(0))
			{
				int num = Settings.StyleSignature ^ ItemStyle.Signature(element);
				Entry orCreateValue = Cache.GetOrCreateValue(element);
				if (AllElementSet.Add(element))
				{
					AllElements.Add(element);
				}
				string text2 = IdentifierOf(element);
				if (!string.Equals(orCreateValue.LastIdentifier, text2, StringComparison.Ordinal) || orCreateValue.LastName != text)
				{
					orCreateValue.StyleValid = false;
					orCreateValue.LastStyle = -1;
					orCreateValue.LastFontSize = -1f;
					orCreateValue.LastIdentifier = text2;
					orCreateValue.FitText = null;
					orCreateValue.FitFont = -1f;
					orCreateValue.FitWidth = -1f;
					orCreateValue.FitFontResult = -1f;
				}
				if ((!(orCreateValue.Root != null) || !(orCreateValue.Text != null) || orCreateValue.LastStyle != num || !(orCreateValue.LastName == text) || !SameBounds(orCreateValue.LastBounds, bounds) || !SameWorld(orCreateValue.LastWorld, element.handler.rectTransform.position) || !(orCreateValue.Text.text == text)) && Build(element, orCreateValue, text, num, bounds) && !Live.Contains(element))
				{
					Live.Add(element);
				}
			}
		}

		private static bool TryGetBounds(TreeNodeRender iconNode, TreeNodeRender spaceNode, out Rect bounds)
		{
			bounds = default(Rect);
			if (iconNode == null || spaceNode == null)
			{
				return false;
			}
			RectTransform rectTransform = iconNode.rectTransform;
			RectTransform rectTransform2 = spaceNode.rectTransform;
			if (rectTransform == null || rectTransform2 == null)
			{
				return false;
			}
			rectTransform.GetWorldCorners(Corners);
			Vector2 lhs = rectTransform2.InverseTransformPoint(Corners[0]);
			Vector2 rhs = rectTransform2.InverseTransformPoint(Corners[1]);
			Vector2 lhs2 = rectTransform2.InverseTransformPoint(Corners[2]);
			Vector2 rhs2 = rectTransform2.InverseTransformPoint(Corners[3]);
			Vector2 vector = Vector2.Min(Vector2.Min(lhs, rhs), Vector2.Min(lhs2, rhs2));
			Vector2 vector2 = Vector2.Max(Vector2.Max(lhs, rhs), Vector2.Max(lhs2, rhs2));
			float num = vector2.x - vector.x;
			float num2 = vector2.y - vector.y;
			if (num < 1f || num2 < 1f)
			{
				Rect rect = rectTransform2.rect;
				if (rect.width >= 1f && rect.height >= 1f)
				{
					bounds = new Rect(0f, 0f, rect.width, rect.height);
					return true;
				}
				return false;
			}
			Vector2 min = rectTransform2.rect.min;
			bounds = new Rect(vector.x - min.x, vector.y - min.y, num, num2);
			return true;
		}

		private static bool TryGetBounds(GameItemElement element, out Rect bounds)
		{
			return TryGetBounds(element.background, element.handler, out bounds);
		}

		private static string IdentifierOf(GameItemElement element)
		{
			try
			{
				return element?.identifier;
			}
			catch
			{
				return null;
			}
		}

		private static bool SameWorld(Vector3 a, Vector3 b)
		{
			if (Mathf.Abs(a.x - b.x) < 0.5f)
			{
				return Mathf.Abs(a.y - b.y) < 0.5f;
			}
			return false;
		}

		private static bool SameBounds(Rect a, Rect b)
		{
			if (Mathf.Abs(a.x - b.x) < 0.5f && Mathf.Abs(a.y - b.y) < 0.5f && Mathf.Abs(a.width - b.width) < 0.5f)
			{
				return Mathf.Abs(a.height - b.height) < 0.5f;
			}
			return false;
		}

		private static bool Build(GameItemElement element, Entry entry, string name, int style, Rect bounds)
		{
			if (entry.Root == null)
			{
				TreeNodeRender treeNodeRender = CreateRoot(LabelParent(element), "SND_Label");
				if (treeNodeRender == null)
				{
					return false;
				}
				TreeNodeRender treeNodeRender2 = CreateText(treeNodeRender);
				if (treeNodeRender2 == null)
				{
					UnityEngine.Object.Destroy(treeNodeRender.gameObject);
					return false;
				}
				entry.Root = treeNodeRender;
				entry.Text = treeNodeRender2.text;
			}
			Apply(element, entry, name, style, bounds);
			if (_created == 0)
			{
				ModEntry.Log?.Log("first label drawn: '" + name + "' rect " + bounds.width.ToString("0.#") + "x" + bounds.height.ToString("0.#") + " grid " + UISettings.current.gridSize + " active=" + entry.Root.gameObject.activeInHierarchy + " img=" + entry.Root.image.enabled + " tmp=" + entry.Text.enabled + " font=" + (entry.Text.font != null) + " size=" + entry.Root.rectTransform.sizeDelta.ToString("0.#"));
			}
			_created++;
			return true;
		}

		private static TreeNodeRender LabelParent(GameItemElement element)
		{
			try
			{
				return element?.handler;
			}
			catch
			{
				return null;
			}
		}

		private static TreeNodeRender CreateRoot(TreeNodeRender parent, string labelName)
		{
			try
			{
				if (RenderHandler.current == null || parent == null)
				{
					return null;
				}
				TreeNodeRender treeNodeRender = TreeNodeRender.Instantiate();
				if (treeNodeRender == null || treeNodeRender.image == null || treeNodeRender.rectTransform == null)
				{
					if (treeNodeRender != null)
					{
						UnityEngine.Object.Destroy(treeNodeRender.gameObject);
					}
					return null;
				}
				treeNodeRender.SetParent(parent);
				treeNodeRender.gameObject.name = labelName;
				treeNodeRender.image.sprite = null;
				treeNodeRender.image.type = Image.Type.Simple;
				treeNodeRender.image.raycastTarget = false;
				treeNodeRender.image.enabled = true;
				treeNodeRender.gameObject.SetActive(value: true);
				treeNodeRender.rectTransform.SetAsLastSibling();
				return treeNodeRender;
			}
			catch (Exception e)
			{
				ReportError(e);
				return null;
			}
		}

		private static void EnsureFake(GameItemElement element, Entry entry)
		{
			if (entry.FakeRoot != null)
			{
				return;
			}
			TreeNodeRender fakeMiddle = element.fakeMiddle;
			if (fakeMiddle == null)
			{
				return;
			}
			TreeNodeRender treeNodeRender = CreateRoot(fakeMiddle, "SND_Label_Drag");
			if (!(treeNodeRender == null))
			{
				TreeNodeRender treeNodeRender2 = CreateText(treeNodeRender);
				if (treeNodeRender2 == null)
				{
					UnityEngine.Object.Destroy(treeNodeRender.gameObject);
					return;
				}
				entry.FakeRoot = treeNodeRender;
				entry.FakeText = treeNodeRender2.text;
				treeNodeRender.gameObject.SetActive(value: false);
			}
		}

		private static TreeNodeRender CreateText(TreeNodeRender parent)
		{
			try
			{
				TreeNodeRender treeNodeRender = TreeNodeRender.InstantiateText();
				if (treeNodeRender == null || treeNodeRender.text == null || treeNodeRender.rectTransform == null)
				{
					if (treeNodeRender != null)
					{
						UnityEngine.Object.Destroy(treeNodeRender.gameObject);
					}
					return null;
				}
				treeNodeRender.SetParent(parent);
				treeNodeRender.gameObject.name = "SND_Label_Text";
				treeNodeRender.rectTransform.anchorMin = Vector2.zero;
				treeNodeRender.rectTransform.anchorMax = Vector2.one;
				treeNodeRender.rectTransform.offsetMin = new Vector2(1f, 0f);
				treeNodeRender.rectTransform.offsetMax = new Vector2(-1f, 0f);
				TextMeshProUGUI text = treeNodeRender.text;
				text.enableAutoSizing = false;
				text.fontSize = 7f;
				text.alignment = TextAlignmentOptions.Center;
				text.fontStyle = FontStyles.Normal;
				text.color = Color.white;
				text.raycastTarget = false;
				text.enableWordWrapping = false;
				text.overflowMode = TextOverflowModes.Overflow;
				text.enabled = true;
				treeNodeRender.gameObject.SetActive(value: true);
				return treeNodeRender;
			}
			catch (Exception e)
			{
				ReportError(e);
				return null;
			}
		}

		private static void Apply(GameItemElement element, Entry entry, string name, int style, Rect bounds)
		{
			entry.LastName = name;
			entry.LastStyle = style;
			entry.LastBounds = bounds;
			ApplyTo(element, entry, entry.Root, entry.Text, bounds);
			if (Settings.HideOtherNameLabels)
			{
				HideGameLabel(element, name, entry.Text, entry.FakeText);
			}
			if (entry.FakeRoot != null && TryGetBounds(element.fakeBackground, element.fakeMiddle, out var bounds2) && Settings.Enabled && BeingDragged(element))
			{
				ApplyTo(element, entry, entry.FakeRoot, entry.FakeText, bounds2);
			}
		}

		private static void SnapshotFactoryFont(TMP_Text text)
		{
			if (_factoryFont != null || text == null || text.font == null)
			{
				return;
			}
			try
			{
				_factoryFont = text.font;
				if (!_factoryFontLogged)
				{
					_factoryFontLogged = true;
					string message = "[FONT] initial=" + _factoryFont.name + " atlas=" + _factoryFont.atlasPopulationMode;
					if (ModEntry.Log != null)
					{
						ModEntry.Log.Log(message);
					}
					else
					{
						UnityEngine.Debug.Log(message);
					}
				}
			}
			catch
			{
				_factoryFont = null;
			}
		}

		private static bool IsValidPositive(float v)
		{
			if (!float.IsNaN(v) && !float.IsInfinity(v))
			{
				return v > 0f;
			}
			return false;
		}

		internal static TMP_FontAsset ItemFont(int fontIndex)
		{
			ProbeAllFonts();
			if (fontIndex == 0 && _bodyFont != null)
			{
				LogFontDiagnosis(_bodyFont, "cache", null);
				return _bodyFont;
			}
			if (fontIndex == 0)
			{
				TMP_FontAsset tMP_FontAsset = SimplifiedChineseFont();
				if (tMP_FontAsset != null && PassesItemNameProbe(tMP_FontAsset))
				{
					TMP_FontAsset tMP_FontAsset2 = AsStatic(tMP_FontAsset);
					if (tMP_FontAsset2 == tMP_FontAsset)
					{
						EnableMultiAtlas(tMP_FontAsset);
					}
					_bodyFont = tMP_FontAsset2;
					LogFontDiagnosis(_bodyFont, "cn", null);
					return _bodyFont;
				}
				if (_factoryFont != null)
				{
					if (!_factoryFontHasCjkChecked)
					{
						_factoryFontHasCjkChecked = true;
						_factoryFontHasCjk = PassesItemNameProbe(_factoryFont);
					}
					if (_factoryFontHasCjk)
					{
						_bodyFont = _factoryFont;
						LogFontDiagnosis(_bodyFont, "factory", null);
						return _bodyFont;
					}
					TMP_FontAsset tMP_FontAsset3 = SharedBodyFallback();
					EnableMultiAtlas(tMP_FontAsset3);
					_bodyFont = tMP_FontAsset3;
					LogFontDiagnosis(tMP_FontAsset3, "fallback", "snap=yes cached=yes");
					return tMP_FontAsset3;
				}
				TMP_FontAsset tMP_FontAsset4 = SharedBodyFallback();
				EnableMultiAtlas(tMP_FontAsset4);
				LogFontDiagnosis(tMP_FontAsset4, "fallback", "snap=no cached=no");
				return tMP_FontAsset4;
			}
			TMP_FontAsset tMP_FontAsset5 = SharedBodyFallback();
			EnableMultiAtlas(tMP_FontAsset5);
			return tMP_FontAsset5;
		}

		private static TMP_FontAsset SharedBodyFallback()
		{
			TMP_FontAsset tMP_FontAsset = LubriFont();
			if (tMP_FontAsset != null)
			{
				return tMP_FontAsset;
			}
			try
			{
				if (TMP_Settings.defaultFontAsset != null)
				{
					return TMP_Settings.defaultFontAsset;
				}
			}
			catch
			{
			}
			try
			{
				if (FontLoader.Instance != null && FontLoader.Instance.notoSans != null)
				{
					return FontLoader.Instance.notoSans;
				}
			}
			catch
			{
			}
			return LubriFont();
		}

		private static TMP_FontAsset SimplifiedChineseFont()
		{
			try
			{
				FontLoader instance = FontLoader.Instance;
				if (instance != null && instance.simplifiedChineseFont != null)
				{
					return instance.simplifiedChineseFont;
				}
			}
			catch
			{
			}
			return null;
		}

		private static TMP_FontAsset AsStatic(TMP_FontAsset src)
		{
			if (src == null || src.atlasPopulationMode != AtlasPopulationMode.Dynamic)
			{
				return src;
			}
			int instanceID = src.GetInstanceID();
			if (StaticCopies.TryGetValue(instanceID, out var value) && value != null)
			{
				return value;
			}
			try
			{
				TMP_FontAsset tMP_FontAsset = UnityEngine.Object.Instantiate(src);
				tMP_FontAsset.name = src.name + "#static";
				tMP_FontAsset.atlasPopulationMode = AtlasPopulationMode.Static;
				StaticCopies[instanceID] = tMP_FontAsset;
				ModEntry.Log?.Log("[FONT] static copy: " + src.name + " → " + tMP_FontAsset.name);
				return tMP_FontAsset;
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("[FONT] static copy failed: " + ex.Message);
				return src;
			}
		}

		private static void ProbeAllFonts()
		{
			if (_probedAllFonts)
			{
				return;
			}
			try
			{
				FontLoader instance = FontLoader.Instance;
				if (instance == null)
				{
					return;
				}
				_probedAllFonts = true;
				TMP_FontAsset[] array = new TMP_FontAsset[13]
				{
					instance.simplifiedChineseFont, instance.simplifiedChineseHandwrittenFont, instance.japaneseFont, instance.japaneseHandwrittenFont, instance.japaneseScifiFont, instance.koreanFont, instance.westernFont, instance.notoSans, instance.notoSans_Normal, instance.notoSans_Bold,
					instance.notoSerif, instance.rubik, instance.lubrifont
				};
				for (int i = 0; i < array.Length; i++)
				{
					if (array[i] != null)
					{
						PassesItemNameProbe(array[i]);
					}
				}
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("[FONT-PROBE] scan failed: " + ex.Message);
			}
		}

		private static bool PassesItemNameProbe(TMP_FontAsset font)
		{
			if (font == null)
			{
				return false;
			}
			try
			{
				List<char> missingCharacters;
				bool flag = font.HasCharacters("水食物模组材料能量电池酒精工具识别卡医疗品日用品化学用品", out missingCharacters);
				if (_probeLogged == null)
				{
					_probeLogged = new HashSet<string>();
				}
				if (_probeLogged.Count < 12 && _probeLogged.Add(font.name))
				{
					string text = "null";
					int num = 0;
					int num2 = 0;
					try
					{
						Texture2D atlasTexture = font.atlasTexture;
						if (atlasTexture != null)
						{
							text = atlasTexture.width + "x" + atlasTexture.height;
						}
						if (font.atlasTextures != null)
						{
							num = font.atlasTextures.Length;
						}
						if (font.characterTable != null)
						{
							num2 = font.characterTable.Count;
						}
					}
					catch
					{
					}
					ModEntry.Log?.Log("[FONT-PROBE] font=" + font.name + " ok=" + (flag ? 1 : 0) + " atlas=" + font.atlasPopulationMode.ToString() + " tex=" + text + " atlases=" + num + " glyphs=" + num2 + " mat=" + ((font.material != null) ? 1 : 0) + " missing=" + ((missingCharacters == null || missingCharacters.Count == 0) ? "-" : new string(missingCharacters.ToArray())));
				}
				return flag;
			}
			catch
			{
				return false;
			}
		}

		private static void LogFontDiagnosis(TMP_FontAsset picked, string src, string extra)
		{
			string text = ((extra != null) ? (src + " " + extra) : src);
			if (_fontDiagLastTag == text)
			{
				return;
			}
			_fontDiagLastTag = text;
			string message = "[FONT] role=0 picked=" + ((picked != null) ? picked.name : "null") + " src=" + text + " atlas=" + ((picked != null) ? picked.atlasPopulationMode.ToString() : "n/a");
			try
			{
				if (ModEntry.Log != null)
				{
					ModEntry.Log.Log(message);
				}
				else
				{
					UnityEngine.Debug.Log(message);
				}
			}
			catch
			{
				UnityEngine.Debug.Log(message);
			}
		}

		private static string EnableMultiAtlas(TMP_FontAsset asset)
		{
			bool flag = false;
			bool flag2 = false;
			try
			{
				if (asset == null || asset.atlasPopulationMode != AtlasPopulationMode.Dynamic)
				{
					return "multi=n/a tryAdd=n/a multi2=n/a";
				}
				flag = asset.isMultiAtlasTexturesEnabled;
				if (!flag)
				{
					asset.isMultiAtlasTexturesEnabled = true;
				}
				flag2 = asset.isMultiAtlasTexturesEnabled;
			}
			catch
			{
				return "multi=err tryAdd=n/a multi2=err";
			}
			return "multi=" + flag + " tryAdd=n/a multi2=" + flag2;
		}

		internal static TMP_FontAsset ResolveFontForApi(int role)
		{
			return ItemFont(role);
		}

		private static TMP_FontAsset LubriFont()
		{
			if (_lubriFont != null)
			{
				return _lubriFont;
			}
			try
			{
				if (FontLoader.Instance != null && FontLoader.Instance.lubrifont != null)
				{
					_lubriFont = FontLoader.Instance.lubrifont;
				}
			}
			catch
			{
			}
			return _lubriFont;
		}

		private static void HideGameLabel(GameItemElement element, string name, TMP_Text mine, TMP_Text myFake)
		{
			if (element == null || string.IsNullOrEmpty(name))
			{
				return;
			}
			try
			{
				TreeNodeRender handler = element.handler;
				if (handler == null || handler.rectTransform == null)
				{
					return;
				}
				TMP_Text[] componentsInChildren = handler.rectTransform.GetComponentsInChildren<TMP_Text>(includeInactive: true);
				foreach (TMP_Text tMP_Text in componentsInChildren)
				{
					if (!(tMP_Text == null) && !(tMP_Text == mine) && !(tMP_Text == myFake) && tMP_Text.enabled && tMP_Text.text == name)
					{
						tMP_Text.enabled = false;
					}
				}
			}
			catch
			{
			}
		}

		private static void ApplyTo(GameItemElement element, Entry entry, TreeNodeRender root, TMP_Text text, Rect bounds)
		{
			if (root == null || text == null)
			{
				return;
			}
			SnapshotFactoryFont(text);
			ItemStyle.Resolved style = (entry.Style = ItemStyle.For(element));
			entry.WantedColor = WantedColor(element, style);
			entry.StyleValid = true;
			if (element != null && element.contentWindow != null && bounds.height > 2f && bounds.width > 2f)
			{
				float num = bounds.width * 0.14f;
				float num2 = bounds.height * 0.1f;
				float num3 = ((style.Position == 0) ? (bounds.height * 0.16f) : (bounds.height * 0.1f));
				bounds = new Rect(bounds.xMin + num, bounds.yMin + num3, Mathf.Max(1f, bounds.width - num * 2f), Mathf.Max(1f, bounds.height - num2 - num3));
			}
			float height = bounds.height;
			float width = bounds.width;
			float num4 = Mathf.Clamp(style.Scale, 0.01f, 1.2f);
			float font = Mathf.Max(1f, Mathf.Clamp(Mathf.Min(height, width) * 0.42f, 7f, 30f) * num4);
			font = WrapToWidth(entry.LastName, width - 2f, font, height, out var display, out var lines);
			float num6;
			if (lines > 1)
			{
				float num5 = Mathf.Max(7f, font * 0.9f);
				num6 = Mathf.Min(height, (float)lines * num5 * 1.25f + 2f);
			}
			else
			{
				num6 = Mathf.Min(height, Mathf.Max(font * 1.4f, 9f));
			}
			font = Mathf.Clamp(num6 / 1.4f, Mathf.Min(7f, font), font);
			if (Mathf.Abs(num4 - _lastLoggedScale) > 0.001f)
			{
				_lastLoggedScale = num4;
				ModEntry.Log?.Log("[SIZE] label scale=" + num4.ToString("0.00") + " font=" + font.ToString("0.00") + " lines=" + lines + " plate=" + width.ToString("0.0") + "x" + num6.ToString("0.0"));
			}
			float y = style.Position switch
			{
				1 => bounds.yMax - num6, 
				2 => bounds.center.y - num6 * 0.5f, 
				_ => bounds.yMin, 
			};
			RectTransform rectTransform = root.rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(0f, 0f);
			rectTransform.pivot = new Vector2(0f, 0f);
			rectTransform.sizeDelta = new Vector2(width, num6);
			rectTransform.anchoredPosition = new Vector2(bounds.xMin, y);
			rectTransform.localScale = Vector3.one;
			rectTransform.localRotation = Quaternion.identity;
			Color plate = style.Plate;
			plate.a *= style.Alpha;
			root.image.sprite = SoftPlate();
			root.image.type = Image.Type.Simple;
			root.image.color = plate;
			root.image.enabled = plate.a > 0.001f;
			if (element != null && element.handler != null)
			{
				entry.LastWorld = element.handler.rectTransform.position;
			}
			TMP_FontAsset tMP_FontAsset = ItemFont(style.Font);
			if (tMP_FontAsset != null && text.font != tMP_FontAsset)
			{
				text.font = tMP_FontAsset;
				entry.BadFrames = 0;
				entry.DiagFrame = -1;
			}
			if (text.text != display)
			{
				text.text = display;
				entry.BadFrames = 0;
				entry.HealStage = 0;
				entry.DiagFrame = -1;
			}
			SweepElementLockBadge(element);
			text.enableAutoSizing = false;
			text.fontSize = font;
			text.enableWordWrapping = false;
			if (!string.IsNullOrEmpty(display))
			{
				float num7 = width - 2f;
				if (entry.FitText != display || !Mathf.Approximately(entry.FitFont, font) || !Mathf.Approximately(entry.FitWidth, num7))
				{
					float num8 = LongestLineWidth(display, font);
					float min = Mathf.Min(Mathf.Max(7f, font * 0.55f), font);
					float num9 = font;
					if (num8 > num7)
					{
						float num10 = font * num7 / num8;
						if (IsValidPositive(num10))
						{
							num9 = Mathf.Clamp(num10, min, font);
						}
					}
					entry.FitText = display;
					entry.FitFont = font;
					entry.FitWidth = num7;
					entry.FitFontResult = (IsValidPositive(num9) ? num9 : font);
				}
				font = (text.fontSize = entry.FitFontResult);
			}
			TrackEmptyMesh(entry, text, element);
			text.color = style.Text;
			if (root == entry.Root)
			{
				entry.LastFontSize = font;
			}
		}

		private static void TrackEmptyMesh(Entry entry, TMP_Text text, GameItemElement element)
		{
			if (entry == null || text == null || string.IsNullOrEmpty(entry.LastName) || entry.LastTrackFrame == Time.frameCount)
			{
				return;
			}
			entry.LastTrackFrame = Time.frameCount;
			bool flag = text.textInfo != null && text.textInfo.characterCount == 0;
			entry.BadFrames = (flag ? (entry.BadFrames + 1) : 0);
			if (flag && entry.BadFrames >= 4 && entry.HealStage < 2)
			{
				entry.HealStage++;
				entry.BadFrames = 0;
				try
				{
					if (entry.HealStage == 1)
					{
						text.ForceMeshUpdate();
					}
					else
					{
						TMP_FontAsset font = text.font;
						text.font = null;
						text.font = font;
					}
				}
				catch (Exception e)
				{
					ReportError(e);
				}
				ModEntry.Log?.Log("[HEAL] stage=" + entry.HealStage + " text=" + entry.LastName + " font=" + ((text.font != null) ? text.font.name : "null") + " size=" + text.fontSize.ToString("0.0"));
			}
			if (entry.DiagFrame == -1)
			{
				entry.DiagFrame = Time.frameCount;
			}
			else if (entry.DiagFrame >= 0 && Time.frameCount - entry.DiagFrame >= 20)
			{
				DumpLateFit(entry, text, element);
				entry.DiagFrame = -2;
			}
		}

		private static void DumpLateFit(Entry entry, TMP_Text text, GameItemElement element)
		{
			try
			{
				int num = 0;
				int num2 = 0;
				int num3 = 0;
				bool flag = false;
				if (text.textInfo != null)
				{
					num = text.textInfo.characterCount;
					num3 = text.textInfo.lineCount;
					if (text.textInfo.meshInfo != null)
					{
						for (int i = 0; i < text.textInfo.meshInfo.Length; i++)
						{
							num2 += text.textInfo.meshInfo[i].vertexCount;
						}
					}
					if (num > 0 && text.textInfo.characterInfo != null)
					{
						flag = text.textInfo.characterInfo[0].isVisible;
					}
				}
				ModEntry.Log?.Log("[FITS-LATE] text=" + entry.LastName + " chars=" + num + " verts=" + num2 + " lines=" + num3 + " vis0=" + (flag ? 1 : 0) + " size=" + text.fontSize.ToString("0.0") + " font=" + ((text.font != null) ? text.font.name : "null") + " rect=" + ((text.rectTransform != null) ? (text.rectTransform.rect.width.ToString("0.0") + "x" + text.rectTransform.rect.height.ToString("0.0")) : "?") + " alpha=" + text.color.a.ToString("0.00") + " on=" + (text.isActiveAndEnabled ? 1 : 0) + " heal=" + entry.HealStage);
			}
			catch
			{
			}
		}

		private static TMP_FontAsset ResolveEntryFont(Entry entry)
		{
			return ItemFont(entry.Style.Font);
		}

		private static void MarkTextDirty(TMP_Text text)
		{
			if (text == null)
			{
				return;
			}
			try
			{
				text.SetLayoutDirty();
				text.SetVerticesDirty();
			}
			catch (Exception e)
			{
				ReportError(e);
			}
		}

		private static float WrapToWidth(string name, float avail, float font, float maxHeight, out string display, out int lines)
		{
			display = name;
			lines = 1;
			if (string.IsNullOrEmpty(name) || avail <= 1f || !IsValidPositive(font))
			{
				return font;
			}
			bool num = name.IndexOf('\n') >= 0;
			float num2 = Mathf.Max(7f, font * 0.55f);
			if (!num && EstimateTextWidth(name, num2) <= avail * 1.2f)
			{
				float result = font;
				float num3 = EstimateTextWidth(name, font);
				if (num3 > avail)
				{
					float num4 = font * avail / num3;
					if (IsValidPositive(num4))
					{
						result = Mathf.Clamp(num4, num2, font);
					}
				}
				return result;
			}
			float num5 = num2;
			for (int i = 0; i < 3; i++)
			{
				int num6 = 0;
				for (int j = 0; j < name.Length; j++)
				{
					if (name[j] != '\n')
					{
						num6++;
					}
				}
				int num7 = Mathf.Max(1, Mathf.FloorToInt(avail / Mathf.Max(1f, num5)));
				int num8 = Mathf.Max(1, Mathf.CeilToInt((float)num6 / (float)num7));
				num7 = Mathf.Max(1, Mathf.CeilToInt((float)num6 / (float)num8));
				StringBuilder stringBuilder = new StringBuilder(name.Length + 8);
				int num9 = 1;
				int num10 = 0;
				foreach (char c in name)
				{
					if (c == '\n')
					{
						stringBuilder.Append(c);
						num9++;
						num10 = 0;
						continue;
					}
					if (num10 >= num7)
					{
						stringBuilder.Append('\n');
						num9++;
						num10 = 0;
					}
					stringBuilder.Append(c);
					num10++;
				}
				display = stringBuilder.ToString();
				lines = num9;
				float b = maxHeight / ((float)lines * 1.25f);
				float num11 = Mathf.Min(num5, b);
				if (Mathf.Abs(num11 - num5) < 0.05f)
				{
					break;
				}
				num5 = Mathf.Max(6f, num11);
			}
			return num5;
		}

		private static float LongestLineWidth(string text, float fontSize)
		{
			if (string.IsNullOrEmpty(text) || !IsValidPositive(fontSize))
			{
				return 0f;
			}
			float num = 0f;
			float num2 = 0f;
			foreach (char c in text)
			{
				if (c == '\n')
				{
					if (num2 > num)
					{
						num = num2;
					}
					num2 = 0f;
				}
				else
				{
					num2 += CharClassWidth(c) * fontSize;
				}
			}
			if (!(num2 > num))
			{
				return num;
			}
			return num2;
		}

		private static float EstimateTextWidth(string text, float fontSize)
		{
			if (string.IsNullOrEmpty(text) || !IsValidPositive(fontSize))
			{
				return 0f;
			}
			float num = 0f;
			foreach (char c in text)
			{
				if (c != '\n')
				{
					num += CharClassWidth(c) * fontSize;
				}
			}
			return num;
		}

		private static float CharClassWidth(char c)
		{
			if (c >= ' ' && c < '\u007f')
			{
				return 0.5f;
			}
			if (c >= '⺀')
			{
				return 1f;
			}
			return 0.6f;
		}

		private static Sprite SoftPlate()
		{
			if (_softPlate != null)
			{
				return _softPlate;
			}
			Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
			texture2D.wrapMode = TextureWrapMode.Clamp;
			texture2D.filterMode = FilterMode.Bilinear;
			for (int i = 0; i < 64; i++)
			{
				for (int j = 0; j < 64; j++)
				{
					float num = Mathf.Clamp01((float)Mathf.Min(Mathf.Min(j, 63 - j), Mathf.Min(i, 63 - i)) / 12f);
					texture2D.SetPixel(j, i, new Color(1f, 1f, 1f, num * num * (3f - 2f * num)));
				}
			}
			texture2D.Apply();
			_softPlate = Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
			return _softPlate;
		}

		private static Color PlateColor()
		{
			Color plateColor = Settings.PlateColor;
			plateColor.a *= Settings.PlateAlpha;
			return plateColor;
		}

		internal static void RefreshItem(GameItem item)
		{
			if (item == null || !(item is GameItemElement gameItemElement))
			{
				return;
			}
			try
			{
				Cache.GetOrCreateValue(gameItemElement).LastStyle = -1;
				RefreshCore(gameItemElement);
			}
			catch (Exception e)
			{
				ReportError(e);
			}
		}

		internal static void RefreshIdentifier(GameItem item)
		{
			if (item == null)
			{
				return;
			}
			string identifier;
			try
			{
				identifier = item.identifier;
			}
			catch
			{
				return;
			}
			if (string.IsNullOrEmpty(identifier))
			{
				return;
			}
			for (int i = 0; i < Live.Count; i++)
			{
				GameItemElement gameItemElement = Live[i];
				if (gameItemElement == null || gameItemElement.handler == null)
				{
					continue;
				}
				try
				{
					if (!string.Equals(gameItemElement.identifier, identifier, StringComparison.Ordinal))
					{
						continue;
					}
				}
				catch
				{
					continue;
				}
				if (Cache.TryGetValue(gameItemElement, out var value))
				{
					value.LastStyle = -1;
				}
				try
				{
					RefreshCore(gameItemElement);
				}
				catch (Exception e)
				{
					ReportError(e);
				}
			}
		}

		internal static void Remove(GameItemElement element)
		{
			if (element != null && Cache.TryGetValue(element, out var value))
			{
				if (value.Root != null && value.Root.gameObject != null)
				{
					UnityEngine.Object.Destroy(value.Root.gameObject);
				}
				if (value.FakeRoot != null && value.FakeRoot.gameObject != null)
				{
					UnityEngine.Object.Destroy(value.FakeRoot.gameObject);
				}
				value.Root = null;
				value.Text = null;
				value.FakeRoot = null;
				value.FakeText = null;
				value.LastName = null;
				value.LastStyle = -1;
				Cache.Remove(element);
			}
		}

		internal static void ForceRefresh(GameItem item)
		{
			if (!(item is GameItemElement gameItemElement) || gameItemElement == null)
			{
				return;
			}
			try
			{
				gameItemElement.Validate();
			}
			catch (Exception e)
			{
				ReportError(e);
			}
		}

		internal static void Tick()
		{
			_frame++;
			SyncVisibility();
			SweepLockBadges();
			if (_wasDragging && !AnyDragging)
			{
				_dirty = true;
			}
			_wasDragging = AnyDragging;
			if (_dirty)
			{
				_dirty = false;
				ApplyAll();
			}
			if (!(Time.unscaledTime < _nextCleanup))
			{
				_nextCleanup = Time.unscaledTime + 5f;
				Cleanup();
			}
		}

		private static bool itemHasOwnColor(GameItemElement element)
		{
			try
			{
				return element?.IsTag("SNDS_TEXT") ?? false;
			}
			catch
			{
				return false;
			}
		}

		private static Color WantedColor(GameItemElement element, ItemStyle.Resolved style)
		{
			if (!itemHasOwnColor(element) && TryCategoryColor(element, out var color))
			{
				return color;
			}
			return style.Text;
		}

		private static bool TryCategoryColor(GameItemElement element, out Color color)
		{
			color = Color.white;
			try
			{
				if (element == null || !element.IsTag("QS_COLOR"))
				{
					return false;
				}
				return ItemStyle.TryParse(element.GetTagReadonly("QS_COLOR").valueString, out color);
			}
			catch
			{
				return false;
			}
		}

		private static bool InsideDragLayer(GameItemElement element)
		{
			try
			{
				Transform transform = ((element != null && element.handler != null) ? element.handler.transform : null);
				int num = 0;
				while (transform != null && num++ < 6)
				{
					string name = transform.name;
					if (!string.IsNullOrEmpty(name) && (name.IndexOf("drag", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("fake", StringComparison.OrdinalIgnoreCase) >= 0))
					{
						return true;
					}
					transform = transform.parent;
				}
			}
			catch
			{
			}
			return false;
		}

		private static void EnsureStyle(GameItemElement element, Entry entry, int phase)
		{
			TMP_Text text = entry.Text;
			if (text == null)
			{
				return;
			}
			SnapshotFactoryFont(text);
			try
			{
				if (!entry.StyleValid || (_frame + phase) % 10 == 0)
				{
					entry.WantedColor = WantedColor(element, entry.Style = ItemStyle.For(element));
					entry.StyleValid = true;
				}
				TMP_FontAsset tMP_FontAsset = ResolveEntryFont(entry);
				if (tMP_FontAsset != null && text.font != tMP_FontAsset)
				{
					text.font = tMP_FontAsset;
					entry.BadFrames = 0;
					entry.DiagFrame = -1;
				}
				if (!(text.font == null))
				{
					if (entry.LastFontSize > 0f && !Mathf.Approximately(text.fontSize, entry.LastFontSize))
					{
						text.fontSize = entry.LastFontSize;
					}
					if (text.color != entry.WantedColor)
					{
						text.color = entry.WantedColor;
					}
					TrackEmptyMesh(entry, text, element);
				}
			}
			catch
			{
			}
		}

		internal static void ReattachAfterDrag()
		{
			_dirty = true;
		}

		private static void SyncVisibility()
		{
			AnyDragging = false;
			for (int i = 0; i < Live.Count; i++)
			{
				GameItemElement gameItemElement = Live[i];
				if (gameItemElement == null || gameItemElement.handler == null || !Cache.TryGetValue(gameItemElement, out var value) || value.Root == null)
				{
					continue;
				}
				try
				{
					if (!AnyDragging)
					{
						EnsureStyle(gameItemElement, value, i);
					}
					if (Settings.HideOtherNameLabels && ++_hideTick % 10 == 0)
					{
						HideGameLabel(gameItemElement, value.LastName, value.Text, value.FakeText);
					}
					bool flag = BeingDragged(gameItemElement);
					if (flag)
					{
						AnyDragging = true;
					}
					bool enabled = Settings.Enabled;
					bool flag2 = enabled && IconVisible(gameItemElement);
					if (value.Root.gameObject.activeSelf != flag2)
					{
						value.Root.gameObject.SetActive(flag2);
					}
					if (flag && enabled)
					{
						EnsureFake(gameItemElement, value);
					}
					if (value.FakeRoot != null)
					{
						if (value.FakeRoot.gameObject.activeSelf != flag)
						{
							value.FakeRoot.gameObject.SetActive(flag);
						}
						if (flag)
						{
							ApplyFake(gameItemElement, value);
						}
					}
				}
				catch (Exception e)
				{
					ReportError(e);
				}
			}
		}

		private static void ApplyFake(GameItemElement element, Entry entry)
		{
			if (!(entry.FakeRoot == null) && !(entry.FakeText == null) && entry.LastName != null && TryGetBounds(element.fakeBackground, element.fakeMiddle, out var bounds))
			{
				ApplyTo(element, entry, entry.FakeRoot, entry.FakeText, bounds);
			}
		}

		private static bool IconVisible(GameItemElement element)
		{
			if (element.background != null)
			{
				return element.background.image.enabled;
			}
			return false;
		}

		private static bool BeingDragged(GameItemElement element)
		{
			if (element.fakeBackground != null)
			{
				return element.fakeBackground.image.enabled;
			}
			return false;
		}

		internal static void ReapplyAll()
		{
			for (int i = 0; i < Live.Count; i++)
			{
				GameItemElement gameItemElement = Live[i];
				if (gameItemElement != null && !(gameItemElement.handler == null))
				{
					try
					{
						RefreshCore(gameItemElement);
					}
					catch
					{
					}
				}
			}
		}

		internal static void ApplyAll()
		{
			if (_busy)
			{
				return;
			}
			_busy = true;
			try
			{
				Walk.Clear();
				Walk.AddRange(Live);
				for (int i = 0; i < Walk.Count; i++)
				{
					GameItemElement gameItemElement = Walk[i];
					if (gameItemElement == null || gameItemElement.handler == null)
					{
						continue;
					}
					try
					{
						if (Cache.TryGetValue(gameItemElement, out var value) && value.Root != null)
						{
							RefreshCore(gameItemElement);
						}
						else
						{
							gameItemElement.Validate();
						}
					}
					catch
					{
					}
				}
			}
			finally
			{
				Walk.Clear();
				_busy = false;
			}
		}

		private static void Cleanup()
		{
			if (AnyDragging)
			{
				return;
			}
			for (int num = Live.Count - 1; num >= 0; num--)
			{
				GameItemElement gameItemElement = Live[num];
				if (gameItemElement == null || gameItemElement.handler == null)
				{
					Remove(gameItemElement);
					Live.RemoveAt(num);
				}
			}
		}

		internal static void DestroyAll()
		{
			for (int i = 0; i < Live.Count; i++)
			{
				Remove(Live[i]);
			}
			Live.Clear();
		}

		private static void ReportError(Exception e)
		{
			_errorCount++;
			if (!_errorLogged && ModEntry.Log != null)
			{
				_errorLogged = true;
				ModEntry.Log.Warning("label error (" + _errorCount + "): " + e);
			}
		}

		private static void UpdateDragBadges(List<GameItemElement> dragged)
		{
			try
			{
				List<GameItemElement> list = null;
				foreach (KeyValuePair<GameItemElement, GameObject> dragBadge in DragBadges)
				{
					if (dragBadge.Key == null || !dragged.Contains(dragBadge.Key))
					{
						if (list == null)
						{
							list = new List<GameItemElement>();
						}
						list.Add(dragBadge.Key);
					}
				}
				if (list != null)
				{
					for (int i = 0; i < list.Count; i++)
					{
						GameObject gameObject = DragBadges[list[i]];
						if (gameObject != null)
						{
							UnityEngine.Object.Destroy(gameObject);
						}
						DragBadges.Remove(list[i]);
					}
				}
				for (int j = 0; j < dragged.Count; j++)
				{
					GameItemElement gameItemElement = dragged[j];
					if (gameItemElement == null || gameItemElement.handler == null)
					{
						continue;
					}
					if (!DragBadges.TryGetValue(gameItemElement, out var value) || value == null)
					{
						value = BuildDragBadge(gameItemElement);
						if (value == null)
						{
							continue;
						}
						DragBadges[gameItemElement] = value;
					}
					RectTransform rectTransform = (RectTransform)value.transform;
					TreeNodeRender treeNodeRender = ((gameItemElement.fakeMiddle != null) ? gameItemElement.fakeMiddle : gameItemElement.fakeBackground);
					if (treeNodeRender != null && rectTransform.parent != treeNodeRender.transform)
					{
						rectTransform.SetParent(treeNodeRender.transform, worldPositionStays: false);
					}
					if (TryGetBounds(gameItemElement.fakeBackground, gameItemElement.fakeMiddle, out var bounds))
					{
						rectTransform.anchoredPosition = new Vector2(bounds.xMax - 14.4f, bounds.yMin - 1.5f);
					}
					rectTransform.sizeDelta = new Vector2(14.4f, 14.4f);
					rectTransform.localScale = Vector3.one;
					value.SetActive(value: true);
					rectTransform.SetAsLastSibling();
				}
			}
			catch
			{
			}
		}

		private static GameObject BuildDragBadge(GameItemElement element)
		{
			try
			{
				TreeNodeRender treeNodeRender = ((element.fakeMiddle != null) ? element.fakeMiddle : element.fakeBackground);
				if (treeNodeRender == null)
				{
					return null;
				}
				GameObject gameObject = new GameObject("SND_LockDrag", typeof(RectTransform));
				RectTransform rectTransform = (RectTransform)gameObject.transform;
				rectTransform.SetParent(treeNodeRender.transform, worldPositionStays: false);
				rectTransform.anchorMin = new Vector2(0f, 0f);
				rectTransform.anchorMax = new Vector2(0f, 0f);
				rectTransform.pivot = new Vector2(0f, 0f);
				rectTransform.anchorMin = new Vector2(0f, 0f);
				rectTransform.anchorMax = new Vector2(0f, 0f);
				rectTransform.pivot = new Vector2(0f, 0f);
				rectTransform.sizeDelta = new Vector2(14.4f, 14.4f);
				Canvas canvas = gameObject.AddComponent<Canvas>();
				canvas.overrideSorting = true;
				canvas.sortingOrder = 32000;
				gameObject.AddComponent<GraphicRaycaster>().enabled = false;
				Image image = gameObject.AddComponent<Image>();
				image.sprite = SoftPlate();
				image.type = Image.Type.Simple;
				image.color = new Color(0.42f, 0.06f, 0.05f, 0.95f);
				image.raycastTarget = false;
				GameObject gameObject2 = new GameObject("Text", typeof(RectTransform));
				RectTransform obj = (RectTransform)gameObject2.transform;
				obj.SetParent(rectTransform, worldPositionStays: false);
				obj.anchorMin = Vector2.zero;
				obj.anchorMax = Vector2.one;
				obj.offsetMin = Vector2.zero;
				obj.offsetMax = Vector2.zero;
				TextMeshProUGUI textMeshProUGUI = gameObject2.AddComponent<TextMeshProUGUI>();
				TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(element));
				if (tMP_FontAsset != null)
				{
					textMeshProUGUI.font = tMP_FontAsset;
				}
				bool flag = false;
				try
				{
					flag = tMP_FontAsset != null && tMP_FontAsset.HasCharacter(128274);
				}
				catch
				{
				}
				textMeshProUGUI.text = (flag ? "\ud83d\udd12" : "锁");
				textMeshProUGUI.fontSize = (flag ? 11f : 10f);
				textMeshProUGUI.alignment = TextAlignmentOptions.Center;
				textMeshProUGUI.enableWordWrapping = false;
				textMeshProUGUI.enableAutoSizing = false;
				textMeshProUGUI.color = new Color(1f, 0.91f, 0.84f, 1f);
				textMeshProUGUI.raycastTarget = false;
				BadgeIcons.ApplyLock(image, textMeshProUGUI);
				return gameObject;
			}
			catch
			{
				return null;
			}
		}

		internal static void RefreshLockBadge(GameItemElement element)
		{
			try
			{
				if (element != null && !(element.handler == null))
				{
					if (AllElementSet.Add(element))
					{
						AllElements.Add(element);
					}
					SweepElementLockBadge(element);
				}
			}
			catch
			{
			}
		}

		private static void SweepElementLockBadge(GameItemElement element)
		{
			if (element == null || element.handler == null)
			{
				return;
			}
			Transform transform = element.handler.transform;
			bool flag = ItemStyle.IsLocked(element);
			TreeNodeRender treeNodeRender = null;
			for (int num = transform.childCount - 1; num >= 0; num--)
			{
				Transform child = transform.GetChild(num);
				if (!(child == null) && !(child.name != "SND_Lock"))
				{
					if (!flag || treeNodeRender != null)
					{
						try
						{
							UnityEngine.Object.Destroy(child.gameObject);
						}
						catch
						{
						}
					}
					else
					{
						treeNodeRender = child.GetComponent<TreeNodeRender>();
					}
				}
			}
			if (!Cache.TryGetValue(element, out var value))
			{
				value = Cache.GetOrCreateValue(element);
			}
			value.LockBadgeOn = flag;
			if (!flag)
			{
				value.LockRoot = null;
				value.LockText = null;
				return;
			}
			if (treeNodeRender == null)
			{
				value.LockRoot = null;
				value.LockText = null;
				CreateLockBadge(element, value);
				return;
			}
			value.LockRoot = treeNodeRender;
			if (value.LockText == null)
			{
				value.LockText = treeNodeRender.GetComponentInChildren<TMP_Text>(includeInactive: true);
			}
			if (value.LockText != null)
			{
				TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(element));
				if (tMP_FontAsset != null)
				{
					value.LockText.font = tMP_FontAsset;
				}
				string text = LockBadgeWord();
				if (value.LockText.text != text)
				{
					value.LockText.text = text;
				}
				if (!Mathf.Approximately(value.LockText.fontSize, 10f))
				{
					value.LockText.fontSize = 10f;
				}
			}
			if (BadgeIcons.HasLock)
			{
				BadgeIcons.ApplyLock(treeNodeRender.image, value.LockText);
			}
			bool flag2 = BeingDragged(element);
			if (treeNodeRender.gameObject.activeSelf == flag2)
			{
				treeNodeRender.gameObject.SetActive(!flag2);
			}
			Rect bounds2;
			if (flag2)
			{
				if (TryGetBounds(element.fakeBackground, element.fakeMiddle, out var bounds))
				{
					UpdateDragBadge(element, bounds);
				}
			}
			else if (TryGetBounds(element, out bounds2))
			{
				Vector2 vector = new Vector2(bounds2.xMax - 14.4f, bounds2.yMin);
				if (!value.LockPosValid || (vector - value.LastLockPos).sqrMagnitude >= 0.01f)
				{
					value.LastLockPos = vector;
					value.LockPosValid = true;
					treeNodeRender.rectTransform.anchoredPosition = vector;
				}
			}
		}

		private static void ApplyBadgeStyle(TMP_Text t)
		{
			if (t == null)
			{
				return;
			}
			t.color = new Color(1f, 0.27f, 0.16f, 1f);
			try
			{
				if (!(t.fontMaterial == null) && !(t.fontMaterial.shader == null))
				{
					Material material = new Material(t.fontMaterial);
					material.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.25f);
					material.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0f, 0f, 0f, 1f));
					t.fontMaterial = material;
				}
			}
			catch
			{
			}
		}

		private static string LockBadgeWord()
		{
			try
			{
				string text = Loc.T("lock_badge");
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
			catch
			{
			}
			return "锁";
		}

		private static void CreateLockBadge(GameItemElement element, Entry entry)
		{
			TreeNodeRender treeNodeRender = element?.handler;
			if (treeNodeRender == null)
			{
				return;
			}
			TreeNodeRender treeNodeRender2 = CreateRoot(treeNodeRender, "SND_Lock");
			if (treeNodeRender2 == null)
			{
				return;
			}
			TreeNodeRender treeNodeRender3 = CreateText(treeNodeRender2);
			if (treeNodeRender3 == null)
			{
				UnityEngine.Object.Destroy(treeNodeRender2.gameObject);
				return;
			}
			RectTransform rectTransform = treeNodeRender2.rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(0f, 0f);
			rectTransform.pivot = new Vector2(0f, 0f);
			rectTransform.sizeDelta = new Vector2(14.4f, 14.4f);
			rectTransform.localScale = Vector3.one;
			rectTransform.SetAsLastSibling();
			treeNodeRender2.image.sprite = SoftPlate();
			treeNodeRender2.image.type = Image.Type.Simple;
			treeNodeRender2.image.color = new Color(0.42f, 0.06f, 0.05f, 0.95f);
			treeNodeRender2.image.enabled = true;
			TMP_Text text = treeNodeRender3.text;
			text.enableAutoSizing = false;
			text.alignment = TextAlignmentOptions.Center;
			text.enableWordWrapping = false;
			text.color = new Color(1f, 0.91f, 0.84f, 1f);
			TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(element));
			if (tMP_FontAsset != null)
			{
				text.font = tMP_FontAsset;
			}
			text.text = LockBadgeWord();
			text.fontSize = 10f;
			BadgeIcons.ApplyLock(treeNodeRender2.image, text);
			if (TryGetBounds(element, out var bounds))
			{
				rectTransform.anchoredPosition = new Vector2(bounds.xMax - 14.4f, bounds.yMin);
			}
			entry.LockRoot = treeNodeRender2;
			entry.LockText = text;
		}

		private static void UpdateDragBadge(GameItemElement dragged, Rect body)
		{
			try
			{
				if (dragged == null || dragged.handler == null)
				{
					if (_dragBadge != null)
					{
						_dragBadge.gameObject.SetActive(value: false);
					}
					return;
				}
				Canvas componentInParent = dragged.handler.transform.GetComponentInParent<Canvas>();
				Canvas canvas = ((componentInParent != null) ? componentInParent.rootCanvas : null);
				if (canvas == null)
				{
					return;
				}
				if (_dragBadge == null || _dragBadge.gameObject == null)
				{
					TreeNodeRender treeNodeRender = CreateRoot(null, "SND_LockDrag");
					if (treeNodeRender == null)
					{
						return;
					}
					treeNodeRender.rectTransform.SetParent(canvas.transform, worldPositionStays: false);
					treeNodeRender.image.sprite = null;
					treeNodeRender.image.enabled = false;
					TreeNodeRender treeNodeRender2 = CreateText(treeNodeRender);
					if (treeNodeRender2 == null)
					{
						UnityEngine.Object.Destroy(treeNodeRender.gameObject);
						return;
					}
					_dragBadge = treeNodeRender;
					_dragBadgeText = treeNodeRender2.text;
					ApplyBadgeStyle(_dragBadgeText);
					TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(dragged));
					if (tMP_FontAsset != null)
					{
						_dragBadgeText.font = tMP_FontAsset;
					}
					_dragBadgeText.text = LockBadgeWord();
					_dragBadgeText.fontSize = 12f;
					_dragBadgeText.enableAutoSizing = false;
					_dragBadgeText.enableWordWrapping = false;
					_dragBadgeText.alignment = TextAlignmentOptions.Center;
					BadgeIcons.ApplyLock(treeNodeRender.image, _dragBadgeText);
				}
				RectTransform rectTransform = _dragBadge.rectTransform;
				Vector3 mousePosition = Input.mousePosition;
				rectTransform.position = new Vector3(mousePosition.x + 12f, mousePosition.y - 18f, 0f);
				rectTransform.sizeDelta = new Vector2(14.4f, 14.4f);
				_dragBadge.gameObject.SetActive(value: true);
				rectTransform.SetAsLastSibling();
			}
			catch
			{
			}
		}

		private static Canvas DragCanvas()
		{
			if (_dragCanvas != null && _dragCanvas.gameObject != null)
			{
				return _dragCanvas;
			}
			try
			{
				GameObject gameObject = new GameObject("SND_LockLayer", typeof(RectTransform), typeof(Canvas));
				UnityEngine.Object.DontDestroyOnLoad(gameObject);
				Canvas component = gameObject.GetComponent<Canvas>();
				component.renderMode = RenderMode.ScreenSpaceOverlay;
				component.overrideSorting = true;
				component.sortingOrder = 32000;
				RectTransform obj = (RectTransform)gameObject.transform;
				obj.anchorMin = Vector2.zero;
				obj.anchorMax = Vector2.one;
				obj.offsetMin = Vector2.zero;
				obj.offsetMax = Vector2.zero;
				_dragCanvas = component;
				return component;
			}
			catch
			{
				return null;
			}
		}

		private static void SweepLockBadges()
		{
			DraggedScratch.Clear();
			PagedDraggedScratch.Clear();
			for (int num = AllElements.Count - 1; num >= 0; num--)
			{
				GameItemElement gameItemElement = AllElements[num];
				if (gameItemElement == null || gameItemElement.handler == null)
				{
					AllElements.RemoveAt(num);
					AllElementSet.Remove(gameItemElement);
					continue;
				}
				int num2;
				if (Cache.TryGetValue(gameItemElement, out var value))
				{
					num2 = (((_frame + num) % 10 == 0) ? 1 : 0);
					if (num2 == 0 && !value.LockBadgeOn)
					{
						goto IL_008c;
					}
				}
				else
				{
					num2 = 1;
				}
				SweepElementLockBadge(gameItemElement);
				goto IL_008c;
				IL_008c:
				if (num2 != 0 || value.PageBadgeOn)
				{
					SweepElementPageBadge(gameItemElement);
				}
				bool num3 = BeingDragged(gameItemElement);
				if (num3 && ItemStyle.IsLocked(gameItemElement))
				{
					DraggedScratch.Add(gameItemElement);
				}
				if (num3 && HasPageBadge(gameItemElement))
				{
					PagedDraggedScratch.Add(gameItemElement);
				}
			}
			UpdateDragBadges(DraggedScratch);
			UpdateDragPageBadges(PagedDraggedScratch);
		}

		private static string PageBadgeWord()
		{
			try
			{
				string text = Loc.T("page_badge");
				if (!string.IsNullOrEmpty(text))
				{
					return text;
				}
			}
			catch
			{
			}
			return "分";
		}

		private static bool HasPageBadge(GameItemElement element)
		{
			try
			{
				if (element == null || !element.IsTag("QS_PAGE_BADGE"))
				{
					return false;
				}
				return element.GetTagReadonly("QS_PAGE_BADGE").valueString != "0";
			}
			catch
			{
				return false;
			}
		}

		internal static void RefreshPageBadge(GameItemElement element)
		{
			try
			{
				if (element != null && !(element.handler == null))
				{
					if (AllElementSet.Add(element))
					{
						AllElements.Add(element);
					}
					SweepElementPageBadge(element);
				}
			}
			catch
			{
			}
		}

		private static void SweepElementPageBadge(GameItemElement element)
		{
			if (element == null || element.handler == null)
			{
				return;
			}
			Transform transform = element.handler.transform;
			bool flag = HasPageBadge(element);
			TreeNodeRender treeNodeRender = null;
			for (int num = transform.childCount - 1; num >= 0; num--)
			{
				Transform child = transform.GetChild(num);
				if (!(child == null) && !(child.name != "SND_Page"))
				{
					if (!flag || treeNodeRender != null)
					{
						try
						{
							UnityEngine.Object.Destroy(child.gameObject);
						}
						catch
						{
						}
					}
					else
					{
						treeNodeRender = child.GetComponent<TreeNodeRender>();
					}
				}
			}
			if (!Cache.TryGetValue(element, out var value))
			{
				value = Cache.GetOrCreateValue(element);
			}
			value.PageBadgeOn = flag;
			if (!flag)
			{
				value.PageRoot = null;
				value.PageText = null;
				return;
			}
			if (treeNodeRender == null)
			{
				value.PageRoot = null;
				value.PageText = null;
				CreatePageBadge(element, value);
				return;
			}
			value.PageRoot = treeNodeRender;
			if (value.PageText == null)
			{
				value.PageText = treeNodeRender.GetComponentInChildren<TMP_Text>(includeInactive: true);
			}
			if (value.PageText != null)
			{
				TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(element));
				if (tMP_FontAsset != null)
				{
					value.PageText.font = tMP_FontAsset;
				}
				string text = PageBadgeWord();
				if (value.PageText.text != text)
				{
					value.PageText.text = text;
				}
				if (!Mathf.Approximately(value.PageText.fontSize, 10f))
				{
					value.PageText.fontSize = 10f;
				}
			}
			if (BadgeIcons.HasPage)
			{
				BadgeIcons.ApplyPage(treeNodeRender.image, value.PageText);
			}
			if (BeingDragged(element))
			{
				if (treeNodeRender.gameObject.activeSelf)
				{
					treeNodeRender.gameObject.SetActive(value: false);
				}
				return;
			}
			if (!treeNodeRender.gameObject.activeSelf)
			{
				treeNodeRender.gameObject.SetActive(value: true);
			}
			if (TryGetBounds(element, out var bounds))
			{
				Vector2 vector = new Vector2(bounds.xMin, bounds.yMin);
				if (!value.PagePosValid || (vector - value.LastPagePos).sqrMagnitude >= 0.01f)
				{
					value.LastPagePos = vector;
					value.PagePosValid = true;
					treeNodeRender.rectTransform.anchoredPosition = vector;
				}
			}
		}

		private static void CreatePageBadge(GameItemElement element, Entry entry)
		{
			TreeNodeRender treeNodeRender = element?.handler;
			if (treeNodeRender == null)
			{
				return;
			}
			TreeNodeRender treeNodeRender2 = CreateRoot(treeNodeRender, "SND_Page");
			if (treeNodeRender2 == null)
			{
				return;
			}
			TreeNodeRender treeNodeRender3 = CreateText(treeNodeRender2);
			if (treeNodeRender3 == null)
			{
				UnityEngine.Object.Destroy(treeNodeRender2.gameObject);
				return;
			}
			RectTransform rectTransform = treeNodeRender2.rectTransform;
			rectTransform.anchorMin = new Vector2(0f, 0f);
			rectTransform.anchorMax = new Vector2(0f, 0f);
			rectTransform.pivot = new Vector2(0f, 0f);
			rectTransform.sizeDelta = new Vector2(16f, 16f);
			rectTransform.localScale = Vector3.one;
			rectTransform.SetAsLastSibling();
			treeNodeRender2.image.sprite = SoftPlate();
			treeNodeRender2.image.type = Image.Type.Simple;
			treeNodeRender2.image.color = new Color(0.13f, 0.28f, 0.45f, 0.95f);
			treeNodeRender2.image.enabled = true;
			TMP_Text text = treeNodeRender3.text;
			text.enableAutoSizing = false;
			text.alignment = TextAlignmentOptions.Center;
			text.enableWordWrapping = false;
			text.color = new Color(0.86f, 0.94f, 1f, 1f);
			TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(element));
			if (tMP_FontAsset != null)
			{
				text.font = tMP_FontAsset;
			}
			text.text = PageBadgeWord();
			text.fontSize = 10f;
			BadgeIcons.ApplyPage(treeNodeRender2.image, text);
			if (TryGetBounds(element, out var bounds))
			{
				rectTransform.anchoredPosition = new Vector2(bounds.xMin, bounds.yMin);
			}
			entry.PageRoot = treeNodeRender2;
			entry.PageText = text;
		}

		private static void UpdateDragPageBadges(List<GameItemElement> dragged)
		{
			try
			{
				List<GameItemElement> list = null;
				foreach (KeyValuePair<GameItemElement, GameObject> dragPageBadge in DragPageBadges)
				{
					if (dragPageBadge.Key == null || !dragged.Contains(dragPageBadge.Key))
					{
						if (list == null)
						{
							list = new List<GameItemElement>();
						}
						list.Add(dragPageBadge.Key);
					}
				}
				if (list != null)
				{
					for (int i = 0; i < list.Count; i++)
					{
						GameObject gameObject = DragPageBadges[list[i]];
						if (gameObject != null)
						{
							UnityEngine.Object.Destroy(gameObject);
						}
						DragPageBadges.Remove(list[i]);
					}
				}
				for (int j = 0; j < dragged.Count; j++)
				{
					GameItemElement gameItemElement = dragged[j];
					if (gameItemElement == null || gameItemElement.handler == null)
					{
						continue;
					}
					if (!DragPageBadges.TryGetValue(gameItemElement, out var value) || value == null)
					{
						value = BuildPageDragBadge(gameItemElement);
						if (value == null)
						{
							continue;
						}
						DragPageBadges[gameItemElement] = value;
					}
					RectTransform rectTransform = (RectTransform)value.transform;
					TreeNodeRender treeNodeRender = ((gameItemElement.fakeMiddle != null) ? gameItemElement.fakeMiddle : gameItemElement.fakeBackground);
					if (treeNodeRender != null && rectTransform.parent != treeNodeRender.transform)
					{
						rectTransform.SetParent(treeNodeRender.transform, worldPositionStays: false);
					}
					if (TryGetBounds(gameItemElement.fakeBackground, gameItemElement.fakeMiddle, out var bounds))
					{
						rectTransform.anchoredPosition = new Vector2(bounds.xMin, bounds.yMin - 1.5f);
					}
					rectTransform.sizeDelta = new Vector2(18f, 18f);
					rectTransform.localScale = Vector3.one;
					value.SetActive(value: true);
					rectTransform.SetAsLastSibling();
				}
			}
			catch
			{
			}
		}

		private static GameObject BuildPageDragBadge(GameItemElement element)
		{
			try
			{
				TreeNodeRender treeNodeRender = ((element.fakeMiddle != null) ? element.fakeMiddle : element.fakeBackground);
				if (treeNodeRender == null)
				{
					return null;
				}
				GameObject gameObject = new GameObject("SND_PageDrag", typeof(RectTransform));
				RectTransform rectTransform = (RectTransform)gameObject.transform;
				rectTransform.SetParent(treeNodeRender.transform, worldPositionStays: false);
				rectTransform.anchorMin = new Vector2(0f, 0f);
				rectTransform.anchorMax = new Vector2(0f, 0f);
				rectTransform.pivot = new Vector2(0f, 0f);
				rectTransform.sizeDelta = new Vector2(18f, 18f);
				Canvas canvas = gameObject.AddComponent<Canvas>();
				canvas.overrideSorting = true;
				canvas.sortingOrder = 32000;
				gameObject.AddComponent<GraphicRaycaster>().enabled = false;
				Image image = gameObject.AddComponent<Image>();
				image.sprite = SoftPlate();
				image.type = Image.Type.Simple;
				image.color = new Color(0.13f, 0.28f, 0.45f, 0.95f);
				image.raycastTarget = false;
				GameObject gameObject2 = new GameObject("Text", typeof(RectTransform));
				RectTransform obj = (RectTransform)gameObject2.transform;
				obj.SetParent(rectTransform, worldPositionStays: false);
				obj.anchorMin = Vector2.zero;
				obj.anchorMax = Vector2.one;
				obj.offsetMin = Vector2.zero;
				obj.offsetMax = Vector2.zero;
				TextMeshProUGUI textMeshProUGUI = gameObject2.AddComponent<TextMeshProUGUI>();
				TMP_FontAsset tMP_FontAsset = ItemFont(ItemStyle.FontOf(element));
				if (tMP_FontAsset != null)
				{
					textMeshProUGUI.font = tMP_FontAsset;
				}
				textMeshProUGUI.text = PageBadgeWord();
				textMeshProUGUI.fontSize = 10f;
				textMeshProUGUI.alignment = TextAlignmentOptions.Center;
				textMeshProUGUI.enableWordWrapping = false;
				textMeshProUGUI.enableAutoSizing = false;
				textMeshProUGUI.color = new Color(0.86f, 0.94f, 1f, 1f);
				textMeshProUGUI.raycastTarget = false;
				BadgeIcons.ApplyPage(image, textMeshProUGUI);
				return gameObject;
			}
			catch
			{
				return null;
			}
		}
	}
	internal static class Loc
	{
		private static readonly Dictionary<string, string> Fallbacks = new Dictionary<string, string>
		{
			{ "ui_title", "Show Item Names" },
			{ "opt_show", "Show the printed name on the item" },
			{ "opt_position", "Name position" },
			{ "pos_bottom", "Bottom" },
			{ "pos_top", "Top" },
			{ "pos_middle", "Middle" },
			{ "opt_text_color", "Name colour" },
			{ "opt_plate_color", "Plate colour" },
			{ "opt_font", "Name size" },
			{ "opt_plate_alpha", "Plate darkness" },
			{ "opt_hotkey", "Hotkey" },
			{ "hotkey_reset", "Reset" },
			{ "press_key", "Press a key..." },
			{ "save_close", "Save and close" },
			{ "close", "Close" },
			{ "style_title", "Label look" },
			{ "style_position", "Name position" },
			{ "style_font", "Font" },
			{ "style_size", "Name size" },
			{ "style_alpha", "Plate darkness" },
			{ "style_reset", "Reset item" },
			{ "font_default", "Default font" },
			{ "font_display", "Lubrifont" },
			{ "color_white", "White" },
			{ "color_cream", "Cream" },
			{ "color_amber", "Amber" },
			{ "color_green", "Green" },
			{ "color_cyan", "Cyan" },
			{ "color_blue", "Blue" },
			{ "color_red", "Red" },
			{ "color_black", "Black" },
			{ "plate_black", "Black" },
			{ "plate_navy", "Navy" },
			{ "plate_brown", "Brown" },
			{ "plate_forest", "Forest" },
			{ "plate_purple", "Purple" },
			{ "plate_wine", "Wine" },
			{ "plate_cream", "Cream" },
			{ "plate_none", "None" },
			{ "sec_name", "Name" },
			{ "sec_color", "Colours" },
			{ "sec_display", "Display" },
			{ "sec_hotkey", "Hotkey" },
			{ "clear_names", "Clear all custom names" },
			{ "clear_names_done", "Cleared via OneTap Sort." },
			{ "clear_names_local", "Cleared custom name(s):" },
			{ "clear_names_hint", "Standalone: clears items' custom names. With OneTap Sort installed it takes over (names only; also available via its Y double-tap)." }
		};

		private static readonly Dictionary<string, string> FallbacksZh = new Dictionary<string, string>
		{
			{ "sec_name", "名称" },
			{ "sec_color", "颜色" },
			{ "sec_display", "显示" },
			{ "sec_hotkey", "热键" },
			{ "clear_names", "清除所有自定义命名" },
			{ "clear_names_done", "已通过一键整理清除" },
			{ "clear_names_local", "已清除自定义命名：" },
			{ "clear_names_hint", "独立安装时清除物品的自定义命名；同时安装一键整理时由它接管（同样只清除命名，可在其 Y 双击使用）" }
		};

		private static readonly HashSet<string> ChromeKeys = new HashSet<string> { "sec_name", "sec_color", "sec_display", "sec_hotkey", "clear_names", "clear_names_done", "clear_names_local", "clear_names_hint" };

		private static bool ChineseGame
		{
			get
			{
				try
				{
					string code = LocHelper.GetCurrentLocaleCode();
					return !string.IsNullOrEmpty(code) && code.StartsWith("zh", StringComparison.OrdinalIgnoreCase);
				}
				catch
				{
					return false;
				}
			}
		}

		internal static string T(string key)
		{
			if (ChromeKeys.Contains(key))
			{
				return Chrome(key);
			}
			string text = null;
			try
			{
				text = ModHelper.GetLocalized("ShowItemNames", key);
			}
			catch
			{
			}
			if (string.IsNullOrEmpty(text) || text == key)
			{
				if (!Fallbacks.TryGetValue(key, out var value))
				{
					return key;
				}
				return value;
			}
			return text;
		}

		private static string Chrome(string key)
		{
			if ((ChineseGame ? FallbacksZh : Fallbacks).TryGetValue(key, out var value))
			{
				return value;
			}
			if (!Fallbacks.TryGetValue(key, out value))
			{
				return key;
			}
			return value;
		}
	}
	internal static class LocalNameClear
	{
		internal static int ClearAllCustomNames()
		{
			List<GameItem> list;
			try
			{
				list = ((PlayerStore.Instance != null) ? PlayerStore.Instance.FindAllItem(isOwn: false) : null);
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("[SIN] FindAllItem failed: " + ex.Message);
				return 0;
			}
			if (list == null)
			{
				return 0;
			}
			int num = 0;
			for (int i = 0; i < list.Count; i++)
			{
				GameItem gameItem = list[i];
				if (gameItem == null)
				{
					continue;
				}
				try
				{
					if (!string.IsNullOrEmpty(GeneralHelper.GetCustomName(gameItem)))
					{
						GeneralHelper.RemoveCustomName(gameItem);
						num++;
					}
				}
				catch
				{
				}
			}
			return num;
		}
	}
	public sealed class ModEntry : IMod
	{
		public const string ModId = "ShowItemNames";

		internal static ModLog Log;

		internal static bool Ready;

		private GameObject _host;

		public void Init(ModManifest manifest)
		{
			Log = new ModLog(manifest);
			Settings.Load();
			Ready = true;
			Log.Log("initialised (v" + manifest.ModVersion + ")");
		}

		public void OnEnable()
		{
			Settings.Changed += LabelOverlay.MarkDirty;
			LabelOverlay.MarkDirty();
			try
			{
				_host = new GameObject("ShowItemNames");
				UnityEngine.Object.DontDestroyOnLoad(_host);
				_host.AddComponent<ModRuntime>();
			}
			catch (Exception ex)
			{
				Log.Warning("could not start the runtime helper: " + ex.Message);
			}
		}

		public void OnDisable()
		{
			Settings.Changed -= LabelOverlay.MarkDirty;
			try { LabelOverlay.DestroyAll(); } catch (System.Exception) { }
			try { SettingsWindow.Close(); } catch (System.Exception) { }
			try { StylePanel.Close(); } catch (System.Exception) { }
			if (_host != null)
			{
				_host.SetActive(value: false);
				UnityEngine.Object.Destroy(_host);
				_host = null;
			}
		}
	}
	[DefaultExecutionOrder(1000)]
	internal sealed class ModRuntime : MonoBehaviour
	{
		private float _nextStyleSweep;

		private void Update()
		{
			LabelOverlay.Tick();
			if (Time.unscaledTime >= _nextStyleSweep)
			{
				_nextStyleSweep = Time.unscaledTime + 1f;
				if (!LabelOverlay.AnyDragging && !Input.GetMouseButton(0))
				{
					LabelOverlay.ReapplyAll();
				}
			}
			if (SettingsWindow.IsOpen && !SettingsWindow.IsCapturing && Input.GetKeyDown(KeyCode.Escape))
			{
				SettingsWindow.CloseFromEscape();
			}
			if (!SettingsWindow.PollCapture() && Input.GetKeyDown(Settings.Hotkey))
			{
				SettingsWindow.Toggle();
			}
			SettingsWindow.ProcessRebuild();
			StylePanel.Update();
		}
	}
	internal static class ValidateSelectPatch
	{
		internal static void Postfix(GameItemElement __instance)
		{
			if (!Input.GetMouseButton(0))
			{
				LabelOverlay.Refresh(__instance);
				LabelOverlay.RefreshLockBadge(__instance);
			}
		}
	}
	internal static class SetCustomNamePatch
	{
		internal static void Postfix(GameItem item)
		{
			LabelOverlay.ForceRefresh(item);
		}
	}
	internal static class RemoveCustomNamePatch
	{
		internal static void Postfix(GameItem item)
		{
			LabelOverlay.ForceRefresh(item);
		}
	}
	internal static class ResolveEscapePatch
	{
		internal static bool Prefix(ref bool __result)
		{
			bool isCapturing = SettingsWindow.IsCapturing;
			bool isOpen = SettingsWindow.IsOpen;
			if (!isOpen && !isCapturing && !SettingsWindow.ClosedByEscapeThisFrame)
			{
				return true;
			}
			if (isOpen && !isCapturing)
			{
				SettingsWindow.CloseFromEscape();
			}
			__result = true;
			return false;
		}
	}
	internal static class PrinterOpenPatch
	{
		internal static void Postfix(GameItem gameItem, LabelerBlueUIManager __instance)
		{
			try
			{
				StylePanel.Open(gameItem, (__instance != null) ? __instance.panel : null);
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("printer open: " + ex.Message);
			}
		}
	}
	internal static class PrinterClosePatch
	{
		internal static void Postfix()
		{
			try
			{
				StylePanel.Close();
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("printer close: " + ex.Message);
			}
		}
	}
	internal static class QsTags
	{
		internal const string PageBadge = "QS_PAGE_BADGE";

		internal const string Color = "QS_COLOR";
	}
	internal static class Settings
	{
		internal sealed class ColorPreset
		{
			internal readonly string Key;

			internal readonly Color Color;

			internal ColorPreset(string key, Color color)
			{
				Key = key;
				Color = color;
			}
		}

		internal const int PositionBottom = 0;

		internal const int PositionTop = 1;

		internal const int PositionMiddle = 2;

		internal static readonly ColorPreset[] TextColors = new ColorPreset[8]
		{
			new ColorPreset("color_white", new Color(1f, 1f, 1f, 1f)),
			new ColorPreset("color_cream", new Color(0.945f, 0.902f, 0.784f, 1f)),
			new ColorPreset("color_amber", new Color(0.941f, 0.769f, 0.431f, 1f)),
			new ColorPreset("color_green", new Color(0.663f, 0.886f, 0.549f, 1f)),
			new ColorPreset("color_cyan", new Color(0.498f, 0.839f, 0.839f, 1f)),
			new ColorPreset("color_blue", new Color(0.561f, 0.761f, 0.941f, 1f)),
			new ColorPreset("color_red", new Color(0.894f, 0.396f, 0.361f, 1f)),
			new ColorPreset("color_black", new Color(0.078f, 0.078f, 0.078f, 1f))
		};

		internal static readonly ColorPreset[] PlateColors = new ColorPreset[8]
		{
			new ColorPreset("plate_black", new Color(0f, 0f, 0f, 1f)),
			new ColorPreset("plate_navy", new Color(0.098f, 0.18f, 0.353f, 1f)),
			new ColorPreset("plate_brown", new Color(0.322f, 0.196f, 0.11f, 1f)),
			new ColorPreset("plate_forest", new Color(0.11f, 0.298f, 0.18f, 1f)),
			new ColorPreset("plate_purple", new Color(0.278f, 0.141f, 0.38f, 1f)),
			new ColorPreset("plate_wine", new Color(0.38f, 0.122f, 0.141f, 1f)),
			new ColorPreset("plate_cream", new Color(0.902f, 0.863f, 0.769f, 1f)),
			new ColorPreset("plate_none", new Color(0f, 0f, 0f, 0f))
		};

		private const string KEnabled = "snd.enabled";

		private const string KPosition = "snd.position";

		private const string KFontScale = "snd.fontScale";

		private const string KPlateAlpha = "snd.plateAlpha";

		private const string KTextColor = "snd.textColor";

		private const string KPlateColor = "snd.plateColor";

		private const string KFont = "snd.font";

		private const string KHotkey = "snd.hotkey";

		internal const KeyCode DefaultHotkey = KeyCode.F10;

		internal const float MaxScale = 1.2f;

		internal const float MinScale = 0.01f;

		internal static bool HideOtherNameLabels { get; private set; } = true;


		internal static bool Enabled { get; private set; } = true;


		internal static int Position { get; private set; } = 2;


		internal static float FontScale { get; private set; } = 1f;


		internal static float PlateAlpha { get; private set; }

		internal static int TextColorIndex { get; private set; }

		internal static int PlateColorIndex { get; private set; }

		internal static KeyCode Hotkey { get; private set; } = KeyCode.F10;


		internal static int FontIndex { get; private set; }

		internal static Color TextColor => TextColors[Mathf.Clamp(TextColorIndex, 0, TextColors.Length - 1)].Color;

		internal static Color PlateColor => PlateColors[Mathf.Clamp(PlateColorIndex, 0, PlateColors.Length - 1)].Color;

		internal static int StyleSignature => (((((17 * 31 + (Enabled ? 1 : 0)) * 31 + Position) * 31 + TextColorIndex) * 31 + PlateColorIndex) * 31 + Mathf.RoundToInt(FontScale * 100f)) * 31 + Mathf.RoundToInt(PlateAlpha * 100f);

		internal static event Action Changed;

		internal static void Load()
		{
			HideOtherNameLabels = PlayerPrefs.GetInt("snd.hideotherlabels", 1) != 0;
			Enabled = PlayerPrefs.GetInt("snd.enabled", 1) != 0;
			Position = Mathf.Clamp(PlayerPrefs.GetInt("snd.position", 2), 0, 2);
			FontScale = Mathf.Clamp(PlayerPrefs.GetFloat("snd.fontScale", 1f), 0.01f, 1.2f);
			PlateAlpha = Mathf.Clamp01(PlayerPrefs.GetFloat("snd.plateAlpha", 0f));
			TextColorIndex = Mathf.Clamp(PlayerPrefs.GetInt("snd.textColor", 0), 0, TextColors.Length - 1);
			PlateColorIndex = Mathf.Clamp(PlayerPrefs.GetInt("snd.plateColor", 0), 0, PlateColors.Length - 1);
			FontIndex = Mathf.Clamp(PlayerPrefs.GetInt("snd.font", 0), 0, 1);
			Hotkey = (KeyCode)PlayerPrefs.GetInt("snd.hotkey", 291);
			if (Hotkey == KeyCode.None)
			{
				Hotkey = KeyCode.F10;
			}
		}

		internal static void SetEnabled(bool value)
		{
			if (Enabled != value)
			{
				Enabled = value;
				PlayerPrefs.SetInt("snd.enabled", value ? 1 : 0);
				Commit();
			}
		}

		internal static void SetPosition(int value)
		{
			value = Mathf.Clamp(value, 0, 2);
			if (Position != value)
			{
				Position = value;
				PlayerPrefs.SetInt("snd.position", value);
				Commit();
			}
		}

		internal static void SetFontScale(float value)
		{
			value = Mathf.Clamp(value, 0.01f, 1.2f);
			if (!(Mathf.Abs(FontScale - value) < 0.001f))
			{
				FontScale = value;
				PlayerPrefs.SetFloat("snd.fontScale", value);
				ModEntry.Log?.Log("[SIZE] font scale -> " + value.ToString("0.00") + " (max " + 1.2f.ToString("0.00") + ")");
				Commit();
			}
		}

		internal static void SetPlateAlpha(float value)
		{
			value = Mathf.Clamp01(value);
			if (!(Mathf.Abs(PlateAlpha - value) < 0.001f))
			{
				PlateAlpha = value;
				PlayerPrefs.SetFloat("snd.plateAlpha", value);
				Commit();
			}
		}

		internal static void SetTextColor(int index)
		{
			index = Mathf.Clamp(index, 0, TextColors.Length - 1);
			if (TextColorIndex != index)
			{
				TextColorIndex = index;
				PlayerPrefs.SetInt("snd.textColor", index);
				Commit();
			}
		}

		internal static void SetPlateColor(int index)
		{
			index = Mathf.Clamp(index, 0, PlateColors.Length - 1);
			if (PlateColorIndex != index)
			{
				PlateColorIndex = index;
				PlayerPrefs.SetInt("snd.plateColor", index);
				Commit();
			}
		}

		internal static void SetFontIndex(int index)
		{
			index = Mathf.Clamp(index, 0, 1);
			if (FontIndex != index)
			{
				FontIndex = index;
				PlayerPrefs.SetInt("snd.font", index);
				Commit();
				LabelOverlay.ApplyAll();
			}
		}

		internal static void SetHotkey(KeyCode key)
		{
			if (key != 0 && Hotkey != key)
			{
				Hotkey = key;
				PlayerPrefs.SetInt("snd.hotkey", (int)key);
				Commit();
			}
		}

		internal static void ResetHotkey()
		{
			SetHotkey(KeyCode.F10);
		}

		private static void Commit()
		{
			PlayerPrefs.Save();
			try
			{
				Settings.Changed?.Invoke();
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("settings callback failed: " + ex.Message);
			}
		}
	}
	internal static class SettingsWindow
	{
		private const string WindowId = "snd_settings";

		private const float WindowWidth = 560f;

		private const float MeasureHeight = 900f;

		private const float FallbackHeight = 780f;

		private const float MinMeasuredHeight = 240f;

		private const float RowSpacing = 6f;

		private const float RowHeight = 34f;

		private const float HeaderHeight = 32f;

		private const float SectionGap = 10f;

		private const int SeparatorPad = 2;

		private const float HeaderFontSize = 18f;

		private const float BodyFontSize = 14f;

		private const float ButtonFontSize = 14f;

		private const float ColumnSpacing = 6f;

		private const float LabelWidth = 116f;

		private const float SwatchWidth = 92f;

		private const float SwatchHeight = 30f;

		private const float PositionButtonWidth = 104f;

		private const float FontButtonWidth = 148f;

		private const float SliderWidth = 260f;

		private const float SliderHeight = 28f;

		private const float SliderValueWidth = 60f;

		private const float ToggleWidth = 430f;

		private const float HotkeyButtonWidth = 132f;

		private const float HotkeyResetWidth = 88f;

		private const float FooterButtonWidth = 180f;

		private const float FooterButtonHeight = 34f;

		private const float ClearNamesButtonWidth = 236f;

		private const float ClearNamesStatusWidth = 150f;

		private const float HintWidth = 436f;

		private const float HintHeight = 34f;

		private const float HintFontSize = 12f;

		private const float SwatchLift = 0.22f;

		private static readonly Color HeaderColor = MachineryStyle.TITLE_TEXT;

		private static readonly Color LabelColor = new Color(MachineryStyle.BODY_TEXT.r, MachineryStyle.BODY_TEXT.g, MachineryStyle.BODY_TEXT.b, 0.82f);

		private static readonly Color ValueColor = MachineryStyle.VALUE_TEXT;

		private static readonly Color SelectedPlate = MachineryStyle.TAB_TEXT_HOVER;

		private static readonly Color DarkText = MachineryStyle.BUTTON_TEXT;

		private static readonly Color LightText = MachineryStyle.VALUE_TEXT;

		private static readonly Color NoPlate = MachineryStyle.PANEL;

		private static CustomUIWindow _window;

		private static bool _rebuildRequested;

		private static bool _capturing;

		private static int _escapeFrame = -1;

		internal static bool IsOpen
		{
			get
			{
				if (_window != null)
				{
					return _window.IsAlive;
				}
				return false;
			}
		}

		internal static bool IsCapturing => _capturing;

		internal static bool ClosedByEscapeThisFrame => _escapeFrame == Time.frameCount;

		internal static void CloseFromEscape()
		{
			_escapeFrame = Time.frameCount;
			Close();
		}

		internal static void Toggle()
		{
			if (IsOpen)
			{
				Close();
			}
			else
			{
				Open();
			}
		}

		internal static void RequestRebuild()
		{
			_rebuildRequested = true;
		}

		internal static void ProcessRebuild()
		{
			if (_rebuildRequested)
			{
				_rebuildRequested = false;
				if (IsOpen)
				{
					Open();
				}
			}
		}

		internal static void Close()
		{
			_capturing = false;
			try
			{
				if (_window != null && _window.IsAlive)
				{
					_window.Close();
				}
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("closing the settings window failed: " + ex.Message);
			}
			_window = null;
		}

		internal static void Open()
		{
			try
			{
				Build();
				if (_window != null)
				{
					ProbablyStolen.Port.OfflineModMenu.AdaptSettings(_window);
				}
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("opening the settings window failed: " + ex);
				_window = null;
			}
		}

		internal static bool PollCapture()
		{
			if (!_capturing)
			{
				return false;
			}
			if (Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1))
			{
				_capturing = false;
				_window?.Get("hotkey_btn")?.SetText(Settings.Hotkey.ToString());
				return true;
			}
			foreach (KeyCode value in Enum.GetValues(typeof(KeyCode)))
			{
				if (Bindable(value) && Input.GetKeyDown(value))
				{
					_capturing = false;
					Settings.SetHotkey(value);
					RequestRebuild();
					return true;
				}
			}
			return true;
		}

		private static bool Bindable(KeyCode key)
		{
			if (key == KeyCode.None || key == KeyCode.Escape)
			{
				return false;
			}
			string text = key.ToString();
			if (!text.StartsWith("Mouse", StringComparison.Ordinal))
			{
				return !text.StartsWith("Joystick", StringComparison.Ordinal);
			}
			return false;
		}

		private static void BeginCapture()
		{
			_capturing = true;
			_window?.Get("hotkey_btn")?.SetText(Loc.T("press_key"));
		}

		private static void Build()
		{
			CustomUIManager instance = CustomUIManager.Instance;
			if (instance == null)
			{
				ModEntry.Log?.Warning("no CustomUIManager in this scene, cannot open settings");
				return;
			}
			string layerId = ((StoreUIManager.Instance != null) ? "overlay" : "menu");
			CustomUIBuilder customUIBuilder = instance.CreateWindow("snd_settings", Loc.T("ui_title"), layerId, null, CustomUIManager.Style.Machinery).SetCloseOnEscape(value: false).SetDraggable(draggable: true);
			// Fixed window height that fits the iPad safe area; all rows live inside a
			// ScrollRect so nothing can spill below the frame (was: SetSize(560,900) +
			// FitWindowToContent, which grew past the visible screen).
			float winHeight = Mathf.Clamp(Screen.height * 0.82f, 420f, 700f);
			customUIBuilder.SetSize(560f, winHeight);
			customUIBuilder.BeginScrollFlexible(360f);
			customUIBuilder.BeginColumn(6f);
			AddSectionHeader(customUIBuilder, "sec_name", "hdr_name");
			AddPositionRow(customUIBuilder);
			AddFontRow(customUIBuilder);
			AddSliderRow(customUIBuilder, "opt_font", 0.01f, 1.2f, Settings.FontScale, Settings.SetFontScale, "font", "F2");
			customUIBuilder.AddSpace(10f);
			AddSectionHeader(customUIBuilder, "sec_color", "hdr_color");
			AddColorGroup(customUIBuilder, "opt_text_color", Settings.TextColors, Settings.TextColorIndex, Settings.SetTextColor, "tc");
			AddColorGroup(customUIBuilder, "opt_plate_color", Settings.PlateColors, Settings.PlateColorIndex, Settings.SetPlateColor, "pc");
			AddSliderRow(customUIBuilder, "opt_plate_alpha", 0f, 1f, Settings.PlateAlpha, Settings.SetPlateAlpha, "alpha", "F2");
			customUIBuilder.AddSpace(10f);
			AddSectionHeader(customUIBuilder, "sec_display", "hdr_display");
			AddToggleRow(customUIBuilder);
			customUIBuilder.AddSpace(10f);
			// Hotkey capture needs a physical keyboard; hide the whole section on touch.
			if (!ProbablyStolen.Port.PortInput.TouchMode)
			{
				AddSectionHeader(customUIBuilder, "sec_hotkey", "hdr_hotkey");
				AddHotkeyRow(customUIBuilder);
			}
			customUIBuilder.AddSeparator(null, 2);
			AddClearNamesRow(customUIBuilder);
			customUIBuilder.AddSeparator(null, 2);
			AddFooter(customUIBuilder);
			customUIBuilder.End();
			customUIBuilder.End();
			_window = customUIBuilder.Show();
			_window.Center();
			StripFullscreenBackdrops();
		}

		private static void StripFullscreenBackdrops()
		{
			try
			{
				if (_window == null || _window.root == null)
				{
					return;
				}
				RectTransform rect = _window.Rect;
				float num = ((rect != null) ? rect.rect.width : 560f) * 1.5f;
				Image[] componentsInChildren = _window.root.GetComponentsInChildren<Image>(includeInactive: true);
				foreach (Image image in componentsInChildren)
				{
					if (!(image == null) && !(image.rectTransform == null) && image.rectTransform.rect.width > num)
					{
						image.enabled = false;
					}
				}
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("backdrop cleanup failed: " + ex.Message);
			}
		}

		private static void AddSectionHeader(CustomUIBuilder builder, string titleKey, string id)
		{
			builder.AddHeader(Loc.T(titleKey), id);
			CustomUIElement last = builder.Last;
			if (last != null)
			{
				SetHeight(last, 32f);
				StyleText(last, 18f, HeaderColor, TextAlignmentOptions.Left);
			}
			builder.AddSeparator(null, 2);
		}

		private static void AddPositionRow(CustomUIBuilder builder)
		{
			builder.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(builder, Loc.T("opt_position"));
			for (int i = 0; i < 3; i++)
			{
				int index = i;
				bool flag = Settings.Position == i;
				builder.AddButton(PositionName(i), delegate
				{
					Settings.SetPosition(index);
					RequestRebuild();
				}, "pos_" + i);
				StyleButton(builder.Last, 104f, 34f);
				if (flag)
				{
					MarkSelected(builder.Last);
				}
			}
			builder.End();
		}

		private static void AddFontRow(CustomUIBuilder builder)
		{
			builder.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(builder, Loc.T("style_font"));
			for (int i = 0; i < 2; i++)
			{
				int index = i;
				bool flag = Settings.FontIndex == i;
				builder.AddButton(Loc.T((i == 0) ? "font_default" : "font_display"), delegate
				{
					Settings.SetFontIndex(index);
					RequestRebuild();
				}, "font_" + i);
				StyleButton(builder.Last, 148f, 34f);
				if (flag)
				{
					MarkSelected(builder.Last);
				}
			}
			builder.End();
		}

		private static void AddToggleRow(CustomUIBuilder builder)
		{
			builder.BeginRow(6f, TextAnchor.MiddleLeft);
			builder.AddToggle(Loc.T("opt_show"), Settings.Enabled, Settings.SetEnabled, "enabled");
			CustomUIElement last = builder.Last;
			if (last != null)
			{
				SetBox(last, 430f, 34f);
				StyleText(last, 14f, LabelColor, TextAlignmentOptions.Left);
			}
			builder.End();
		}

		private static void AddColorGroup(CustomUIBuilder builder, string titleKey, Settings.ColorPreset[] presets, int selected, Action<int> pick, string prefix)
		{
			for (int i = 0; i < 2; i++)
			{
				builder.BeginRow(6f, TextAnchor.MiddleLeft);
				AddRowLabel(builder, (i == 0) ? Loc.T(titleKey) : string.Empty);
				for (int j = 0; j < 4; j++)
				{
					int num = i * 4 + j;
					if (num >= presets.Length)
					{
						break;
					}
					int captured = num;
					bool flag = num == selected;
					Color plate = ChipPlate(presets[num].Color);
					builder.AddButton(Loc.T(presets[num].Key), delegate
					{
						pick(captured);
						RequestRebuild();
					}, prefix + num);
					StyleSwatch(builder.Last, plate, flag);
				}
				builder.End();
			}
		}

		private static void AddSliderRow(CustomUIBuilder builder, string titleKey, float min, float max, float value, Action<float> set, string id, string format)
		{
			string valueId = id + "_value";
			Action<float> onChanged = delegate(float v)
			{
				set(v);
				_window?.Get(valueId)?.SetText(v.ToString(format));
			};
			builder.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(builder, Loc.T(titleKey));
			builder.AddSlider(min, max, value, onChanged, wholeNumbers: false, id);
			CustomUIElement last = builder.Last;
			if (last != null && last.root != null)
			{
				SetBox(last, 260f, 28f);
			}
			builder.AddLabel(value.ToString(format), valueId);
			CustomUIElement last2 = builder.Last;
			if (last2 != null)
			{
				SetBox(last2, 60f, 34f);
				StyleText(last2, 14f, ValueColor, TextAlignmentOptions.Right);
			}
			builder.End();
		}

		private static void AddHotkeyRow(CustomUIBuilder builder)
		{
			builder.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(builder, Loc.T("opt_hotkey"));
			builder.AddButton(Settings.Hotkey.ToString(), BeginCapture, "hotkey_btn");
			StyleButton(builder.Last, 132f, 34f);
			builder.AddButton(Loc.T("hotkey_reset"), delegate
			{
				Settings.ResetHotkey();
				RequestRebuild();
			}, "hotkey_reset");
			StyleButton(builder.Last, 88f, 34f);
			builder.End();
		}

		private static void AddFooter(CustomUIBuilder builder)
		{
			builder.BeginRow(6f, TextAnchor.MiddleRight);
			builder.AddFlexibleSpace();
			builder.AddButton(Loc.T("save_close"), Close, "do_close");
			StyleButton(builder.Last, 180f, 34f);
			builder.End();
		}

		private static void AddClearNamesRow(CustomUIBuilder builder)
		{
			builder.BeginRow(6f, TextAnchor.MiddleLeft);
			builder.AddButton(Loc.T("clear_names"), delegate
			{
				if (Api.HasClearNamesSubscriber)
				{
					Api.RequestClearNames();
					_window?.Get("clear_names_status")?.SetText(Loc.T("clear_names_done"));
				}
				else
				{
					int num = LocalNameClear.ClearAllCustomNames();
					_window?.Get("clear_names_status")?.SetText(Loc.T("clear_names_local") + " " + num);
				}
			}, "clear_names_btn");
			StyleButton(builder.Last, 236f, 34f);
			builder.AddLabel(string.Empty, "clear_names_status");
			CustomUIElement last = builder.Last;
			if (last != null)
			{
				SetBox(last, 150f, 34f);
				StyleText(last, 14f, ValueColor, TextAlignmentOptions.Left);
			}
			builder.End();
			builder.BeginRow(6f);
			builder.AddLabel(Loc.T("clear_names_hint"), "clear_names_hint");
			CustomUIElement last2 = builder.Last;
			if (last2 != null)
			{
				SetBox(last2, 436f, 34f);
				StyleText(last2, 12f, ValueColor, TextAlignmentOptions.Left);
			}
			builder.End();
		}

		private static void AddRowLabel(CustomUIBuilder builder, string text)
		{
			builder.AddLabel(text);
			CustomUIElement last = builder.Last;
			if (last != null)
			{
				SetBox(last, 116f, 34f);
				StyleText(last, 14f, LabelColor, TextAlignmentOptions.Left);
			}
		}

		private static void StyleButton(CustomUIElement element, float width, float height)
		{
			if (element != null)
			{
				SetBox(element, width, height);
				StyleText(element, 14f, DarkText, TextAlignmentOptions.Center);
			}
		}

		private static void MarkSelected(CustomUIElement element)
		{
			if (element != null && !(element.image == null))
			{
				element.image.sprite = MachineryStyle.ButtonPressed;
				element.image.color = SelectedPlate;
			}
		}

		private static void StyleSwatch(CustomUIElement element, Color plate, bool selected)
		{
			if (element == null)
			{
				return;
			}
			SetBox(element, 92f, 30f);
			StyleText(element, 14f, ContrastInk(plate), TextAlignmentOptions.Center);
			if (!(element.image == null))
			{
				element.image.color = (selected ? Color.Lerp(plate, Color.white, 0.22f) : plate);
				if (selected)
				{
					element.image.sprite = MachineryStyle.ButtonPressed;
				}
			}
		}

		private static void StyleText(CustomUIElement element, float size, Color color, TextAlignmentOptions alignment)
		{
			if (element != null && !(element.text == null))
			{
				TextMeshProUGUI text = element.text;
				text.fontSize = size;
				text.color = color;
				text.enableAutoSizing = false;
				text.alignment = alignment;
				text.enableWordWrapping = false;
				text.overflowMode = TextOverflowModes.Ellipsis;
			}
		}

		private static void SetBox(CustomUIElement element, float width, float height)
		{
			LayoutElement layoutElement = LayoutOf(element);
			if (!(layoutElement == null))
			{
				layoutElement.minWidth = width;
				layoutElement.preferredWidth = width;
				layoutElement.flexibleWidth = 0f;
				layoutElement.minHeight = height;
				layoutElement.preferredHeight = height;
				layoutElement.flexibleHeight = 0f;
			}
		}

		private static void SetHeight(CustomUIElement element, float height)
		{
			LayoutElement layoutElement = LayoutOf(element);
			if (!(layoutElement == null))
			{
				layoutElement.minHeight = height;
				layoutElement.preferredHeight = height;
				layoutElement.flexibleHeight = 0f;
			}
		}

		private static LayoutElement LayoutOf(CustomUIElement element)
		{
			if (element == null || element.root == null)
			{
				return null;
			}
			LayoutElement layoutElement = element.root.GetComponent<LayoutElement>();
			if (layoutElement == null)
			{
				layoutElement = element.root.AddComponent<LayoutElement>();
			}
			return layoutElement;
		}

		private static Color ChipPlate(Color preset)
		{
			if (preset.a < 0.5f)
			{
				return new Color(NoPlate.r, NoPlate.g, NoPlate.b, 1f);
			}
			return new Color(preset.r, preset.g, preset.b, 1f);
		}

		private static Color ContrastInk(Color plate)
		{
			if (!(plate.r * 0.299f + plate.g * 0.587f + plate.b * 0.114f >= 0.55f))
			{
				return LightText;
			}
			return DarkText;
		}

		private static string PositionName(int index)
		{
			return index switch
			{
				1 => Loc.T("pos_top"), 
				2 => Loc.T("pos_middle"), 
				_ => Loc.T("pos_bottom"), 
			};
		}
	}
	internal static class StylePanel
	{
		private const string Id = "snd_style";

		private const float RowSpacing = 6f;

		private const float RowHeight = 30f;

		private const float ColumnSpacing = 6f;

		private const float LabelWidth = 66f;

		private const float PositionButtonWidth = 62f;

		private const float FontButtonWidth = 96f;

		private const float HueWidth = 180f;

		private const float SliderWidth = 150f;

		private const float SliderHeight = 26f;

		private const float ValueWidth = 42f;

		private const float ResetButtonWidth = 100f;

		private const float CloseButtonWidth = 70f;

		private const float BodyFontSize = 13f;

		private const float ButtonFontSize = 13f;

		private const float ValueFontSize = 13f;

		private static readonly Color LabelColor = new Color(MachineryStyle.BODY_TEXT.r, MachineryStyle.BODY_TEXT.g, MachineryStyle.BODY_TEXT.b, 0.82f);

		private static readonly Color ValueColor = MachineryStyle.VALUE_TEXT;

		private static readonly Color DarkText = MachineryStyle.BUTTON_TEXT;

		private static readonly Color SelectedPlate = MachineryStyle.TAB_TEXT_HOVER;

		private static CustomUIWindow _window;

		private static GameItem _item;

		private static GameObject _anchor;

		private static bool _rebuild;

		private static Texture2D _hue;

		private static Texture2D _triangle;

		internal static void Open(GameItem item, GameObject anchor)
		{
			if (item != null)
			{
				_item = item;
				_anchor = anchor;
				Build();
			}
		}

		internal static void Close()
		{
			try
			{
				if (_window != null && _window.IsAlive)
				{
					_window.Close();
				}
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("style close: " + ex.Message);
			}
			_window = null;
			_item = null;
			_anchor = null;
		}

		internal static void ToggleRebuild()
		{
			_rebuild = true;
		}

		internal static void Update()
		{
			if (_window != null && _window.IsAlive && _anchor != null && !_anchor.activeInHierarchy)
			{
				Close();
			}
			if (_rebuild && !Input.GetMouseButton(0))
			{
				_rebuild = false;
				if (_window != null && _window.IsAlive)
				{
					Build();
				}
			}
		}

		private static void Touch()
		{
			if (_item != null)
			{
				LabelOverlay.RefreshItem(_item);
				LabelOverlay.RefreshIdentifier(_item);
			}
		}

		private static void Build()
		{
			ModEntry.Log?.Log("[STYLEPANEL] build frame=" + Time.frameCount);
			try
			{
				CustomUIManager instance = CustomUIManager.Instance;
				if (instance == null || _item == null)
				{
					Close();
					return;
				}
				if (_window != null && _window.IsAlive)
				{
					_window.Close();
				}
				ItemStyle.Resolved style = ItemStyle.For(_item);
				CustomUIBuilder customUIBuilder = instance.CreateWindow("snd_style", Loc.T("style_title"), "paper", null, CustomUIManager.Style.Machinery).SetCloseOnEscape(value: false).SetDraggable(draggable: true);
				customUIBuilder.SetSize(300f, 360f);
				VerticalLayoutGroup verticalLayoutGroup = ((customUIBuilder.CurrentContainer != null) ? customUIBuilder.CurrentContainer.GetComponent<VerticalLayoutGroup>() : null);
				if (verticalLayoutGroup != null)
				{
					verticalLayoutGroup.spacing = 6f;
					verticalLayoutGroup.childAlignment = TextAnchor.UpperLeft;
					verticalLayoutGroup.childForceExpandWidth = true;
				}
				AddPositionRow(customUIBuilder, style);
				AddColourRow(customUIBuilder, Loc.T("opt_text_color"), textColour: true, style.Text, "hue_text");
				AddColourRow(customUIBuilder, Loc.T("opt_plate_color"), textColour: false, style.Plate, "hue_plate");
				AddFontRow(customUIBuilder, style);
				AddSliderRow(customUIBuilder, Loc.T("style_size"), 0.01f, 1.2f, style.Scale, delegate(float v)
				{
					ItemStyle.SetScale(_item, v);
					Touch();
				}, "scale");
				AddSliderRow(customUIBuilder, Loc.T("style_alpha"), 0f, 1f, style.Alpha, delegate(float v)
				{
					ItemStyle.SetAlpha(_item, v);
				}, "alpha");
				AddFooter(customUIBuilder);
				_window = customUIBuilder.Show();
				Dock();
			}
			catch (Exception ex)
			{
				ModEntry.Log?.Warning("style build: " + ex);
				_window = null;
			}
		}

		private static void Dock()
		{
			try
			{
				if (_window != null && !(_window.Rect == null))
				{
					RectTransform rectTransform = ((_anchor != null) ? (_anchor.transform as RectTransform) : null);
					if (rectTransform == null)
					{
						_window.Center();
						return;
					}
					Rect rect = _window.Rect.rect;
					Vector3 position = rectTransform.position;
					position.x += rectTransform.rect.width * 0.5f + rect.width * 0.5f + 12f;
					_window.Rect.position = position;
				}
			}
			catch
			{
				_window?.Center();
			}
		}

		private static void AddPositionRow(CustomUIBuilder b, ItemStyle.Resolved style)
		{
			b.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(b, Loc.T("style_position"));
			AddChoice(b, Loc.T("pos_bottom"), 0, style.Position, "pos", 62f, delegate(int v)
			{
				ItemStyle.SetPosition(_item, v);
			});
			AddChoice(b, Loc.T("pos_top"), 1, style.Position, "pos", 62f, delegate(int v)
			{
				ItemStyle.SetPosition(_item, v);
			});
			AddChoice(b, Loc.T("pos_middle"), 2, style.Position, "pos", 62f, delegate(int v)
			{
				ItemStyle.SetPosition(_item, v);
			});
			b.End();
		}

		private static void AddFontRow(CustomUIBuilder b, ItemStyle.Resolved style)
		{
			b.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(b, Loc.T("style_font"));
			AddChoice(b, Loc.T("font_default"), 0, style.Font, "font", 96f, delegate(int v)
			{
				ItemStyle.SetFont(_item, v);
			});
			AddChoice(b, Loc.T("font_display"), 1, style.Font, "font", 96f, delegate(int v)
			{
				ItemStyle.SetFont(_item, v);
			});
			b.End();
		}

		private static void AddFooter(CustomUIBuilder b)
		{
			b.BeginRow(6f, TextAnchor.MiddleRight);
			b.AddFlexibleSpace();
			b.AddButton(Loc.T("style_reset"), delegate
			{
				ItemStyle.Clear(_item);
				Touch();
				ToggleRebuild();
			}, "style_reset");
			StyleButton(b.Last, 100f, 30f);
			b.AddButton(Loc.T("close"), Close, "style_close");
			StyleButton(b.Last, 70f, 30f);
			b.End();
		}

		private static void AddChoice(CustomUIBuilder b, string text, int value, int current, string prefix, float width, Action<int> set)
		{
			bool flag = value == current;
			b.AddButton(text, delegate
			{
				set(value);
				Touch();
				ToggleRebuild();
			}, prefix + "_" + value);
			StyleButton(b.Last, width, 30f);
			if (flag)
			{
				MarkSelected(b.Last);
			}
		}

		private static void AddColourRow(CustomUIBuilder b, string label, bool textColour, Color current, string id)
		{
			b.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(b, label);
			Transform transform = ((b.Last?.root != null) ? b.Last.root.transform.parent : null);
			b.AddSlider(0f, 1f, Hue(current), delegate(float hue)
			{
				Color color = Color.HSVToRGB(Mathf.Clamp01(hue), 0.78f, 1f);
				if (textColour)
				{
					ItemStyle.SetText(_item, color);
				}
				else
				{
					ItemStyle.SetPlate(_item, color);
				}
				Touch();
				ToggleRebuild();
			}, wholeNumbers: false, id);
			if (b.Last == null || b.Last.root == null || b.Last.slider == null)
			{
				if (transform != null)
				{
					BuildColourBar(transform, current, delegate(Color picked)
					{
						if (textColour)
						{
							ItemStyle.SetText(_item, picked);
						}
						else
						{
							ItemStyle.SetPlate(_item, picked);
						}
						Touch();
						ToggleRebuild();
					});
				}
			}
			else
			{
				SetBox(b.Last, 180f, 26f);
			}
			b.End();
		}

		private static void AddSliderRow(CustomUIBuilder b, string label, float min, float max, float value, Action<float> set, string id)
		{
			b.BeginRow(6f, TextAnchor.MiddleLeft);
			AddRowLabel(b, label);
			Transform transform = ((b.Last?.root != null) ? b.Last.root.transform.parent : null);
			string valueId = id + "_value";
			bool lastSliderValid = false;
			Action<float> action = delegate(float v)
			{
				set(v);
				ModEntry.Log?.Log("[SLIDER] " + id + " v=" + v.ToString("0.000") + " slider=" + (lastSliderValid ? "ok" : "null") + " frame=" + Time.frameCount);
				_window?.Get(valueId)?.SetText(v.ToString("0.00"));
			};
			b.AddSlider(min, max, Mathf.Clamp(value, min, max), action, wholeNumbers: false, id);
			lastSliderValid = b.Last != null && b.Last.slider != null;
			if (b.Last == null || b.Last.root == null || b.Last.slider == null)
			{
				if (transform != null)
				{
					BuildSlider(transform, min, max, Mathf.Clamp(value, min, max), action);
				}
			}
			else
			{
				SetBox(b.Last, 150f, 26f);
			}
			b.AddLabel(value.ToString("0.00"), valueId);
			SetBox(b.Last, 42f, 30f);
			StyleText(b.Last, 13f, ValueColor, TextAlignmentOptions.Right);
			b.End();
		}

		private static void AddRowLabel(CustomUIBuilder b, string text)
		{
			b.AddLabel(text);
			CustomUIElement last = b.Last;
			if (last != null)
			{
				SetBox(last, 66f, 30f);
				StyleText(last, 13f, LabelColor, TextAlignmentOptions.Left);
			}
		}

		private static void StyleButton(CustomUIElement element, float width, float height)
		{
			if (element != null)
			{
				SetBox(element, width, height);
				StyleText(element, 13f, DarkText, TextAlignmentOptions.Center);
			}
		}

		private static void MarkSelected(CustomUIElement element)
		{
			if (element != null && !(element.image == null))
			{
				element.image.sprite = MachineryStyle.ButtonPressed;
				element.image.color = SelectedPlate;
			}
		}

		private static void StyleText(CustomUIElement element, float size, Color color, TextAlignmentOptions alignment)
		{
			if (element != null && !(element.text == null))
			{
				TextMeshProUGUI text = element.text;
				text.fontSize = size;
				text.color = color;
				text.enableAutoSizing = false;
				text.alignment = alignment;
				text.enableWordWrapping = false;
				text.overflowMode = TextOverflowModes.Ellipsis;
			}
		}

		private static void SetBox(CustomUIElement element, float width, float height)
		{
			LayoutElement layoutElement = LayoutOf(element);
			if (!(layoutElement == null))
			{
				layoutElement.minWidth = width;
				layoutElement.preferredWidth = width;
				layoutElement.flexibleWidth = 0f;
				layoutElement.minHeight = height;
				layoutElement.preferredHeight = height;
				layoutElement.flexibleHeight = 0f;
			}
		}

		private static LayoutElement LayoutOf(CustomUIElement element)
		{
			if (element == null || element.root == null)
			{
				return null;
			}
			LayoutElement layoutElement = element.root.GetComponent<LayoutElement>();
			if (layoutElement == null)
			{
				layoutElement = element.root.AddComponent<LayoutElement>();
			}
			return layoutElement;
		}

		private static void BuildSlider(Transform row, float min, float max, float value, Action<float> onChange)
		{
			GameObject gameObject = new GameObject("snd_slider", typeof(RectTransform));
			gameObject.transform.SetParent(row, worldPositionStays: false);
			((RectTransform)gameObject.transform).sizeDelta = new Vector2(150f, 26f);
			LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
			layoutElement.minWidth = 150f;
			layoutElement.preferredWidth = 150f;
			layoutElement.flexibleWidth = 0f;
			layoutElement.minHeight = 26f;
			layoutElement.preferredHeight = 26f;
			Slider slider = gameObject.AddComponent<Slider>();
			Image image = NewImage(gameObject.transform, "Background", new Color(1f, 1f, 1f, 0.18f));
			image.rectTransform.anchorMin = new Vector2(0f, 0.35f);
			image.rectTransform.anchorMax = new Vector2(1f, 0.65f);
			image.rectTransform.sizeDelta = Vector2.zero;
			RectTransform rectTransform = NewRect(gameObject.transform, "Fill Area");
			rectTransform.anchorMin = new Vector2(0f, 0.35f);
			rectTransform.anchorMax = new Vector2(1f, 0.65f);
			rectTransform.sizeDelta = Vector2.zero;
			Image image2 = NewImage(rectTransform, "Fill", new Color(0.66f, 0.84f, 0.94f, 1f));
			image2.rectTransform.anchorMin = Vector2.zero;
			image2.rectTransform.anchorMax = Vector2.one;
			image2.rectTransform.sizeDelta = Vector2.zero;
			RectTransform rectTransform2 = NewRect(gameObject.transform, "Handle Area");
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.sizeDelta = Vector2.zero;
			Image image3 = NewImage(rectTransform2, "Handle", new Color(0.9f, 0.95f, 0.99f, 1f));
			image3.rectTransform.sizeDelta = new Vector2(10f, 20f);
			image3.raycastTarget = true;
			slider.fillRect = image2.rectTransform;
			slider.handleRect = image3.rectTransform;
			slider.targetGraphic = image3;
			slider.direction = Slider.Direction.LeftToRight;
			slider.wholeNumbers = false;
			slider.minValue = min;
			slider.maxValue = max;
			slider.value = Mathf.Clamp(value, min, max);
			slider.onValueChanged.AddListener(delegate(float v)
			{
				try
				{
					onChange(v);
				}
				catch (Exception ex)
				{
					ModEntry.Log?.Warning("slider: " + ex.Message);
				}
			});
		}

		private static void BuildColourBar(Transform row, Color current, Action<Color> onPick)
		{
			GameObject gameObject = new GameObject("snd_colour", typeof(RectTransform));
			gameObject.transform.SetParent(row, worldPositionStays: false);
			((RectTransform)gameObject.transform).sizeDelta = new Vector2(180f, 26f);
			LayoutElement layoutElement = gameObject.AddComponent<LayoutElement>();
			layoutElement.minWidth = 180f;
			layoutElement.preferredWidth = 180f;
			layoutElement.flexibleWidth = 0f;
			layoutElement.minHeight = 26f;
			layoutElement.preferredHeight = 26f;
			Slider slider = gameObject.AddComponent<Slider>();
			RectTransform rectTransform = NewRect(gameObject.transform, "Strip");
			rectTransform.anchorMin = new Vector2(0f, 0.2f);
			rectTransform.anchorMax = new Vector2(1f, 0.8f);
			rectTransform.sizeDelta = Vector2.zero;
			RawImage rawImage = rectTransform.gameObject.AddComponent<RawImage>();
			rawImage.texture = HueTexture();
			rawImage.raycastTarget = true;
			RectTransform rectTransform2 = NewRect(gameObject.transform, "Handle Area");
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.sizeDelta = Vector2.zero;
			RectTransform rectTransform3 = NewRect(rectTransform2, "Marker");
			rectTransform3.sizeDelta = new Vector2(11f, 9f);
			RawImage rawImage2 = rectTransform3.gameObject.AddComponent<RawImage>();
			rawImage2.texture = TriangleTexture();
			rawImage2.raycastTarget = true;
			slider.fillRect = null;
			slider.handleRect = rectTransform3;
			slider.targetGraphic = rawImage2;
			slider.direction = Slider.Direction.LeftToRight;
			slider.wholeNumbers = false;
			slider.minValue = 0f;
			slider.maxValue = 1f;
			slider.value = Hue(current);
			slider.onValueChanged.AddListener(delegate(float v)
			{
				onPick(Color.HSVToRGB(Mathf.Clamp01(v), 0.78f, 1f));
			});
		}

		private static Texture2D HueTexture()
		{
			if (_hue != null)
			{
				return _hue;
			}
			_hue = new Texture2D(128, 1, TextureFormat.RGBA32, mipChain: false);
			_hue.wrapMode = TextureWrapMode.Clamp;
			for (int i = 0; i < 128; i++)
			{
				_hue.SetPixel(i, 0, Color.HSVToRGB((float)i / 127f, 0.78f, 1f));
			}
			_hue.Apply();
			return _hue;
		}

		private static Texture2D TriangleTexture()
		{
			if (_triangle != null)
			{
				return _triangle;
			}
			_triangle = new Texture2D(9, 9, TextureFormat.RGBA32, mipChain: false);
			for (int i = 0; i < 9; i++)
			{
				int num = i;
				for (int j = 0; j < 9; j++)
				{
					bool flag = Mathf.Abs(j - 4) <= num;
					_triangle.SetPixel(j, i, flag ? new Color(1f, 1f, 1f, 1f) : new Color(1f, 1f, 1f, 0f));
				}
			}
			_triangle.Apply();
			return _triangle;
		}

		private static float Hue(Color color)
		{
			Color.RGBToHSV(color, out var H, out var _, out var _);
			return H;
		}

		private static RectTransform NewRect(Transform parent, string name)
		{
			GameObject gameObject = new GameObject(name, typeof(RectTransform));
			gameObject.transform.SetParent(parent, worldPositionStays: false);
			return (RectTransform)gameObject.transform;
		}

		private static Image NewImage(Transform parent, string name, Color color)
		{
			Image image = NewRect(parent, name).gameObject.AddComponent<Image>();
			image.color = color;
			image.raycastTarget = false;
			return image;
		}
	}

}

namespace ProbablyStolen.Port.BundledMods.ShowItemNames
{
	// Static hook entry points called from injected sites (tools/BundledModHooks).
	internal static class Hook
	{
		internal static bool SettingsOpen => global::ShowItemNames.SettingsWindow.IsOpen;

		internal static void OpenSettings()
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.SettingsWindow.Open();
		}

		internal static void ToggleSettings()
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.SettingsWindow.Toggle();
		}

		internal static void OnValidateSelect(GameItemElement inst)
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.ValidateSelectPatch.Postfix(inst);
		}
		internal static void OnSetCustomName(GameItem item)
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.SetCustomNamePatch.Postfix(item);
		}
		internal static void OnRemoveCustomName(GameItem item)
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.RemoveCustomNamePatch.Postfix(item);
		}
		// Returns true when the escape was consumed (settings window closed); caller must early-return true.
		internal static bool OnResolveEscape()
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return false;
			bool result = false;
			return !global::ShowItemNames.ResolveEscapePatch.Prefix(ref result) ? true : false;
		}
		internal static void OnPrinterOpen(GameItem item, LabelerBlueUIManager mgr)
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.PrinterOpenPatch.Postfix(item, mgr);
		}
		internal static void OnPrinterClose()
		{
			if (!ProbablyStolen.Port.BundledMods.ShowItemNames.StaticPort.Enabled) return;
			global::ShowItemNames.PrinterClosePatch.Postfix();
		}
	}
}
