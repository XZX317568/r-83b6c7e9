// tools/BundledModHooks — idempotent injection of static bundled-mod calls into decompiled/migrated
// game source. Usage: BundledModHooks <sourceRoot> [--verify]
// Contract kinds:
//   P prefix  : insert a call line right after the opening brace of the target method.
//   S postfix : insert a call line right before the final closing brace (methods without early returns).
//   W wrap    : insert prefix, then wrap the remaining body in try { ... } finally { postfix },
//               so the postfix runs on every exit path (faithful Harmony-postfix port).
// Re-running skips sites that already carry the "// [BUNDLED-MOD-HOOK]" marker.
using System;
using System.IO;
using System.Collections.Generic;

internal static class Program
{
    private enum Kind { Prefix, Suffix, Wrap }

    private sealed class Contract
    {
        internal string Mod, File, Signature, Insert, PostInsert;
        internal Kind Kind;
    }

    private static Contract P(string mod, string file, string sig, string insert) =>
        new Contract { Mod = mod, File = file, Signature = sig, Insert = insert, Kind = Kind.Prefix };
    private static Contract S(string mod, string file, string sig, string insert) =>
        new Contract { Mod = mod, File = file, Signature = sig, Insert = insert, Kind = Kind.Suffix };
    private static Contract W(string mod, string file, string sig, string prefix, string postfix) =>
        new Contract { Mod = mod, File = file, Signature = sig, Insert = prefix, PostInsert = postfix, Kind = Kind.Wrap };

    private const string Mark = " // [BUNDLED-MOD-HOOK]";

