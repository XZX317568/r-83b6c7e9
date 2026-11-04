using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

static class HookWeaver
{
    // These are ordinary static calls, not Harmony registrations. Exact overloads are checked at generation time.
    record Hook(string Type, string Method, string Before = "", string After = "", string Finally = "", string? FirstType = null, int Count = 1,
        string? Gate = null, string IndependentBefore = "");
    static readonly Hook[] Hooks = {
        new("InspectionUIManager", "OnInspectItem", After: "ItemDetails.AppraisalTitlePatch.InspectPostfix(gameItem); ItemDetails.ResultPrefill.AfterInspect(gameItem);"),
        new("InspectionUIManager", "ResetUI", "ItemDetails.AppraisalTitlePatch.RestorePrefix();"),
        new("InspectionUIManager", "CloseUI", "ItemDetails.AppraisalTitlePatch.RestorePrefix();"),
        new("AppraisalHelper", "CreateAppraisalTooltip", After: "ItemDetails.DoubleClickInspect.AfterHintSource(builder, item);"),
        new("InspectableHelper", "CreateInspectableTooltip", After: "ItemDetails.DoubleClickInspect.AfterHintSource(builder, item);"),
        new("ItemMouseDoubleClickHandler", "DoubleClickAction", "if (!ItemDetails.DoubleClickInspect.NativeDoubleClickPrefix(newItem, mousePosition)) return;"),
        new("DialogUIManager", "UpdateDialogHistory", After: "ItemDetails.CustomerHistory.AfterDialogLine(text);"),
        new("MachineryHelper", "CreateMachineryTooltip", "ItemDetails.MachineBatteryInfo.BeforeMachineTooltip(builder, item);", Finally: "ItemDetails.MachineBatteryInfo.AfterMachineTooltip();"),
        new("RichTextBuilder", "Add", "if (!ItemDetails.TypeBadge.SuppressAdd(text) || !ItemDetails.MachineBatteryInfo.AddPrefix(text)) return this; ItemDetails.ProgressBarStyle.AddPrefix(ref text);", FirstType: "string"),
        new("RichTextBuilder", "AddLine", "if (!ItemDetails.TooltipPipeline.AddLinePrefix(ref text, ref color, ref italic, this) || !ItemDetails.MachineBatteryInfo.AddLinePrefix(this, text)) return this;"),
        new("RichTextBuilder", "AddEmptyLine", "if (!ItemDetails.TooltipPipeline.AddEmptyLinePrefix(heightPixels)) return this;"),
        new("RichTextBuilder", "AddProgressBar", "ItemDetails.ProgressBarStyle.BeforeBar(ratio, length, backgroundColor, addFullLength);", Finally: "ItemDetails.ProgressBarStyle.AfterBar();"),
        new("RichTextBuilder", "Build", After: "ItemDetails.ManufacturerInline.AfterBuild(this, ref portResult);"),
        new("GameItemElement", "GetTooltipBasic", "ItemDetails.TooltipPipeline.BasicPrefix(this);", Finally: "ItemDetails.TooltipPipeline.BasicFinalizer(null);"),
        new("GameItemElement", "Destroy", "if (!ItemDetails.ProbeDestroyGuard.Prefix(this)) return;"),
        new("GameItemElement", "ValidateSelect", After: "ItemDetails.ItemNameLabel.AfterValidateSelect(this);"),
        new("GameItem", "DisplayManufacturer", After: "ItemDetails.ManufacturerInline.AfterDisplay(builder, manufacturer);"),
        new("RichTextElement", "SetRichText", After: "ItemDetails.ManufacturerInline.AfterSetRichText(this, richText);"),
        new("ItemContextHandler", "UpdateConditions", After: "ItemDetails.ContextMenuScan.AfterUpdateConditions(this);"),
        new("ItemContextHandler", "UpdateSelectButtonColor", After: "ItemDetails.ContextMenuScan.AfterUpdateSelectButtonColor(this, selectedButton);"),
        new("ItemContextHandler", "EqualizeButtonWidths", After: "ItemDetails.ContextMenuScan.AfterEqualizeButtonWidths();"),
        new("ItemContextHandler", "TriggerButton", "if (!ItemDetails.ContextMenuScan.BeforeTriggerButton(this, button)) return;",
            IndependentBefore: "if (SmartInventoryArrange.StaticPort.Enabled && !SmartInventoryArrange.ContextTriggerPatch.Prefix(this, button)) return;"),
        // Sort menu is built once but opened many times: inject on each real open so a
        // disabled/re-enabled mod attaches again without a scene reload.
        new("ItemContextHandler", "TryOpenSortMenu", After: "SmartInventoryArrange.ContextInitPatch.Postfix(this, portResult);", Gate: "SmartInventoryArrange.StaticPort.Enabled"),
        new("ItemContextHandler", "OnEventReset", After: "SmartInventoryArrange.ContextResetPatch.Postfix();", Gate: "SmartInventoryArrange.StaticPort.Enabled"),
        new("EmporiumEntry", "Start", After: "ItemDetails.WaterWarmupPatch.AfterStart();"),
        new("ModConfigWindow", "Open", "ItemDetails.ModSettings.RefreshSections(); ItemDetails.ModSettings.LocalizeChoices();", After: "ProbablyStolen.Port.OfflineModMenu.AdaptSettings(portResult);",
            IndependentBefore: "SmartInventoryArrange.StaticPort.RefreshConfig();"),
        new("ModConfig", "Save", "ItemDetails.ModSettings.RestoreChoices(this);"),
        new("LabelerHelper", "HandleLine", "ItemDetails.LabelImpact.Enter(itemFeature);", Finally: "ItemDetails.LabelImpact.Exit();"),
        new("OverlayHandler", "ShowTooltip", After: "ItemDetails.TypeBadge.AfterShow(this); ItemDetails.ContentsGrid.AfterShow(this, richText);", Count: 2),
        new("OverlayHandler", "HideTooltip", After: "ItemDetails.TypeBadge.AfterHide(); ItemDetails.ContentsGrid.AfterHide();")
    };

