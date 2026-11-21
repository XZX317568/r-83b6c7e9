# BundledModHooks — static call-injection contract

`ios-port/tools/BundledModHooks` is an idempotent .NET tool that injects real
static calls into the migrated game source for the five statically-ported
bundled mods. Run after Singer's source migration, before Unity compile:

    dotnet run --project ios-port/tools/BundledModHooks -- <Assembly-CSharp source root>

    dotnet run --project ios-port/tools/BundledModHooks -- <source root> --verify   # CI gate: exits 1 if any site missing

Every injected line ends with `// [BUNDLED-MOD-HOOK]`; re-running skips
already-injected sites. Verified on `work/update-v100/decompiled-proj`
(Rev16 Assembly-CSharp decompiled): applied=36, verify missing=0.

## Hook kinds

- **P prefix** — call line right after `{` of the target method.
- **S postfix** — call line right before the final `}` (methods without early
  returns, matching the original Harmony postfix intent).
- **W wrap** — prefix line, then `try { original-body } finally { postfix }`.
  Used where the original Harmony postfix must run on every exit path and the
  method has early `return`s. Verified: no `return` sits after `finally` in any
  wrapped method in the decompiled tree.

## Contract table (36 sites)

| Mod | File | Method | Kind | Call |
|---|---|---|---|---|
| LowerDialogue | DialogUIManager.cs | `SetNormalMode()` | S | `Port.OnSetMode(this, defaultModeY, defaultModeYName)` |
| LowerDialogue | DialogUIManager.cs | `SetShootingMode()` | S | `Port.OnSetShootingMode(this, shootingModeY, shootingModeYName)` |
| ReputationPop | StoreReputation.cs | `OnItemTraded(...)` | W | prefix `Hook.OnItemTradedPrefix(factionId, out var __port_rep_before)` / finally `Hook.OnItemTradedPostfix(factionId, __port_rep_before)` |
| TradeDisplay | NegociationUIManager.cs | `BuildItemRow(item, refusal, right)` | P | `Hook.OnBuildItemRow(item, ref right)` |
| TradeDisplay | BargainButton.cs | `OnPointerEnter(eventData)` | S | `Hook.OnPointerEnter(this, bargainType, percent)` |
| TradeDisplay | BargainButton.cs | `OnPointerExit(eventData)` | S | `Hook.OnPointerExit(this)` |
| TradeDisplay | BargainUIManager.cs | `UpdateRepGainText()` | S | `Hook.OnUpdateRepGainText(repLine)` |
| TradeDisplay | TooltipManager.cs | `Update()` | S | `Hook.OnTooltipUpdate()` |
| TradeDisplay | PlayerStore.cs | `BuyItemFromTable` / `SellItemFromTable` / `AcceptBarter` / `BuyItem` / `SellItem` | S or W | `Hook.StatPrefix()` … `Hook.StatPostfix()` (SellItemFromTable uses W: early return) |
| TradeDisplay | NegociationUIManager.cs | `OnOfferAcceptClick` / `BuyMultipleItem` / `SellMultiple` / `OnWholesaleClick` / `OnConfirmPanelYes` | W or S pair | same StatPrefix/StatPostfix (OnOfferAcceptClick, SellMultiple, OnWholesaleClick, OnConfirmPanelYes use W) |
| TradeDisplay | ConfirmPanelUIManager.cs | `OnYesClick()` | P+S | StatPrefix/StatPostfix |
| TradeDisplay | StoreEventManager.cs | `OnDayStart()` | S | `Hook.OnDayStart()` |
| ShowItemNames | GameItemElement.cs | `ValidateSelect(...)` | W | finally `Hook.OnValidateSelect(this)` (method has early `return` on validateLock) |
| ShowItemNames | GeneralHelper.cs | `SetCustomName` / `RemoveCustomName` | W / S | `Hook.OnSetCustomName(item)` / `Hook.OnRemoveCustomName(item)` |
| ShowItemNames | StoreUIManager.cs | `ResolveEscape()` | P | `if (Hook.OnResolveEscape()) return true;` |
| ShowItemNames | LabelerBlueUIManager.cs | `OpenUI(gameItem)` / `CloseUI()` | S | `Hook.OnPrinterOpen(gameItem, this)` / `Hook.OnPrinterClose()` |
| BargainPanelLeft | BargainUIManager.cs | `DockToTablet()` / `OpenUI()` / `CloseUI()` | S | `Hook.OnDockToTablet(this)` / `OnOpenUI` / `OnCloseUI` |
| BargainPanelLeft | NegociationUIManager.cs | `RefreshBargainControl()` | S | `Hook.OnRefreshBargainControl(this)` |

## Toggle semantics

- All five register via `ModLoader.RegisterBundledMod` (Rev16: `Mods` getter
  returns a copy — `Mods.Add` would silently no-op).
- Enable state persisted through `ModLoader.EnabledMods` + `modOrder` ES3;
  new entries default OFF (`SetEnabled(EnabledMods.Contains(Id))`).
- Disabling restores real state: BargainPanelLeft restores the first captured
  baseline (`PanelMirror.Restore`), ShowItemNames destroys overlays and closes
  its settings/style windows, LowerDialogue restores bubble Y positions.
- `PanelMirror.Apply` is idempotent per manager instance — repeated
  `DockToTablet` calls never double-flip the baseline or overwrite the
  first-captured restore snapshot.
