// Source: Mods/交易显示增强/EnhancedTradeDisplay.dll v1.0 (decompiled)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using Microsoft.CodeAnalysis;
using TMPro;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.TradeDisplay
{
	public class BetterTradingMod : IMod
	{
		private const string Tag = "[抄价]";

		private const string BoughtPriceTag = "BOUGHT_PRICE_TAG";

		private const string RowTag = " 赚";

		private const string RowTagBuy = " 预计赚";

		private const string TotalTag = " · 合计";

		private const string BarterBlockTag = "合计进货价格：";

		private const string BarterLabelTagProfit = "标签价预计赚：";

		private const string BarterLabelMarketProfit = "市场价预计赚：";

		internal static BetterTradingMod Instance;

		private static ModLog _log;

		private static ConfigEntry<bool> _nightReport;

		private static ConfigEntry<bool> _bargainHelper;

		private const string ColorGreen = "#00E676";

		private const string ColorRed = "#FF5252";

		private const string ColorWhite = "#FFFFFF";

		internal static bool NightReportEnabled
		{
			get
			{
				if (_nightReport != null)
				{
					return _nightReport.Value;
				}
				return true;
			}
		}

		internal static bool BargainHelperEnabled
		{
			get
			{
				if (_bargainHelper != null)
				{
					return _bargainHelper.Value;
				}
				return true;
			}
		}

		public void Init(ModManifest manifest)
		{
			Instance = this;
			_log = new ModLog(manifest);
			ModConfig config = ModHelper.GetConfig(manifest.ID);
			_nightReport = config.Define("NightReportProfit", defaultValue: true, "交易报价", () => "夜间报告显示当日收益", () => "在每日夜间报告中追加销售额、进货支出和净收益");
			_bargainHelper = config.Define("BargainHelper", defaultValue: true, "交易报价", () => "议价界面显示声望得失", () => "在议价档位提示中追加预计声望变化");
		}

		public void OnEnable()
		{
			_log?.Log("[抄价] 更好的交易显示 v1.0 已启用。");
			InvalidateNegotiationRows();
		}

		public void OnDisable()
		{
			_log?.Log("[抄价] 更好的交易显示 已停用。");
			BargainHUD.Reset();
			DayStats.Reset();
			InvalidateNegotiationRows();
		}

		// Force NegociationUIManager to redraw rows now that enrichment is on/off;
		// builtSignature does not cover row text, so without this the stale profit
		// suffix would linger until the next data change.
		private static void InvalidateNegotiationRows()
		{
			try
			{
				NegociationUIManager.Instance?.InvalidateRowCache();
			}
			catch (System.Exception ex)
			{
				_log?.Warning("[抄价] invalidate negotiation rows failed: " + ex.Message);
			}
		}

		internal static void LogInfo(string message)
		{
			_log?.Log(message);
		}

		internal static void LogWarning(string message)
		{
			_log?.Warning(message);
		}

		internal static void LogError(string message)
		{
			_log?.Error(message);
		}

		internal static void EnrichItemRow(GameItem item, ref string right)
		{
			if (item == null)
			{
				return;
			}
			try
			{
				PlayerStore instance = PlayerStore.Instance;
				NegociationUIManager instance2 = NegociationUIManager.Instance;
				if (instance == null || instance2 == null || instance.currentClientInstance == null)
				{
					return;
				}
				StoreClient.ClientIntent currentClientIntent = instance.GetCurrentClientIntent();
				switch (currentClientIntent)
				{
				case StoreClient.ClientIntent.BARTER:
					AppendBarterSummary(item, instance2, instance, ref right);
					return;
				case StoreClient.ClientIntent.UNDEFINED:
					return;
				}
				bool flag = DeterminePlayerSells(instance, instance2, currentClientIntent);
				if (BelongsToTradeSide(item, flag))
				{
					StoreClient storeClient = GetStoreClient(instance);
					if (!flag || ClientWantsItem(instance2, storeClient, item))
					{
						GetCostValue(instance2, item, flag, out var cost, out var value);
						right = right + (flag ? " 赚" : " 预计赚") + ColoredSigned(value - cost);
					}
				}
			}
			catch (Exception ex)
			{
				LogOnce.Warning("[抄价] 计算交易行利润失败: " + ex.Message);
			}
		}

		private static void AppendBarterSummary(GameItem rowItem, NegociationUIManager ui, PlayerStore store, ref string right)
		{
			try
			{
				List<GameItem> sellableItem = ui.GetSellableItem();
				if (sellableItem == null || sellableItem.Count == 0 || sellableItem[0] != rowItem)
				{
					return;
				}
				StoreClient storeClient = GetStoreClient(store);
				if (storeClient?.barterOffer != null && !storeClient.barterOffer.IsBarterAcceptable())
				{
					return;
				}
				List<GameItem> list = store.FindAllItem(isOwn: false);
				long num = 0L;
				long num2 = 0L;
				long num3 = 0L;
				foreach (GameItem item in sellableItem)
				{
					if (item != null)
					{
						num += BuyPrice(item) * Math.Max(1, item.unitCount);
					}
				}
				if (list != null)
				{
					foreach (GameItem item2 in list)
					{
						if (item2 != null && !IsOwnedByPlayer(item2))
						{
							int num4 = Math.Max(1, item2.unitCount);
							num2 += BaseValue(item2) * num4;
							num3 += RetailValue(item2) * num4;
						}
					}
				}
				right = right + "\n合计进货价格：" + ColoredCredits(num) + "\n标签价预计赚：" + ColoredSigned(num2 - num) + "\n市场价预计赚：" + ColoredSigned(num3 - num);
			}
			catch (Exception ex)
			{
				LogOnce.Warning("[抄价] 易物收益计算失败: " + ex.Message);
			}
		}

		internal static List<GameItem> CollectItems(bool selling)
		{
			List<GameItem> list = new List<GameItem>();
			try
			{
				NegociationUIManager instance = NegociationUIManager.Instance;
				if (instance == null)
				{
					return list;
				}
				List<GameItem> list2 = (selling ? instance.GetSellableItem() : PlayerStore.Instance?.FindAllItem(isOwn: false));
				if (list2 == null)
				{
					return list;
				}
				for (int i = 0; i < list2.Count; i++)
				{
					GameItem gameItem = list2[i];
					if (gameItem != null && selling == IsOwnedByPlayer(gameItem))
					{
						list.Add(gameItem);
					}
				}
				return list;
			}
			catch (Exception ex)
			{
				LogOnce.Warning("[抄价] 取本单物品列表失败: " + ex.Message);
				return list;
			}
		}

		private static bool BelongsToTradeSide(GameItem item, bool playerSells)
		{
			if (item == null)
			{
				return false;
			}
			return IsOwnedByPlayer(item) == playerSells;
		}

		internal static long BuyPrice(GameItem item)
		{
			if (item == null)
			{
				return 0L;
			}
			try
			{
				TagState tagReadonly = item.GetTagReadonly("BOUGHT_PRICE_TAG");
				if (tagReadonly != null && tagReadonly.IsEnabled())
				{
					int @int = tagReadonly.GetInt();
					if (@int > 0)
					{
						return @int;
					}
				}
			}
			catch
			{
			}
			try
			{
				long unitBaseValue = item.unitBaseValue;
				if (unitBaseValue > 0)
				{
					return unitBaseValue;
				}
			}
			catch
			{
			}
			try
			{
				long lateUnitValue = item.lateUnitValue;
				if (lateUnitValue > 0)
				{
					return lateUnitValue;
				}
			}
			catch
			{
			}
			return 0L;
		}

		internal static long OfferValue(GameItem item)
		{
			if (item == null)
			{
				return 0L;
			}
			try
			{
				return item.GetNegociatedValue();
			}
			catch
			{
				return 0L;
			}
		}

		private static long RetailValue(GameItem item)
		{
			if (item == null)
			{
				return 0L;
			}
			try
			{
				long currentValue = item.GetCurrentValue(useRetailMarkup: true, withChild: true, includeEvents: true, forceMarkup: false, 0L);
				if (currentValue > 0)
				{
					return currentValue;
				}
			}
			catch
			{
			}
			return OfferValue(item);
		}

		private static long BaseValue(GameItem item)
		{
			if (item == null)
			{
				return 0L;
			}
			try
			{
				long baseValue = item.GetBaseValue();
				if (baseValue > 0)
				{
					return baseValue;
				}
			}
			catch
			{
			}
			return RetailValue(item);
		}

		internal static bool IsOwnedByPlayer(GameItem item)
		{
			if (item == null)
			{
				return false;
			}
			try
			{
				return GeneralHelper.IsItemEffectivelyOwned(item);
			}
			catch
			{
				return true;
			}
		}

		private static StoreClient GetStoreClient(PlayerStore store)
		{
			if (store == null)
			{
				return null;
			}
			try
			{
				StoreClientInstance currentClientInstance = store.currentClientInstance;
				if (currentClientInstance != null)
				{
					StoreClient clientBlueprint = currentClientInstance.GetClientBlueprint();
					if (clientBlueprint != null)
					{
						return clientBlueprint;
					}
				}
			}
			catch
			{
			}
			try
			{
				StoreClientInstance lastVisitedClient = store.lastVisitedClient;
				if (lastVisitedClient != null)
				{
					StoreClient clientBlueprint2 = lastVisitedClient.GetClientBlueprint();
					if (clientBlueprint2 != null)
					{
						return clientBlueprint2;
					}
				}
			}
			catch
			{
			}
			return null;
		}

		private static bool ClientWantsItem(NegociationUIManager ui, StoreClient client, GameItem item)
		{
			if (item == null)
			{
				return false;
			}
			if (client != null)
			{
				try
				{
					return client.IsClientBuyingThisItem(item);
				}
				catch
				{
				}
			}
			try
			{
				if (!string.IsNullOrEmpty((ui != null) ? ui.GetNotBuyingReason(item) : null))
				{
					return false;
				}
			}
			catch
			{
			}
			return true;
		}

		private static bool DeterminePlayerSells(PlayerStore store, NegociationUIManager ui, StoreClient.ClientIntent intent)
		{
			StoreClient storeClient = GetStoreClient(store);
			if (storeClient != null)
			{
				try
				{
					if (storeClient.IsClientBuying())
					{
						return true;
					}
				}
				catch
				{
				}
				try
				{
					if (storeClient.IsClientSelling())
					{
						return false;
					}
				}
				catch
				{
				}
			}
			if (intent != StoreClient.ClientIntent.BUY && intent != StoreClient.ClientIntent.SELLNBUY)
			{
				return intent == StoreClient.ClientIntent.WHOLESALE;
			}
			return true;
		}

		private static void GetCostValue(NegociationUIManager ui, GameItem item, bool playerSells, out long cost, out long value)
		{
			if (playerSells)
			{
				cost = BuyPrice(item);
				value = OfferValue(item);
			}
			else
			{
				cost = PaidPrice(ui, item);
				value = RetailValue(item);
			}
		}

		private static long PaidPrice(NegociationUIManager ui, GameItem item)
		{
			if (item == null)
			{
				return 0L;
			}
			try
			{
				int num = ((ui != null) ? ui.GetFinalOfferValue(item) : 0);
				if (num > 0)
				{
					return num;
				}
			}
			catch
			{
			}
			long num2 = OfferValue(item);
			if (num2 > 0)
			{
				return num2;
			}
			return BuyPrice(item);
		}

		private static string StripMarks(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}
			int num = text.IndexOf("合计进货价格：", StringComparison.Ordinal);
			if (num >= 0)
			{
				text = text.Substring(0, num).TrimEnd();
			}
			string[] array = text.Split('\n');
			for (int i = 0; i < array.Length; i++)
			{
				int num2 = array[i].IndexOf(" 预计赚", StringComparison.Ordinal);
				if (num2 >= 0)
				{
					array[i] = array[i].Substring(0, num2);
				}
				int num3 = array[i].IndexOf(" 赚", StringComparison.Ordinal);
				if (num3 >= 0)
				{
					array[i] = array[i].Substring(0, num3);
				}
				int num4 = array[i].IndexOf(" · 合计", StringComparison.Ordinal);
				if (num4 >= 0)
				{
					array[i] = array[i].Substring(0, num4);
				}
			}
			return string.Join("\n", array);
		}

		private static string Enrich(string baseText, List<long?> profits, long totalCost, long totalValue, bool playerSells)
		{
			if (string.IsNullOrEmpty(baseText))
			{
				return baseText ?? "";
			}
			string[] array = baseText.Split('\n');
			string text = (playerSells ? " 赚" : " 预计赚");
			string text2 = (playerSells ? "成本" : "进货");
			string text3 = (playerSells ? "利润" : "预计赚");
			int num = Math.Min(profits.Count, array.Length);
			for (int i = 0; i < num; i++)
			{
				if (profits[i].HasValue)
				{
					array[i] = array[i] + text + ColoredSigned(profits[i].Value);
				}
			}
			long value = totalValue - totalCost;
			int num2 = array.Length - 1;
			array[num2] = array[num2] + " · 合计 " + text2 + " " + ColoredCredits(totalCost) + " · " + text3 + " " + ColoredSigned(value);
			return string.Join("\n", array);
		}

		internal static string Credits(long value)
		{
			return value.ToString("N0", CultureInfo.InvariantCulture);
		}

		internal static string Signed(long value)
		{
			if (value > 0)
			{
				return "+" + Credits(value);
			}
			return Credits(value);
		}

		private static string ColoredSigned(long value)
		{
			string text = Signed(value) + "€";
			string text2 = ((value > 0) ? "#FF5252" : ((value < 0) ? "#00E676" : "#FFFFFF"));
			return "<color=" + text2 + ">" + text + "</color>";
		}

		private static string ColoredCredits(long value)
		{
			return "<color=#FFFFFF>" + Credits(value) + "€</color>";
		}
	}
	internal static class P_TradeItemProfit
	{
		internal static void Prefix(GameItem item, string refusal, ref string right)
		{
			BetterTradingMod.EnrichItemRow(item, ref right);
		}
	}
	internal static class P_BargainHoverEnter
	{
		internal static void Prefix(BargainButton __instance, BargainType ___bargainType, int ___percent)
		{
			BargainHUD.SetHover(__instance, ___bargainType, ___percent);
		}
	}
	internal static class P_BargainHoverExit
	{
		internal static void Prefix(BargainButton __instance)
		{
			BargainHUD.ClearHover(__instance);
		}
	}
	internal static class P_BargainRepText
	{
		internal static void Prefix(TextMeshProUGUI ___repLine)
		{
			BargainHUD.CaptureRepLine(___repLine);
		}
	}
	internal static class P_BargainTooltipUpdate
	{
		internal static void Prefix()
		{
			try
			{
				BargainHUD.Render();
			}
			catch (Exception ex)
			{
				LogOnce.Error("[抄价] 议价提示渲染异常: " + ex.Message);
			}
		}
	}
	internal static class P_StatBuyFromTable
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatSellFromTable
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatAcceptBarter
	{
		internal static void Prefix()
		{
			DayStats.Enter(barter: true);
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatOnOfferAcceptClick
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatBuyMultipleItem
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatSellMultiple
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatOnWholesaleClick
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatOnConfirmYes
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatConfirmYes
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatBuyItem
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_StatSellItem
	{
		internal static void Prefix()
		{
			DayStats.Enter();
		}

		internal static void Postfix()
		{
			DayStats.Exit();
		}
	}
	internal static class P_NightReportDayStats
	{
		internal static void Prefix()
		{
			DayStats.OnDayStart();
		}
	}
	internal static class DayStats
	{
		private const string ReportBaseColor = "B26A00";

		private const string ReportExpenseHex = "#2E9E4F";

		private const string ReportNetUpHex = "#D93025";

		private const string ReportNetDownHex = "#2E9E4F";

		private static int _depth;

		private static int _depthFrame;

		private static int _cashBefore;

		private static int _day = -1;

		private static long _income;

		private static long _expense;

		private static int _salesCount;

		private static long _soldCost;

		private static long _snapSoldCost;

		private static bool _skipTrade;

		internal static void Enter(bool barter = false)
		{
			if (!BetterTradingMod.NightReportEnabled)
			{
				return;
			}
			try
			{
				int frameCount = Time.frameCount;
				if (_depth > 0 && frameCount != _depthFrame)
				{
					_depth = 0;
				}
				if (_depth == 0)
				{
					_depthFrame = frameCount;
					_cashBefore = -1;
					_snapSoldCost = 0L;
					_skipTrade = barter || IsBarterIntent();
					PlayerStore instance = PlayerStore.Instance;
					if (instance != null)
					{
						EnsureDay();
						_cashBefore = instance.playerCash;
						if (!_skipTrade)
						{
							_snapSoldCost = SnapshotSoldCost();
						}
					}
				}
				_depth++;
			}
			catch
			{
			}
		}

		internal static void Exit()
		{
			if (!BetterTradingMod.NightReportEnabled)
			{
				_depth = 0;
				return;
			}
			try
			{
				if (_depth <= 0)
				{
					_depth = 0;
					return;
				}
				_depth--;
				if (_depth > 0 || _cashBefore < 0 || _skipTrade)
				{
					return;
				}
				PlayerStore instance = PlayerStore.Instance;
				if (instance == null)
				{
					return;
				}
				long num = (long)instance.playerCash - (long)_cashBefore;
				if (num != 0L)
				{
					EnsureDay();
					if (num > 0)
					{
						_income += num;
						_soldCost += _snapSoldCost;
						_salesCount++;
					}
					else
					{
						_expense += -num;
					}
				}
			}
			catch
			{
			}
		}

		internal static void OnDayStart()
		{
			try
			{
				WriteToNightReport();
			}
			catch (Exception ex)
			{
				LogOnce.Warning("[抄价] 写入夜间报告失败: " + ex.Message);
			}
			finally
			{
				Reset();
			}
		}

		private static void WriteToNightReport()
		{
			if (!BetterTradingMod.NightReportEnabled || (_income <= 0 && _expense <= 0))
			{
				return;
			}
			PlayerStore instance = PlayerStore.Instance;
			if (instance != null)
			{
				long value = _income - _expense;
				string log = "【交易收益】销售额 " + BetterTradingMod.Credits(_income) + "€ · " + Tag("进货支出 " + BetterTradingMod.Credits(_expense) + "€", "#2E9E4F") + " · " + Tag("现金净收益 " + BetterTradingMod.Signed(value) + "€", ProfitHex(value));
				instance.AddNightLog(log, "B26A00");
				if (_salesCount > 0)
				{
					long value2 = _income - _soldCost;
					string log2 = "【交易收益】" + Tag("卖出净赚 " + BetterTradingMod.Signed(value2) + "€", ProfitHex(value2)) + "（" + Tag("卖出成本 " + BetterTradingMod.Credits(_soldCost) + "€", "#2E9E4F") + "）";
					instance.AddNightLog(log2, "B26A00");
				}
				BetterTradingMod.LogInfo("[抄价] 夜间报告已写入当日收益。");
			}
		}

		private static string Tag(string text, string hex)
		{
			return "<color=" + hex + ">" + text + "</color>";
		}

		private static string ProfitHex(long value)
		{
			if (value >= 0)
			{
				return "#D93025";
			}
			return "#2E9E4F";
		}

		private static long SnapshotSoldCost()
		{
			try
			{
				List<GameItem> list = BetterTradingMod.CollectItems(selling: true);
				if (list.Count == 0)
				{
					GameItem gameItem = null;
					try
					{
						gameItem = ((PlayerStore.Instance != null) ? PlayerStore.Instance.currentNegociatedItem : null);
					}
					catch
					{
					}
					if (gameItem == null)
					{
						try
						{
							gameItem = ((NegociationUIManager.Instance != null) ? NegociationUIManager.Instance.currentNegociatedItem : null);
						}
						catch
						{
						}
					}
					if (gameItem != null && BetterTradingMod.IsOwnedByPlayer(gameItem))
					{
						list.Add(gameItem);
					}
				}
				long num = 0L;
				for (int i = 0; i < list.Count; i++)
				{
					GameItem gameItem2 = list[i];
					if (gameItem2 != null)
					{
						long num2 = BetterTradingMod.BuyPrice(gameItem2);
						int num3 = 1;
						try
						{
							num3 = Math.Max(1, gameItem2.unitCount);
						}
						catch
						{
							num3 = 1;
						}
						num += num2 * num3;
					}
				}
				return num;
			}
			catch
			{
				return 0L;
			}
		}

		private static bool IsBarterIntent()
		{
			try
			{
				PlayerStore instance = PlayerStore.Instance;
				return instance != null && instance.GetCurrentClientIntent() == StoreClient.ClientIntent.BARTER;
			}
			catch
			{
				return false;
			}
		}

		private static void EnsureDay()
		{
			int num = CurrentDay();
			if (num >= 0 && num != _day)
			{
				_day = num;
				ResetCounters();
			}
		}

		internal static void Reset()
		{
			_day = CurrentDay();
			_depth = 0;
			ResetCounters();
		}

		private static void ResetCounters()
		{
			_income = 0L;
			_expense = 0L;
			_soldCost = 0L;
			_salesCount = 0;
			_snapSoldCost = 0L;
		}

		private static int CurrentDay()
		{
			try
			{
				return StoreStation.GetDayCounter();
			}
			catch
			{
				return -1;
			}
		}
	}
	internal static class BargainHUD
	{
		private const string Mark = "\n<size=90%><color=#8A5A00>";

		private const string MarkEnd = "</color></size>";

		private static BargainButton _hoveredButton;

		internal static BargainType HoveredType { get; private set; }

		internal static int HoveredPercent { get; private set; }

		internal static bool IsHovering { get; private set; }

		internal static string ReputationText { get; private set; }

		internal static void SetHover(BargainButton button, BargainType type, int percent)
		{
			_hoveredButton = button;
			HoveredType = type;
			HoveredPercent = percent;
			IsHovering = true;
		}

		internal static void ClearHover(BargainButton button)
		{
			if (_hoveredButton == button)
			{
				_hoveredButton = null;
				IsHovering = false;
			}
		}

		internal static void Reset()
		{
			_hoveredButton = null;
			HoveredType = default(BargainType);
			HoveredPercent = 0;
			IsHovering = false;
			ReputationText = null;
			// Strip any appended rep-hint line still sitting in the live tooltip;
			// without this the mark persists until the tooltip is closed/rewritten
			// because Render (which normally strips it) no longer runs while disabled.
			try
			{
				TextMeshProUGUI content = TooltipManager._instance?.content;
				if ((UnityEngine.Object)(object)content != null && !string.IsNullOrEmpty(content.text))
				{
					string stripped = StripMark(content.text);
					if (stripped != content.text)
					{
						content.text = stripped;
					}
				}
			}
			catch (System.Exception ex)
			{
				LogOnce.Warning("[抄价] 清理议价提示残留失败: " + ex.Message);
			}
		}

		internal static void CaptureRepLine(TextMeshProUGUI line)
		{
			ReputationText = (((UnityEngine.Object)(object)line != null) ? line.text : null);
		}

		internal static void Render()
		{
			TooltipManager tooltipManager = null;
			try
			{
				tooltipManager = TooltipManager._instance;
			}
			catch
			{
			}
			if (tooltipManager == null)
			{
				return;
			}
			TextMeshProUGUI textMeshProUGUI = null;
			try
			{
				textMeshProUGUI = tooltipManager.content;
			}
			catch
			{
			}
			if ((UnityEngine.Object)(object)textMeshProUGUI == null)
			{
				return;
			}
			bool flag = false;
			try
			{
				GameObject tooltipGameobject = tooltipManager.tooltipGameobject;
				flag = tooltipGameobject != null && tooltipGameobject.activeInHierarchy;
			}
			catch
			{
			}
			if (!flag)
			{
				return;
			}
			BargainType hoveredType = HoveredType;
			int hoveredPercent = HoveredPercent;
			if (!IsHovering)
			{
				return;
			}
			string text;
			try
			{
				text = textMeshProUGUI.text ?? "";
			}
			catch
			{
				return;
			}
			string text2 = StripMark(text);
			string text3 = text2;
			if (BetterTradingMod.BargainHelperEnabled)
			{
				string faction = null;
				try
				{
					StoreClient storeClient = PlayerStore.Instance?.currentClientInstance?.GetClientBlueprint();
					if (storeClient != null)
					{
						faction = storeClient.clientFaction;
					}
				}
				catch
				{
				}
				string text4 = RepLine(hoveredType, hoveredPercent, faction);
				if (BetterTradingMod.BargainHelperEnabled && !string.IsNullOrEmpty(text4))
				{
					text3 = text2 + "\n<size=90%><color=#8A5A00>" + text4 + "</color></size>";
				}
			}
			if (!(text3 != text))
			{
				return;
			}
			try
			{
				if (!textMeshProUGUI.richText)
				{
					textMeshProUGUI.richText = true;
				}
				textMeshProUGUI.text = text3;
			}
			catch (Exception ex)
			{
				LogOnce.Warning("[抄价] 写入议价提示窗口失败: " + ex.Message);
			}
		}

		private static string RepLine(BargainType type, int percent, string faction)
		{
			try
			{
				if (type == BargainType.Threaten || type == BargainType.Blackmail)
				{
					return FixedRepLine(type, faction);
				}
				if (!TryPer1000(type, out var per))
				{
					return null;
				}
				double num = DealValue(type == BargainType.Discount || type == BargainType.Markup) * ValueFactor(type, percent);
				if (num <= 0.0 || per == 0.0)
				{
					return null;
				}
				double v = per * num / 1000.0;
				string text = FactionName(faction) + " 声望 " + RepNum(v);
				if (type == BargainType.Markup || type == BargainType.BuyingDiscount)
				{
					text += "（拒绝或离开可能另有声望影响）";
				}
				return text;
			}
			catch (Exception ex)
			{
				LogOnce.Warning("[抄价] 议价声望提示计算失败: " + ex.Message);
				return null;
			}
		}

		private static string FixedRepLine(BargainType type, string faction)
		{
			return FactionName(faction) + " 声望变化请以游戏内该档位说明为准";
		}

		private static bool TryPer1000(BargainType type, out double per1000)
		{
			per1000 = 0.0;
			try
			{
				string reputationText = ReputationText;
				if (string.IsNullOrEmpty(reputationText))
				{
					return false;
				}
				string value = ((type == BargainType.BuyingMarkup || type == BargainType.BuyingDiscount) ? "购买" : "出售");
				int num = reputationText.IndexOf(value);
				if (num < 0)
				{
					return false;
				}
				int num2 = reputationText.IndexOf('(', num);
				if (num2 < 0)
				{
					return false;
				}
				int i;
				for (i = num2 + 1; i < reputationText.Length && (char.IsDigit(reputationText[i]) || reputationText[i] == '-' || reputationText[i] == '+' || reputationText[i] == '.' || reputationText[i] == ','); i++)
				{
				}
				if (i == num2 + 1)
				{
					return false;
				}
				return double.TryParse(reputationText.Substring(num2 + 1, i - num2 - 1).Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out per1000);
			}
			catch
			{
				return false;
			}
		}

		private static double ValueFactor(BargainType type, int percent)
		{
			double num = (double)Math.Abs(percent) / 100.0;
			switch (type)
			{
			case BargainType.Discount:
			case BargainType.BuyingDiscount:
				return 1.0 - num;
			case BargainType.Markup:
			case BargainType.BuyingMarkup:
				return 1.0 + num;
			default:
				return 1.0;
			}
		}

		private static double DealValue(bool selling)
		{
			try
			{
				NegociationUIManager instance = NegociationUIManager.Instance;
				PlayerStore instance2 = PlayerStore.Instance;
				if (instance == null || instance2 == null)
				{
					return 0.0;
				}
				List<GameItem> list = BetterTradingMod.CollectItems(selling);
				double num = 0.0;
				for (int i = 0; i < list.Count; i++)
				{
					GameItem gameItem = list[i];
					if (gameItem != null)
					{
						int num2 = 1;
						try
						{
							num2 = gameItem.unitCount;
						}
						catch
						{
						}
						if (num2 < 1)
						{
							num2 = 1;
						}
						num += (double)(BetterTradingMod.OfferValue(gameItem) * num2);
					}
				}
				return num;
			}
			catch
			{
				return 0.0;
			}
		}

		private static string FactionName(string factionId)
		{
			if (string.IsNullOrEmpty(factionId))
			{
				return "该派系";
			}
			try
			{
				string factionNameByID = StoreReputation.GetFactionNameByID(factionId);
				if (!string.IsNullOrEmpty(factionNameByID))
				{
					return factionNameByID;
				}
			}
			catch
			{
			}
			return factionId;
		}

		private static string RepNum(double v)
		{
			return v.ToString("+0.##;-0.##;0", CultureInfo.InvariantCulture);
		}

		private static string StripMark(string text)
		{
			if (string.IsNullOrEmpty(text))
			{
				return "";
			}
			int num = text.IndexOf("\n<size=90%><color=#8A5A00>", StringComparison.Ordinal);
			if (num < 0)
			{
				return text;
			}
			return text.Substring(0, num);
		}
	}
	internal static class LogOnce
	{
		private static readonly HashSet<string> Seen = new HashSet<string>();

		internal static void Warning(string message)
		{
			Emit(message, warning: true);
		}

		internal static void Error(string message)
		{
			Emit(message, warning: false);
		}

		private static void Emit(string message, bool warning)
		{
			try
			{
				if (!string.IsNullOrEmpty(message) && Seen.Add(message))
				{
					if (Seen.Count > 100)
					{
						Seen.Clear();
					}
					if (warning)
					{
						BetterTradingMod.LogWarning(message);
					}
					else
					{
						BetterTradingMod.LogError(message);
					}
				}
			}
			catch
			{
			}
		}
	}

	// Static hook entry points called from injected sites (tools/BundledModHooks).
	internal static class Hook
	{
		internal static void OnBuildItemRow(GameItem item, ref string right)
		{
			if (!StaticPort.Enabled) return;
			BetterTradingMod.EnrichItemRow(item, ref right);
		}
		internal static void OnPointerEnter(BargainButton inst, BargainType type, int percent)
		{
			if (!StaticPort.Enabled) return;
			BargainHUD.SetHover(inst, type, percent);
		}
		internal static void OnPointerExit(BargainButton inst)
		{
			if (!StaticPort.Enabled) return;
			BargainHUD.ClearHover(inst);
		}
		internal static void OnUpdateRepGainText(TMPro.TextMeshProUGUI repLine)
		{
			if (!StaticPort.Enabled) return;
			BargainHUD.CaptureRepLine(repLine);
		}
		internal static void OnTooltipUpdate()
		{
			if (!StaticPort.Enabled) return;
			try { BargainHUD.Render(); } catch (System.Exception ex) { LogOnce.Error("[抄价] 议价提示渲染异常: " + ex.Message); }
		}
		internal static void StatPrefix(bool barter = false)
		{
			if (!StaticPort.Enabled) return;
			DayStats.Enter(barter);
		}
		internal static void StatPostfix()
		{
			DayStats.Exit();
		}
		internal static void OnDayStart()
		{
			if (!StaticPort.Enabled) return;
			DayStats.OnDayStart();
		}
	}
}