    internal static void Apply(string root)
    {
        var inventory = new List<object>();
        foreach (var group in Hooks.GroupBy(h => h.Type))
        {
            string path = Path.Combine(root, "Assets", "Scripts", "Assembly-CSharp", group.Key + ".cs");
            var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(path));
            var syntax = tree.GetRoot();
            var replacements = new Dictionary<MethodDeclarationSyntax, MethodDeclarationSyntax>();
            foreach (var hook in group)
            {
                var methods = syntax.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m =>
                    m.Identifier.Text == hook.Method &&
                    m.Ancestors().OfType<TypeDeclarationSyntax>().First().Identifier.Text == hook.Type &&
                    (hook.FirstType == null || m.ParameterList.Parameters.FirstOrDefault()?.Type?.ToString() == hook.FirstType)).ToArray();
                if (methods.Length != hook.Count) throw new Exception($"Hook contract changed: {hook.Type}.{hook.Method}, found {methods.Length}, require {hook.Count}");
                foreach (var method in methods)
                {
                    inventory.Add(new { type = hook.Type, signature = method.Identifier.Text + method.ParameterList.ToString(), before = hook.Before, after = hook.After, finalizer = hook.Finally });
                    // The tool owns the wrapper; the original game body remains editable and is preserved.
                    var originalBody = method.Body!.Statements.OfType<LocalFunctionStatementSyntax>()
                        .SingleOrDefault(f => f.Identifier.Text == "PortOriginal")?.Body ?? method.Body;
                    bool isVoid = method.ReturnType.ToString() == "void";
                    string pre = hook.Before.Length > 0 ? "if (portActive) {" + hook.Before + "}" : "";
                    string post = hook.After.Length > 0 ? "if (portActive) {" + hook.After + "}" : "";
                    string call = (isVoid ? "PortOriginal();" : "var portResult = PortOriginal();") + post + (isVoid ? "" : "return portResult;");
                    if (hook.Finally.Length > 0)
                        call = "try {" + call + "} finally { if (portActive) {" + hook.Finally + "} }";
                    // Configuration stays localizable/serializable even with all gameplay features disabled.
                    string active = hook.Gate ?? (hook.Type is "ModConfigWindow" or "ModConfig" ? "ItemDetails.StaticPort.Mod != null" : "ItemDetails.StaticPort.HooksReady");
                    string body = "{ bool portActive = " + active + ";" + hook.IndependentBefore + pre + call +
                                  method.ReturnType + " PortOriginal() " + originalBody.ToFullString() + "}";
                    var wrapped = method.WithBody((BlockSyntax)SyntaxFactory.ParseStatement(body))
                        .NormalizeWhitespace().WithLeadingTrivia(method.GetLeadingTrivia()).WithTrailingTrivia(method.GetTrailingTrivia());
                    replacements.Add(method, wrapped);
                }
            }
            if (replacements.Count > 0)
                File.WriteAllText(path, syntax.ReplaceNodes(replacements.Keys, (old, _) => replacements[old]).ToFullString());
        }
        File.WriteAllText(Path.Combine(root, "Logs", "item-details-production-hooks.json"),
            System.Text.Json.JsonSerializer.Serialize(inventory, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Verified {inventory.Count} explicit production hook contracts.");
    }

    internal static void VerifyOriginals(string root, string reference)
    {
        var checkedMethods = new List<string>();
        foreach (var group in Hooks.GroupBy(h => h.Type))
        {
            string relative = "Assets/Scripts/Assembly-CSharp/" + group.Key + ".cs";
            var command = new System.Diagnostics.ProcessStartInfo("git") {
                WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true,
                UseShellExecute = false, CreateNoWindow = true
            };
            command.ArgumentList.Add("show");
            command.ArgumentList.Add(reference + ":" + relative);
            using var process = System.Diagnostics.Process.Start(command)!;
            string original = process.StandardOutput.ReadToEnd();
            string error = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0) throw new Exception(error);
            var before = CSharpSyntaxTree.ParseText(original).GetRoot();
            var after = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, relative))).GetRoot();
            foreach (var hook in group)
            {
                var originals = before.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m =>
                    m.Identifier.Text == hook.Method &&
                    (hook.FirstType == null || m.ParameterList.Parameters.FirstOrDefault()?.Type?.ToString() == hook.FirstType)).ToArray();
                if (originals.Length != hook.Count) throw new Exception("Original contract count changed: " + hook.Type + "." + hook.Method);
                foreach (var method in originals)
                {
                    var candidates = after.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m =>
                        m.Identifier.Text == method.Identifier.Text && SyntaxFactory.AreEquivalent(m.ParameterList, method.ParameterList)).ToArray();
                    if (candidates.Length != 1)
                        throw new Exception("Cannot match original signature: " + group.Key + "." + method.Identifier + method.ParameterList);
                    var candidate = candidates[0];
                    var preserved = candidate.Body!.Statements.OfType<LocalFunctionStatementSyntax>()
                        .Single(f => f.Identifier.Text == "PortOriginal").Body;
                    if (!SyntaxFactory.AreEquivalent(method.Body, preserved))
                        throw new Exception("Original body changed: " + group.Key + "." + method.Identifier + method.ParameterList);
                    checkedMethods.Add(group.Key + "." + method.Identifier + method.ParameterList);
                }
            }
        }
        File.WriteAllText(Path.Combine(root, "Logs", "item-details-original-bodies.json"),
            System.Text.Json.JsonSerializer.Serialize(new { reference, methods = checkedMethods },
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"All {checkedMethods.Count} original production bodies are syntax-equivalent to {reference}.");
    }
}
