using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Xml.Linq;
using ES3Internal;
using ES3Types;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

// Derive preservation from the production serializers, not a blanket assembly
// preserve. The generated inventory is checked on each build so new save fields
// cannot silently outgrow an old IL2CPP configuration.
public static class IOSSaveAot
{
    private const string LinkPath = "Assets/iOSPort/link.xml";
    private const string CodePath = "Assets/iOSPort/Scripts/SaveAotHints.cs";
    private static readonly Type[] Roots = {
        typeof(PlayerStore), typeof(StoreStation), typeof(SavePreviewData),
        typeof(List<SaveHistoryEntry>), typeof(List<int>), typeof(List<string>)
    };

    private sealed class Inventory
    {
        public readonly Dictionary<Type, SortedSet<string>> Fields = new Dictionary<Type, SortedSet<string>>();
        public readonly Dictionary<Type, SortedSet<string>> Properties = new Dictionary<Type, SortedSet<string>>();
        public readonly Dictionary<Type, SortedSet<string>> Methods = new Dictionary<Type, SortedSet<string>>();
        public readonly HashSet<Type> Types = new HashSet<Type>();
        public readonly HashSet<Type> Collections = new HashSet<Type>();
        public readonly HashSet<Type> Serializers = new HashSet<Type>();
        public readonly HashSet<Type> Visited = new HashSet<Type>();
        public readonly HashSet<Type> JsonVisited = new HashSet<Type>();
        public readonly Type[] GameTypes = typeof(PlayerStore).Assembly.GetTypes();

