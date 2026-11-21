// Source: Mods/声望增加显示/ReputationPop.dll v1.0.0 (decompiled)
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using Microsoft.CodeAnalysis;
using TMPro;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.ReputationPop
{
	public class ModEntry : IMod
	{
		public const string ModId = "reputation_pop";

		internal static ModLog Log;

		public void Init(ModManifest manifest)
		{
			Log = new ModLog(manifest);
			Log.Log("Reputation Pop initialized.");
		}

		public void OnEnable()
		{
		}

		public void OnDisable()
		{
			Pop.Reset();
		}

		internal static string L(string key, params object[] args)
		{
			return ModHelper.GetLocalized("reputation_pop", key, args);
		}
	}
	public static class Pop
	{
		private class Layer
		{
			public TreeNodeRender n;

			public float dx;

			public float dy;

			public float delay;

			public Color c;
		}

		private class Spark
		{
			public TreeNodeRender n;

			public Vector2 p;

			public Vector2 v;

			public float life;

			public float age;

			public Color c;
		}

		private static readonly Dictionary<string, double> pending = new Dictionary<string, double>();

		private static bool scheduled;

		// Drop deltas that were recorded but not yet flushed (the 0.12s Flush coroutine
		// snapshots pending when it fires). Live pop/spark objects are owned by their
		// Run() coroutines and always self-destroy at the end, so nothing else is needed.
		internal static void Reset()
		{
			pending.Clear();
			scheduled = false;
		}

		public static void Record(string faction, double delta)
		{
			if (Math.Abs(delta) < 0.005)
			{
				return;
			}
			pending.TryGetValue(faction, out var value);
			pending[faction] = value + delta;
			if (!scheduled)
			{
				StoreUIManager instance = StoreUIManager.Instance;
				if (instance == null)
				{
					pending.Clear();
					return;
				}
				scheduled = true;
				instance.StartCoroutine(Flush());
			}
		}

		private static IEnumerator Flush()
		{
			yield return new WaitForSecondsRealtime(0.12f);
			List<KeyValuePair<string, double>> list = new List<KeyValuePair<string, double>>(pending);
			pending.Clear();
			scheduled = false;
			int num = 0;
			foreach (KeyValuePair<string, double> item in list)
			{
				try
				{
					Spawn(item.Key, item.Value, num);
				}
				catch (Exception ex)
				{
					if (ModEntry.Log != null)
					{
						ModEntry.Log.Error("spawn failed: " + ex);
					}
				}
				num++;
			}
		}

		private static void Spawn(string faction, double delta, int index)
		{
			double num = Math.Round(Math.Abs(delta), 2);
			if (!(num <= 0.0))
			{
				string main = ((delta > 0.0) ? "+" : "-") + num.ToString("0.##", CultureInfo.InvariantCulture);
				string sub = ModEntry.L("rep_label", StoreReputation.GetFactionNameByID(faction));
				Vector2 start = StartPos();
				start.y += (float)index * 20f * Scale();
				StoreUIManager instance = StoreUIManager.Instance;
				if (instance != null)
				{
					instance.StartCoroutine(Run(start, main, sub, Bubble(faction), delta > 0.0));
				}
			}
		}

		private static float Scale()
		{
			float num = 1f;
			try
			{
				if (RenderHandler.current != null && RenderHandler.current.windowUICanvas != null)
				{
					num = RenderHandler.current.windowUICanvas.scaleFactor;
				}
			}
			catch (Exception)
			{
			}
			if (!(num > 0f))
			{
				return 1f;
			}
			return num;
		}

		private static Vector2 StartPos()
		{
			float num = LetterboxManager.GameAreaX;
			float num2 = LetterboxManager.GameAreaY;
			float num3 = LetterboxManager.GameAreaWidth;
			float num4 = LetterboxManager.GameAreaHeight;
			return new Vector2(num + num3 * 0.5f, num2 + num4 * 0.575f);
		}

		private static Color Bubble(string faction)
		{
			switch (faction)
			{
			case "FACTION_SECURITY":
				return new Color(0.93f, 0.22f, 0.22f, 1f);
			case "FACTION_BLACK_MARKET":
				return new Color(0.07f, 0.07f, 0.09f, 1f);
			case "FACTION_REVOLUTION":
				return new Color(0.25f, 0.82f, 0.35f, 1f);
			case "FACTION_UPPER_LEVEL":
			case "FACTION_TOURIST":
				return new Color(1f, 0.5f, 0.72f, 1f);
			default:
				return new Color(0.72f, 0.74f, 0.78f, 1f);
			}
		}

		private static bool IsDark(Color c)
		{
			return c.r * 0.3f + c.g * 0.59f + c.b * 0.11f < 0.25f;
		}

		private static Layer Make(string text, float size, Color c, float dx, float dy, float delay)
		{
			TreeNodeRender treeNodeRender = TreeNodeRender.InstantiateText().SetParent(RenderHandler.current.overlayRoot);
			if (treeNodeRender == null || treeNodeRender.text == null)
			{
				return null;
			}
			treeNodeRender.text.text = text;
			treeNodeRender.text.fontSize = size;
			treeNodeRender.text.enableAutoSizing = false;
			treeNodeRender.text.alignment = TextAlignmentOptions.Center;
			treeNodeRender.text.fontStyle = FontStyles.Bold;
			treeNodeRender.text.color = c;
			treeNodeRender.text.raycastTarget = false;
			treeNodeRender.text.enabled = true;
			treeNodeRender.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			treeNodeRender.rectTransform.sizeDelta = new Vector2(240f, 60f);
			return new Layer
			{
				n = treeNodeRender,
				dx = dx,
				dy = dy,
				delay = delay,
				c = c
			};
		}

		private static Spark MakeSpark(Color col, bool up, float s)
		{
			TreeNodeRender treeNodeRender = TreeNodeRender.Instantiate().SetParent(RenderHandler.current.overlayRoot);
			if (treeNodeRender == null || treeNodeRender.image == null)
			{
				return null;
			}
			treeNodeRender.image.sprite = null;
			treeNodeRender.image.raycastTarget = false;
			treeNodeRender.image.enabled = true;
			float num = UnityEngine.Random.Range(1.4f, 2.6f);
			treeNodeRender.rectTransform.pivot = new Vector2(0.5f, 0.5f);
			treeNodeRender.rectTransform.sizeDelta = new Vector2(num, num);
			float f = (up ? UnityEngine.Random.Range(15f, 165f) : UnityEngine.Random.Range(200f, 340f)) * (MathF.PI / 180f);
			float num2 = UnityEngine.Random.Range(40f, 95f) * s * (up ? 1f : 0.5f);
			Color color = Color.Lerp(col, Color.white, IsDark(col) ? (0.6f + UnityEngine.Random.value * 0.35f) : (UnityEngine.Random.value * 0.6f));
			treeNodeRender.image.color = color;
			return new Spark
			{
				n = treeNodeRender,
				v = new Vector2(Mathf.Cos(f), Mathf.Sin(f)) * num2,
				life = UnityEngine.Random.Range(0.6f, 1.1f),
				c = color
			};
		}

		private static float PopScale(float t)
		{
			if (t < 0.12f)
			{
				return Mathf.Lerp(0.2f, 1.45f, t / 0.12f);
			}
			if (t < 0.3f)
			{
				return Mathf.Lerp(1.45f, 1f, (t - 0.12f) / 0.18f);
			}
			return 1f + 0.04f * Mathf.Sin((t - 0.3f) * 10f);
		}

		private static void Put(TreeNodeRender n, float x, float y, float sc)
		{
			Vector3 position = n.rectTransform.position;
			n.rectTransform.position = new Vector3(x, y, position.z);
			n.rectTransform.localScale = new Vector3(sc, sc, 1f);
		}

		private static IEnumerator Run(Vector2 start, string main, string sub, Color col, bool up)
		{
			float s = Scale();
			bool num = IsDark(col);
			Color c = (num ? new Color(0.92f, 0.92f, 0.96f, 1f) : new Color(0.05f, 0.04f, 0.08f, 1f));
			Color c2 = (num ? col : Color.Lerp(col, Color.white, 0.45f));
			List<Layer> ls = new List<Layer>();
			Layer layer = Make(main, 17f, c, 0.9f, -0.9f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(main, 17f, c, -0.9f, -0.9f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(main, 17f, c, 0f, -1.7f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			if (num)
			{
				layer = Make(main, 17f, c, 0.9f, 0.9f, 0f);
				if (layer != null)
				{
					ls.Add(layer);
				}
				layer = Make(main, 17f, c, -0.9f, 0.9f, 0f);
				if (layer != null)
				{
					ls.Add(layer);
				}
				layer = Make(main, 17f, c, 0f, 1.7f, 0f);
				if (layer != null)
				{
					ls.Add(layer);
				}
			}
			layer = Make(main, 17f, col, 0f, 0f, 0f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(sub, 7f, c, 0.7f, -12.2f, 0.12f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			layer = Make(sub, 7f, c2, 0f, -11.5f, 0.12f);
			if (layer != null)
			{
				ls.Add(layer);
			}
			List<Spark> sp = new List<Spark>();
			int num2 = (up ? 16 : 6);
			for (int i = 0; i < num2; i++)
			{
				Spark spark = MakeSpark(col, up, s);
				if (spark != null)
				{
					spark.p = start;
					sp.Add(spark);
				}
			}
			float t = 0f;
			while (t < 1.8f)
			{
				yield return null;
				float unscaledDeltaTime = Time.unscaledDeltaTime;
				t += unscaledDeltaTime;
				float num3 = PopScale(t);
				float num4 = Mathf.Clamp01(t / 1.8f);
				float num5 = (up ? 1f : (-1f)) * (1f - Mathf.Pow(1f - num4, 2.2f)) * 30f;
				float num6 = Mathf.Sin(t * 9f) * (up ? 0.6f : 1.6f) * (1f - num4);
				float num7 = ((t < 1.15f) ? 1f : Mathf.Clamp01(1f - (t - 1.15f) / 0.65f));
				foreach (Layer item in ls)
				{
					if (!(item.n == null) && !(item.n.text == null))
					{
						float a = ((item.delay > 0f) ? (Mathf.Clamp01((t - item.delay) / 0.15f) * num7) : num7);
						Color c3 = item.c;
						c3.a = a;
						item.n.text.color = c3;
						Put(item.n, start.x + (item.dx + num6) * s * num3, start.y + num5 * s + item.dy * s * num3, num3);
					}
				}
				foreach (Spark item2 in sp)
				{
					if (!(item2.n == null) && !(item2.n.image == null))
					{
						item2.age += unscaledDeltaTime;
						item2.v.y -= 120f * s * unscaledDeltaTime;
						item2.p += item2.v * unscaledDeltaTime;
						Color c4 = item2.c;
						c4.a = Mathf.Clamp01(1f - item2.age / item2.life);
						item2.n.image.color = c4;
						Put(item2.n, item2.p.x, item2.p.y, 1f);
					}
				}
			}
			foreach (Layer item3 in ls)
			{
				if (item3.n != null)
				{
					UnityEngine.Object.Destroy(item3.n.gameObject);
				}
			}
			foreach (Spark item4 in sp)
			{
				if (item4.n != null)
				{
					UnityEngine.Object.Destroy(item4.n.gameObject);
				}
			}
		}
	}
	public static class TradePatch
	{
		internal static void Prefix(string factionId, out double __state)
		{
			__state = double.NaN;
			try
			{
				StoreReputation storeReputation = StoreReputation.GetStoreReputation(factionId);
				if (storeReputation != null)
				{
					__state = storeReputation.GetReputationExact();
				}
			}
			catch (Exception)
			{
			}
		}

		internal static void Postfix(string factionId, double __state)
		{
			try
			{
				if (!double.IsNaN(__state))
				{
					StoreReputation storeReputation = StoreReputation.GetStoreReputation(factionId);
					if (storeReputation != null)
					{
						Pop.Record(factionId, storeReputation.GetReputationExact() - __state);
					}
				}
			}
			catch (Exception ex)
			{
				if (ModEntry.Log != null)
				{
					ModEntry.Log.Error("trade patch failed: " + ex);
				}
			}
		}
	}

	// Static hook entry points called from StoreReputation.OnItemTraded (injected by tools/BundledModHooks).
	internal static class Hook
	{
		internal static void OnItemTradedPrefix(string factionId, out double state)
		{
			state = double.NaN;
			if (!StaticPort.Enabled) return;
			TradePatch.Prefix(factionId, out state);
		}
		internal static void OnItemTradedPostfix(string factionId, double state)
		{
			if (!StaticPort.Enabled || double.IsNaN(state)) return;
			TradePatch.Postfix(factionId, state);
		}
	}
}
