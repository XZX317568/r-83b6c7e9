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

    /// <summary>
    /// Verifies that PortOriginal local functions preserve the Rev16 decompiled original bodies.
    /// Compares against decompiled-new (not git HEAD) since Rev16 migration changed the originals.
    /// </summary>
    internal static void VerifyOriginalsRev16(string root, string decompiledNewRoot)
    {
        var checkedMethods = new List<string>();
        foreach (var group in Hooks.GroupBy(h => h.Type))
        {
            string relative = "Assets/Scripts/Assembly-CSharp/" + group.Key + ".cs";
            string decompiledPath = Path.Combine(decompiledNewRoot, group.Key + ".cs");
            if (!File.Exists(decompiledPath))
                throw new Exception("Rev16 decompiled source missing: " + decompiledPath);
            var before = CSharpSyntaxTree.ParseText(File.ReadAllText(decompiledPath)).GetRoot();
            var after = CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root, relative))).GetRoot();
            foreach (var hook in group)
            {
                var originals = before.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m =>
                    m.Identifier.Text == hook.Method &&
                    (hook.FirstType == null || m.ParameterList.Parameters.FirstOrDefault()?.Type?.ToString() == hook.FirstType)).ToArray();
                if (originals.Length != hook.Count) throw new Exception("Rev16 contract count changed: " + hook.Type + "." + hook.Method);
                foreach (var method in originals)
                {
                    var candidates = after.DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m =>
                        m.Identifier.Text == method.Identifier.Text && SyntaxFactory.AreEquivalent(m.ParameterList, method.ParameterList)).ToArray();
                    if (candidates.Length != 1)
                        throw new Exception("Cannot match Rev16 signature: " + group.Key + "." + method.Identifier + method.ParameterList);
                    var candidate = candidates[0];
                    // PortOriginal may be nested in try/finally (bundled-mod hooks), search recursively
                    var preserved = candidate.Body!.DescendantNodes().OfType<LocalFunctionStatementSyntax>()
                        .SingleOrDefault(f => f.Identifier.Text == "PortOriginal")?.Body;
                    if (preserved == null)
                        throw new Exception("No PortOriginal found: " + group.Key + "." + method.Identifier + method.ParameterList);
                    // Real syntax equivalence: normalize ALL variable names positionally, then use AreEquivalent.
                    // This permits legitimate decompiler variable numbering differences while catching any real code changes.
                    if (preserved == null || method.Body == null)
                        throw new Exception("Rev16 body missing: " + group.Key + "." + method.Identifier + method.ParameterList);
                    var normalizedBefore = PositionalNormalizer.Normalize(method.Body);
                    var normalizedPreserved = PositionalNormalizer.Normalize(preserved);
                    // NormalizeWhitespace then ToFullString removes all formatting differences
                    var beforeStr = normalizedBefore.NormalizeWhitespace().ToFullString();
                    var preservedStr = normalizedPreserved.NormalizeWhitespace().ToFullString();
                    if (beforeStr != preservedStr)
                    {
                        // String-level diff (no Roslyn equivalence false-negatives)
                        var diff = FindFirstStringDifference(beforeStr, preservedStr);
                        Console.Error.WriteLine("--- Rev16 mismatch: " + group.Key + "." + method.Identifier + method.ParameterList + " ---");
                        Console.Error.WriteLine(diff);
                        throw new Exception("Rev16 original body changed: " + group.Key + "." + method.Identifier + method.ParameterList);
                    }
                    checkedMethods.Add(group.Key + "." + method.Identifier + method.ParameterList);
                }
            }
        }
        File.WriteAllText(Path.Combine(root, "Logs", "item-details-original-bodies-rev16.json"),
            System.Text.Json.JsonSerializer.Serialize(new { reference = decompiledNewRoot, methods = checkedMethods },
                new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"All {checkedMethods.Count} Rev16 original bodies are syntax-equivalent to {decompiledNewRoot}.");
    }

    /// <summary>
    /// Finds first string difference between two normalized syntax strings.
    /// </summary>
    private static string FindFirstStringDifference(string left, string right)
    {
        int minLen = Math.Min(left.Length, right.Length);
        for (int i = 0; i < minLen; i++)
        {
            if (left[i] != right[i])
            {
                int start = Math.Max(0, i - 50);
                int end = Math.Min(Math.Max(left.Length, right.Length), i + 100);
                return $"First diff at char {i}:\n  left[{i}]:  '{left[i]}' ({(int)left[i]})\n  right[{i}]: '{right[i]}' ({(int)right[i]})\n  left context:  {Truncate(left.Substring(start, end - start), 150)}\n  right context: {Truncate(right.Substring(start, end - start), 150)}";
            }
        }
        if (left.Length != right.Length)
            return $"Length differs: left={left.Length} right={right.Length} at char {minLen}\n  left tail:  {Truncate(left.Substring(Math.Max(0, minLen - 50)), 100)}\n  right tail: {Truncate(right.Substring(Math.Max(0, minLen - 50)), 100)}";
        return "Strings are identical (bug?)";
    }

    private static string Truncate(string s, int max)
    {
        if (s.Length <= max) return s;
        return s.Substring(0, max - 3) + "...";
    }

    /// <summary>
    /// Normalizes all variable names positionally (v0, v1, ...) so SyntaxFactory.AreEquivalent
    /// can compare method bodies despite decompiler variable numbering differences.
    /// This is stricter than name-based normalization: it catches ANY code change.
    /// Lambda scopes are tracked separately so lambda params don't collide with outer vars.
    /// Anonymous methods (delegate keyword) are converted to lambda syntax for equivalence.
    /// </summary>
    internal class PositionalNormalizer : CSharpSyntaxRewriter
    {
        private int _counter;
        private readonly System.Collections.Generic.Dictionary<string, System.Collections.Generic.Stack<string>> _scopes = new();
        private readonly System.Collections.Generic.Stack<System.Collections.Generic.HashSet<string>> _scopeVars = new();

        public static SyntaxNode Normalize(SyntaxNode node)
        {
            return new PositionalNormalizer().Visit(node);
        }

        private void PushScope()
        {
            _scopeVars.Push(new System.Collections.Generic.HashSet<string>());
        }

        private void PopScope()
        {
            if (_scopeVars.Count > 0)
            {
                var varsInScope = _scopeVars.Pop();
                foreach (var name in varsInScope)
                {
                    if (_scopes.TryGetValue(name, out var stack))
                    {
                        stack.Pop();
                        if (stack.Count == 0)
                            _scopes.Remove(name);
                    }
                }
            }
        }

        private string GetOrAssignName(string originalName)
        {
            if (!_scopes.TryGetValue(originalName, out var stack))
            {
                stack = new System.Collections.Generic.Stack<string>();
                _scopes[originalName] = stack;
            }
            // Global unique counter: each NEW declaration gets unique v0, v1, v2...
            var normalized = "v" + _counter++;
            stack.Push(normalized);
            _scopeVars.Peek().Add(originalName);
            return normalized;
        }

        private string? LookupName(string originalName)
        {
            if (_scopes.TryGetValue(originalName, out var stack) && stack.Count > 0)
                return stack.Peek();
            return null;
        }

        public override SyntaxNode? VisitVariableDeclarator(VariableDeclaratorSyntax node)
        {
            // Visit initializer FIRST so it sees outer scope before declaring this variable
            var initializer = node.Initializer != null ? (EqualsValueClauseSyntax)Visit(node.Initializer)! : null;
            var normalized = GetOrAssignName(node.Identifier.Text);
            return node.WithIdentifier(SyntaxFactory.Identifier(normalized)).WithInitializer(initializer);
        }

        public override SyntaxNode? VisitForEachStatement(ForEachStatementSyntax node)
        {
            // Visit expression first (outer scope), then declare iteration variable, then visit body (inner scope)
            var expression = (ExpressionSyntax)Visit(node.Expression)!;
            var type = (TypeSyntax)Visit(node.Type)!;
            PushScope();
            var normalized = GetOrAssignName(node.Identifier.Text);
            var statement = (StatementSyntax)Visit(node.Statement)!;
            PopScope();
            return node.WithExpression(expression).WithType(type).WithIdentifier(SyntaxFactory.Identifier(normalized)).WithStatement(statement);
        }

        public override SyntaxNode? VisitParameter(ParameterSyntax node)
        {
            // Parameters are in the enclosing lambda/delegate scope (already pushed by caller)
            var normalized = GetOrAssignName(node.Identifier.Text);
            return node.WithIdentifier(SyntaxFactory.Identifier(normalized));
        }

        public override SyntaxNode? VisitSingleVariableDesignation(SingleVariableDesignationSyntax node)
        {
            var normalized = GetOrAssignName(node.Identifier.Text);
            return node.WithIdentifier(SyntaxFactory.Identifier(normalized));
        }

        public override SyntaxNode? VisitAnonymousMethodExpression(AnonymousMethodExpressionSyntax node)
        {
            // Convert `delegate(params) { body }` to `(params) => body` for equivalence with lambdas
            PushScope();
            var parameters = node.ParameterList?.Parameters.ToList() ?? new List<ParameterSyntax>();
            var newParams = parameters.Select(p => (ParameterSyntax)Visit(p)!).ToList();
            var body = (BlockSyntax)Visit(node.Block)!;
            PopScope();
            var lambda = SyntaxFactory.ParenthesizedLambdaExpression(
                SyntaxFactory.ParameterList(SyntaxFactory.SeparatedList(newParams)),
                body
            );
            return lambda;
        }

        public override SyntaxNode? VisitCastExpression(CastExpressionSyntax node)
        {
            var expression = (ExpressionSyntax)Visit(node.Expression)!;
            // Ensure lambda inside cast is always parenthesized: (Type)((lambda))
            if (expression is ParenthesizedLambdaExpressionSyntax lambda && !(expression.Parent is ParenthesizedExpressionSyntax))
            {
                expression = SyntaxFactory.ParenthesizedExpression(lambda);
            }
            else if (expression is AnonymousMethodExpressionSyntax anonymousMethod)
            {
                // delegate in cast: convert and wrap
                PushScope();
                var parameters = anonymousMethod.ParameterList?.Parameters.ToList() ?? new List<ParameterSyntax>();
                var newParams = parameters.Select(p => (ParameterSyntax)Visit(p)!).ToList();
                var body = (BlockSyntax)Visit(anonymousMethod.Block)!;
                PopScope();
                var convertedLambda = SyntaxFactory.ParenthesizedLambdaExpression(
                    SyntaxFactory.ParameterList(SyntaxFactory.SeparatedList(newParams)),
                    body
                );
                expression = SyntaxFactory.ParenthesizedExpression(convertedLambda);
            }
            return node.WithExpression(expression);
        }

        public override SyntaxNode? VisitParenthesizedLambdaExpression(ParenthesizedLambdaExpressionSyntax node)
        {
            PushScope();
            var result = base.VisitParenthesizedLambdaExpression(node);
            PopScope();
            return result;
        }

        public override SyntaxNode? VisitSimpleLambdaExpression(SimpleLambdaExpressionSyntax node)
        {
            PushScope();
            var result = base.VisitSimpleLambdaExpression(node);
            PopScope();
            return result;
        }

        public override SyntaxNode? VisitForStatement(ForStatementSyntax node)
        {
            // For loop variable scope: initializers/condition/increment in outer scope, body in inner scope
            var initializers = node.Initializers.Select(i => (ExpressionSyntax)Visit(i)!).ToList();
            var declaration = node.Declaration != null ? (VariableDeclarationSyntax)Visit(node.Declaration)! : null;
            var condition = node.Condition != null ? (ExpressionSyntax)Visit(node.Condition)! : null;
            var incrementors = node.Incrementors.Select(i => (ExpressionSyntax)Visit(i)!).ToList();
            PushScope();
            var statement = (StatementSyntax)Visit(node.Statement)!;
            PopScope();
            return node
                .WithInitializers(SyntaxFactory.SeparatedList(initializers))
                .WithDeclaration(declaration)
                .WithCondition(condition)
                .WithIncrementors(SyntaxFactory.SeparatedList(incrementors))
                .WithStatement(statement);
        }

        public override SyntaxNode? VisitBlock(BlockSyntax node)
        {
            PushScope();
            var result = base.VisitBlock(node);
            PopScope();
            return result;
        }

        public override SyntaxNode? VisitIdentifierName(IdentifierNameSyntax node)
        {
            var name = node.Identifier.Text;
            var normalized = LookupName(name);
            if (normalized != null)
                return node.WithIdentifier(SyntaxFactory.Identifier(normalized));
            return base.VisitIdentifierName(node);
        }
    }
}