        public void Es3(Type type)
        {
            if (!Visited.Add(type)) return;
            var serializer = ES3TypeMgr.GetOrCreateES3Type(type);
            Serializers.Add(serializer.GetType());
            if (type.IsArray) { Es3(type.GetElementType()); return; }
            if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type))
            {
                Collections.Add(type);
                foreach (var arg in type.GetGenericArguments()) Es3(arg);
                // ES3 queue/stack/hashset readers instantiate List<T> reflectively.
                if (type.GetGenericArguments().Length == 1)
                    Collections.Add(typeof(List<>).MakeGenericType(type.GetGenericArguments()));
                return;
            }
            if (type.Assembly != typeof(PlayerStore).Assembly)
            {
                // Expedition logs contain ValueTuple<string,int>. Its fields are
                // reflected by ES3 too, although the declaration lives in mscorlib.
                if (serializer.isReflectedType)
                {
                    // Legacy StoreEvent.AddClientFromEvent is a null delegate;
                    // production uses addClientFromEventActionId instead. Keep
                    // its original field/type metadata without inventing a new
                    // delegate serialization format or deleting the save field.
                    if (type == typeof(Action) && ES3Reflection.GetSerializableFields(type).Count == 0 &&
                        ES3Reflection.GetSerializableProperties(type).Count == 0)
                    {
                        Types.Add(type);
                        return;
                    }
                    if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(ValueTuple<,>))
                        throw new BuildFailedException("Review external reflected save type: " + type.FullName);
                    var definition = type.GetGenericTypeDefinition();
                    Types.Add(definition);
                    foreach (var field in ES3Reflection.GetSerializableFields(type))
                    {
                        Add(Fields, definition, field.Name);
                        Es3(field.FieldType);
                    }
                }
                return;
            }
            Types.Add(type);
            if (type.IsEnum) return;
            if (!serializer.isReflectedType)
                throw new BuildFailedException("Review custom save serializer before preserving: " + type.FullName);
            foreach (var field in ES3Reflection.GetSerializableFields(type))
            {
                Add(Fields, field.DeclaringType, field.Name);
                Es3(field.FieldType);
            }
            foreach (var property in ES3Reflection.GetSerializableProperties(type))
            {
                Add(Properties, property.DeclaringType, property.Name);
                Es3(property.PropertyType);
            }
            // ES3 writes __type for polymorphic fields. Retain actual in-project
            // derived data classes, not merely the first save's runtime sample.
            foreach (var derived in GameTypes.Where(t => t != type && !t.IsAbstract && !t.ContainsGenericParameters && type.IsAssignableFrom(t)))
                Es3(derived);
        }

        public void Json(Type type)
        {
            if (!JsonVisited.Add(type)) return;
            if (type.IsArray) { Json(type.GetElementType()); return; }
            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            {
                Collections.Add(type);
                Json(type.GetGenericArguments()[0]);
                return;
            }
            if (type.Assembly != typeof(PlayerStore).Assembly || !type.IsSerializable) return;
            Types.Add(type);
            if (type.IsEnum) return;
            for (var owner = type; owner != null && owner != typeof(object); owner = owner.BaseType)
            foreach (var field in owner.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (field.IsStatic || field.IsInitOnly || field.IsNotSerialized ||
                    (!field.IsPublic && !field.IsDefined(typeof(SerializeField), true))) continue;
                var value = field.FieldType;
                // Unity does not serialize non-Serializable game graphs or dictionaries.
                if (value.Assembly == typeof(PlayerStore).Assembly && !value.IsSerializable) continue;
                if (value.IsGenericType && value.GetGenericTypeDefinition() != typeof(List<>)) continue;
                Add(Fields, owner, field.Name);
                Json(value);
            }
        }

        internal void Add(Dictionary<Type, SortedSet<string>> map, Type owner, string name)
        {
            Types.Add(owner);
            if (!map.TryGetValue(owner, out var members)) map[owner] = members = new SortedSet<string>(StringComparer.Ordinal);
            members.Add(name);
        }
    }

    [MenuItem("Tools/iOS Port/Generate Save AOT Preservation")]
    public static void Generate()
    {
        var inventory = BuildInventory();
        File.WriteAllText(LinkPath, Link(inventory), new UTF8Encoding(false));
        File.WriteAllText(CodePath, Code(inventory), new UTF8Encoding(false));
        AssetDatabase.Refresh();
        Report(inventory);
    }

    public static void Validate()
    {
        var inventory = BuildInventory();
        if (!File.Exists(LinkPath) || Normalize(File.ReadAllText(LinkPath)) != Link(inventory) ||
            !File.Exists(CodePath) || Normalize(File.ReadAllText(CodePath)) != Code(inventory))
            throw new BuildFailedException("Save AOT configuration is stale. Run IOSSaveAot.Generate and review the changed data graph.");
        Report(inventory);
    }

    private static Inventory BuildInventory()
    {
        var inventory = new Inventory();
        foreach (var root in Roots) inventory.Es3(root);
        inventory.Json(typeof(SaveState));
        PreserveModReflection(inventory);
        return inventory;
    }

    // Bundled workshop mods reach private game members through reflection, which is
    // invisible to the linker's code-reachability pass. Keep the exact surface that
    // the Smart Arrange and Item Details ports reflect on; names are pinned to the
    // literal strings in Assets/iOSPort/**.
    private static readonly (Type Type, string[] Fields, string[] Properties, string[] Methods)[] ModReflection = {
        (typeof(ItemContextHandler), new[] { "contextWindow", "currentItem", "currentInventory", "sortWindow", "textColor", "textSelectColor", "buttonOpen", "buttonUse", "buttonEquip", "buttonActivate", "buttonToggle", "buttonUnload", "buttonPin", "buttonSortBigStart", "buttonSortSmallStart", "buttonSortBigEnd", "buttonSortSmallEnd", "buttonSortUndo" }, new string[0], new string[0]),
        (typeof(RichTextElement), new[] { "leftPadding", "rightPadding", "topPadding", "bottomPadding", "textNode" }, new string[0], new string[0]),
        (typeof(GridPixelElement), new[] { "_xSpacing", "_ySpacing" }, new string[0], new string[0]),
        (typeof(TagState), new[] { "internalValueString" }, new string[0], new string[0]),
        (typeof(ModConfig), new[] { "rawValues" }, new string[0], new string[0]),
        (typeof(ConfigEntry), new string[0], new[] { "Section", "Choices" }, new[] { "ApplyBoxed" }),
        (typeof(TreeNodeRender), new string[0], new[] { "text" }, new string[0]),
        (typeof(AppraisalServiceHelper), new string[0], new string[0], new[] { "GetEstimatePrecision" }),
        (typeof(MachinePurifier), new string[0], new string[0], new[] { "PurifyContainer" }),
        (typeof(WaterHelper), new string[0], new string[0], new[] { "PurifyToBaseWater" }),
        (typeof(ChemicalHelper), new string[0], new string[0], new[] { "DissolveInto" }),
        (typeof(GameOptionUIManager), new[] { "window" }, new string[0], new string[0]),
        (typeof(LoadGameUI), new string[0], new string[0], new[] { "BoundPlate" }),
        (typeof(OverlayHandler), new[] { "tooltipWindow" }, new string[0], new string[0]),
        (typeof(ScratchInput), new[] { "mask", "brushMaterialInstance" }, new string[0], new[] { "DrawPixel" }),
        (typeof(BargainUIManager), new[] { "follower" }, new string[0], new string[0]),
        (typeof(ZoomFollower), new[] { "baseLocalOffset" }, new string[0], new string[0]),
        (typeof(NegociationUIManager), new[] { "frame" }, new string[0], new[] { "RefreshBargainControl" }),
    };

    private static void PreserveModReflection(Inventory inventory)
    {
        foreach (var (type, fields, properties, methods) in ModReflection)
        {
            inventory.Types.Add(type);
            foreach (var field in fields)
            {
                if (type.GetField(field, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) == null)
                    throw new BuildFailedException($"Mod reflection field missing: {type.FullName}.{field}");
                inventory.Add(inventory.Fields, type, field);
            }
            foreach (var property in properties)
            {
                if (type.GetProperty(property, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic) == null)
                    throw new BuildFailedException($"Mod reflection property missing: {type.FullName}.{property}");
                inventory.Add(inventory.Properties, type, property);
            }
            foreach (var method in methods)
            {
                if (type.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).All(m => m.Name != method))
                    throw new BuildFailedException($"Mod reflection method missing: {type.FullName}.{method}");
                inventory.Add(inventory.Methods, type, method);
            }
        }
    }

    private static string Link(Inventory inventory)
    {
        var root = new XElement("linker");
        foreach (var group in inventory.Types.Concat(inventory.Serializers).Distinct()
            .OrderBy(t => t.FullName, StringComparer.Ordinal).GroupBy(t => t.Assembly.GetName().Name).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var assembly = new XElement("assembly", new XAttribute("fullname", group.Key));
            root.Add(assembly);
            foreach (var type in group)
            {
                var node = new XElement("type", new XAttribute("fullname", type.FullName.Replace('+', '/')),
                    new XAttribute("preserve", type.IsEnum || inventory.Serializers.Contains(type) ? "all" : "nothing"));
                assembly.Add(node);
                if (type.IsEnum || inventory.Serializers.Contains(type)) continue;
                if (type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Length > 0)
                    node.Add(new XElement("method", new XAttribute("name", ".ctor")));
                if (inventory.Fields.TryGetValue(type, out var fields))
                    foreach (var field in fields) node.Add(new XElement("field", new XAttribute("name", field)));
                if (inventory.Properties.TryGetValue(type, out var properties))
                    foreach (var property in properties) node.Add(new XElement("property", new XAttribute("name", property), new XAttribute("accessors", "all")));
                if (inventory.Methods.TryGetValue(type, out var methods))
                    foreach (var method in methods) node.Add(new XElement("method", new XAttribute("name", method)));
                if (typeof(ISerializationCallbackReceiver).IsAssignableFrom(type))
                {
                    node.Add(new XElement("method", new XAttribute("name", "OnBeforeSerialize")));
                    node.Add(new XElement("method", new XAttribute("name", "OnAfterDeserialize")));
                }
            }
        }
        return Normalize("<!-- Generated by IOSSaveAot from production ES3/JsonUtility save roots. -->\n" + root + "\n");
    }

    private static string Code(Inventory inventory)
    {
        var text = new StringBuilder("// Generated by IOSSaveAot. IL2CPP hints only; never invoked at runtime.\nusing UnityEngine.Scripting;\nnamespace ProbablyStolen.Port\n{\n    internal static class SaveAotHints\n    {\n        [Preserve]\n        private static void PreserveCollections()\n        {\n");
        int index = 0;
        foreach (var type in inventory.Collections.OrderBy(t => t.FullName, StringComparer.Ordinal))
        {
            var def = type.GetGenericTypeDefinition();
            var args = type.GetGenericArguments();
            string variable = "collection" + index++, name = TypeName(type);
            text.AppendLine("            var " + variable + " = new " + name + "();");
            if (def == typeof(Dictionary<,>))
                text.AppendLine("            " + variable + ".Add(default(" + TypeName(args[0]) + "), default(" + TypeName(args[1]) + "));");
            else if (def == typeof(List<>))
                text.AppendLine("            " + variable + ".Add(default(" + TypeName(args[0]) + "));");
            else if (def == typeof(HashSet<>) || def == typeof(Queue<>) || def == typeof(Stack<>))
            {
                string method = def == typeof(Queue<>) ? "Enqueue" : def == typeof(Stack<>) ? "Push" : "Add";
                text.AppendLine("            " + variable + "." + method + "(default(" + TypeName(args[0]) + "));");
                text.AppendLine("            _ = new " + name + "(new " + TypeName(args[0]) + "[0]);");
            }
            else throw new BuildFailedException("Missing AOT collection strategy: " + type.FullName);
        }
        text.Append("        }\n    }\n}\n");
        return Normalize(text.ToString());
    }

    private static string Normalize(string value) { return value.Replace("\r\n", "\n"); }

    private static string TypeName(Type type)
    {
        if (type.IsArray) return TypeName(type.GetElementType()) + "[]";
        if (!type.IsGenericType) return "global::" + type.FullName.Replace('+', '.');
        return "global::" + type.GetGenericTypeDefinition().FullName.Split('`')[0].Replace('+', '.') +
            "<" + string.Join(", ", type.GetGenericArguments().Select(TypeName)) + ">";
    }

    private static void Report(Inventory inventory)
    {
        System.IO.Directory.CreateDirectory("Logs");
        var report = new Newtonsoft.Json.Linq.JObject {
            ["roots"] = new Newtonsoft.Json.Linq.JArray(Roots.Select(t => t.FullName)),
            ["dataTypes"] = new Newtonsoft.Json.Linq.JArray(inventory.Types.Select(t => t.FullName).OrderBy(n => n)),
            ["collections"] = new Newtonsoft.Json.Linq.JArray(inventory.Collections.Select(TypeName).OrderBy(n => n)),
            ["serializers"] = new Newtonsoft.Json.Linq.JArray(inventory.Serializers.Select(t => t.FullName).OrderBy(n => n)),
            ["fields"] = inventory.Fields.Sum(p => p.Value.Count),
            ["properties"] = inventory.Properties.Sum(p => p.Value.Count),
            ["il2cppVerified"] = false
        };
        File.WriteAllText("Logs/save-aot-inventory.json", report.ToString());
        Debug.Log("[iOSPort] Save AOT inventory: " + inventory.Types.Count + " data types, " + inventory.Collections.Count + " closed collections; IL2CPP execution still required.");
    }
}