    private static readonly Contract[] Contracts =
    {
        // ---- LowerDialogue (对话框下移) ----
        S("LowerDialogue","DialogUIManager.cs","public void SetNormalMode()",
          "ProbablyStolen.Port.BundledMods.LowerDialogue.Port.OnSetMode(this, defaultModeY, defaultModeYName);"),
        S("LowerDialogue","DialogUIManager.cs","public void SetShootingMode()",
          "ProbablyStolen.Port.BundledMods.LowerDialogue.Port.OnSetShootingMode(this, shootingModeY, shootingModeYName);"),

        // ---- ReputationPop (声望增加显示): prefix/postfix paired via try/finally ----
        W("ReputationPop","StoreReputation.cs","public static void OnItemTraded(string factionId, int value, int originalValue, StoreClient storeClient, bool isPlayerSold, GameItem gameItem)",
          "ProbablyStolen.Port.BundledMods.ReputationPop.Hook.OnItemTradedPrefix(factionId, out var __port_rep_before);",
          "ProbablyStolen.Port.BundledMods.ReputationPop.Hook.OnItemTradedPostfix(factionId, __port_rep_before);"),

        // ---- TradeDisplay (交易显示增强) ----
        P("TradeDisplay","NegociationUIManager.cs","private void BuildItemRow(GameItem item, string refusal, string right)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.OnBuildItemRow(item, ref right);"),
        S("TradeDisplay","BargainButton.cs","public void OnPointerEnter(PointerEventData eventData)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.OnPointerEnter(this, bargainType, percent);"),
        S("TradeDisplay","BargainButton.cs","public void OnPointerExit(PointerEventData eventData)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.OnPointerExit(this);"),
        S("TradeDisplay","BargainUIManager.cs","private void UpdateRepGainText()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.OnUpdateRepGainText(repLine);"),
        S("TradeDisplay","TooltipManager.cs","private void Update()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.OnTooltipUpdate();"),
        // DayStats Enter/Exit pairs: methods with early returns are wrapped so Exit always runs.
        W("TradeDisplay","PlayerStore.cs","public void SellItemFromTable()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        P("TradeDisplay","PlayerStore.cs","public void BuyItemFromTable()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();"),
        S("TradeDisplay","PlayerStore.cs","public void BuyItemFromTable()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        P("TradeDisplay","PlayerStore.cs","public void AcceptBarter()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix(barter: true);"),
        S("TradeDisplay","PlayerStore.cs","public void AcceptBarter()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        P("TradeDisplay","PlayerStore.cs","public void BuyItem(GameItem item)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();"),
        S("TradeDisplay","PlayerStore.cs","public void BuyItem(GameItem item)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        P("TradeDisplay","PlayerStore.cs","public void SellItem(GameItem item)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();"),
        S("TradeDisplay","PlayerStore.cs","public void SellItem(GameItem item)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        W("TradeDisplay","NegociationUIManager.cs","public void OnOfferAcceptClick()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        P("TradeDisplay","NegociationUIManager.cs","public void BuyMultipleItem(List<GameItem> items)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();"),
        S("TradeDisplay","NegociationUIManager.cs","public void BuyMultipleItem(List<GameItem> items)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        W("TradeDisplay","NegociationUIManager.cs","public void SellMultiple(List<GameItem> items, bool ignoreBudget = false)",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        W("TradeDisplay","NegociationUIManager.cs","public void OnWholesaleClick()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        W("TradeDisplay","NegociationUIManager.cs","public void OnConfirmPanelYes()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        P("TradeDisplay","ConfirmPanelUIManager.cs","public void OnYesClick()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPrefix();"),
        S("TradeDisplay","ConfirmPanelUIManager.cs","public void OnYesClick()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.StatPostfix();"),
        S("TradeDisplay","StoreEventManager.cs","public void OnDayStart()",
          "ProbablyStolen.Port.BundledMods.TradeDisplay.Hook.OnDayStart();"),

        // ---- ShowItemNames (物品名称常显) ----
        W("ShowItemNames","GameItemElement.cs","public void ValidateSelect(bool updateBackground = true)",
          null,
          "ProbablyStolen.Port.BundledMods.ShowItemNames.Hook.OnValidateSelect(this);"),
        W("ShowItemNames","GeneralHelper.cs","public static void SetCustomName(GameItem item, string customName)",
          null,
          "ProbablyStolen.Port.BundledMods.ShowItemNames.Hook.OnSetCustomName(item);"),
        S("ShowItemNames","GeneralHelper.cs","public static void RemoveCustomName(GameItem item)",
          "ProbablyStolen.Port.BundledMods.ShowItemNames.Hook.OnRemoveCustomName(item);"),
        P("ShowItemNames","StoreUIManager.cs","public bool ResolveEscape()",
          "if (ProbablyStolen.Port.BundledMods.ShowItemNames.Hook.OnResolveEscape()) return true;"),
        S("ShowItemNames","LabelerBlueUIManager.cs","public void OpenUI(GameItem gameItem)",
          "ProbablyStolen.Port.BundledMods.ShowItemNames.Hook.OnPrinterOpen(gameItem, this);"),
        S("ShowItemNames","LabelerBlueUIManager.cs","public void CloseUI()",
          "ProbablyStolen.Port.BundledMods.ShowItemNames.Hook.OnPrinterClose();"),

        // ---- BargainPanelLeft (议价面板移动到左侧) ----
        S("BargainPanelLeft","BargainUIManager.cs","private void DockToTablet()",
          "ProbablyStolen.Port.BundledMods.BargainPanelLeft.Hook.OnDockToTablet(this);"),
        S("BargainPanelLeft","BargainUIManager.cs","public void OpenUI()",
          "ProbablyStolen.Port.BundledMods.BargainPanelLeft.Hook.OnOpenUI(this);"),
        S("BargainPanelLeft","BargainUIManager.cs","public void CloseUI()",
          "ProbablyStolen.Port.BundledMods.BargainPanelLeft.Hook.OnCloseUI(this);"),
        S("BargainPanelLeft","NegociationUIManager.cs","private void RefreshBargainControl()",
          "ProbablyStolen.Port.BundledMods.BargainPanelLeft.Hook.OnRefreshBargainControl(this);"),
    };

    private static int Main(string[] args)
    {
        if (args.Length < 1) { Console.Error.WriteLine("usage: BundledModHooks <sourceRoot> [--verify]"); return 2; }
        string root = args[0];
        bool verify = args.Length > 1 && args[1] == "--verify";
        int applied = 0, missing = 0, already = 0;
        var byFile = new Dictionary<string, List<Contract>>(StringComparer.OrdinalIgnoreCase);
        foreach (var c in Contracts)
        {
            if (!byFile.TryGetValue(c.File, out var l)) byFile[c.File] = l = new List<Contract>();
            l.Add(c);
        }
        foreach (var kv in byFile)
        {
            string path = Path.Combine(root, kv.Key);
            if (!File.Exists(path)) { Console.WriteLine("MISS file " + kv.Key); missing += kv.Value.Count; continue; }
            string text = File.ReadAllText(path);
            bool dirty = false;
            foreach (var c in kv.Value)
            {
                string needle = (c.Insert ?? c.PostInsert).Trim();
                int si = text.IndexOf(c.Signature, StringComparison.Ordinal);
                if (si < 0) { Console.WriteLine("MISS signature " + c.Signature + " in " + kv.Key); missing++; continue; }
                int brace = text.IndexOf('{', si);
                if (brace < 0) { Console.WriteLine("MISS brace " + c.Signature); missing++; continue; }
                int depth = 0, end = -1;
                for (int j = brace; j < text.Length; j++)
                {
                    if (text[j] == '{') depth++;
                    else if (text[j] == '}') { depth--; if (depth == 0) { end = j; break; } }
                }
                if (end < 0) { Console.WriteLine("MISS endbrace " + c.Signature); missing++; continue; }
                if (text.Substring(brace, end - brace).Contains(needle)) { already++; continue; }
                if (verify) { Console.WriteLine("MISS hook " + c.Mod + " " + c.File + " :: " + c.Signature); missing++; continue; }

                switch (c.Kind)
                {
                    case Kind.Prefix:
                        text = text.Substring(0, brace + 1) + "\n\t\t" + c.Insert + Mark + text.Substring(brace + 1);
                        break;
                    case Kind.Suffix:
                        text = text.Substring(0, end) + "\t\t" + c.Insert + Mark + "\n" + text.Substring(end);
                        break;
                    case Kind.Wrap:
                        var sb = new System.Text.StringBuilder();
                        sb.Append("\n");
                        if (c.Insert != null) sb.Append("\t\t").Append(c.Insert).Append(Mark).Append("\n");
                        sb.Append("\t\ttry").Append(Mark).Append("\n\t\t{");
                        string head = text.Substring(0, brace + 1) + sb;
                        string body = text.Substring(brace + 1, end - brace - 1);
                        string tail = "\n\t\t}\n\t\tfinally\n\t\t{\n\t\t\t" + (c.PostInsert ?? "") + Mark + "\n\t\t}" + text.Substring(end);
                        text = head + body + tail;
                        break;
                }
                applied++; dirty = true;
            }
            if (dirty) File.WriteAllText(path, text);
        }
        Console.WriteLine($"applied={applied} already={already} missing={missing}");
        return missing > 0 ? 1 : 0;
    }
}
