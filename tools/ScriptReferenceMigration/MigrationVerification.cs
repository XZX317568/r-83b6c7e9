using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Text.RegularExpressions;

internal static class MigrationVerification
{
    public static int Run(Config config)
    {
        static bool PackageImportIgnored(string root, string path) => Path.GetRelativePath(root, path)
            .Split(Path.DirectorySeparatorChar).Any(p => p.StartsWith('.') || p.EndsWith('~') || p == "Tests");
        var errors = new List<string>();
        var report = JsonDocument.Parse(File.ReadAllText(config.Report)).RootElement;
        if (!report.GetProperty("Applied").GetBoolean()) errors.Add("Migration report is not an applied run");
        var mappings = JsonSerializer.Deserialize<Mapping[]>(report.GetProperty("Mappings").GetRawText())!;
        int verifiedAssets = 0;
        foreach (var group in mappings.GroupBy(m => m.Asset))
        {
            var before = File.ReadAllText(Path.Combine(config.Backup, "assets", group.Key));
            var now = File.ReadAllText(Path.Combine(config.Project, group.Key));
            foreach (var mapping in group.DistinctBy(m => (m.OldGuid, m.OldFileId)))
            {
                var pattern = @"(m_Script:\s*\{\s*fileID:\s*)" + mapping.OldFileId + @"(,\s*guid:\s*)" + mapping.OldGuid + @"(,\s*type:\s*3\s*\})";
                before = Regex.Replace(before, pattern, m => m.Groups[1].Value + mapping.NewFileId + m.Groups[2].Value + mapping.NewGuid + m.Groups[3].Value);
                var package = config.Packages.Single(p => mapping.TargetScript.StartsWith("Packages/" + p.Name + "/", StringComparison.Ordinal));
                var source = Path.Combine(package.Path, mapping.TargetScript.Substring(("Packages/" + package.Name + "/").Length));
                if (!File.Exists(source) || !File.ReadAllText(source + ".meta").Contains("guid: " + mapping.NewGuid))
                    errors.Add("Target source/meta mismatch: " + mapping.TargetScript);
            }
            if (before != now) errors.Add("Unexpected non-script content change: " + group.Key);
            else verifiedAssets++;
        }
        foreach (var dll in config.Dlls)
            foreach (var file in new[] { dll, dll + ".meta" })
            {
                if (File.Exists(Path.Combine(config.Project, file))) errors.Add("DLL/meta still imported: " + file);
                if (!File.Exists(Path.Combine(config.Backup, Path.GetFileName(file)))) errors.Add("Missing original DLL/meta backup: " + file);
            }

        var guidIndex = new Dictionary<string, List<string>>();
        foreach (var root in new[] { Path.Combine(config.Project, "Assets") }.Concat(config.Packages.Select(p => p.Path)))
            foreach (var meta in Directory.EnumerateFiles(root, "*.meta", SearchOption.AllDirectories))
            {
                if (PackageImportIgnored(root, meta)) continue;
                var guid = Regex.Match(File.ReadAllText(meta), @"(?m)^guid: ([a-f0-9]{32})").Groups[1].Value;
                if (guid.Length == 0) continue;
                if (!guidIndex.TryGetValue(guid, out var paths)) guidIndex[guid] = paths = new();
                paths.Add(meta);
            }
        var duplicateGuids = guidIndex.Where(p => p.Value.Count > 1).Select(p => new { Guid = p.Key, Paths = p.Value }).ToArray();
        foreach (var duplicate in duplicateGuids) errors.Add("Duplicate GUID: " + duplicate.Guid);

        var assets = Path.Combine(config.Project, "Assets");
        var missingMeta = Directory.EnumerateFiles(assets, "*", SearchOption.AllDirectories)
            .Where(p => !p.EndsWith(".meta") && !File.Exists(p + ".meta")).Select(p => Path.GetRelativePath(config.Project, p)).ToArray();
        var placeholders = Directory.EnumerateFiles(assets, "*.shader", SearchOption.AllDirectories)
            .Where(p => File.ReadAllText(p).Contains("DummyShaderTextExporter")).Select(p => Path.GetRelativePath(config.Project, p)).ToArray();

        // Inspect actual assembly metadata. Package asmdef names and binary identities must not overlap.
        var assemblyOwners = new Dictionary<string, List<string>>();
        void Register(string name, string path)
        {
            if (!assemblyOwners.TryGetValue(name, out var owners)) assemblyOwners[name] = owners = new();
            owners.Add(path);
        }
        foreach (var path in Directory.EnumerateFiles(assets, "*.dll", SearchOption.AllDirectories))
        {
            using var stream = File.OpenRead(path);
            using var pe = new PEReader(stream);
            if (!pe.HasMetadata) continue;
            var metadata = pe.GetMetadataReader();
            Register(metadata.GetString(metadata.GetAssemblyDefinition().Name), path);
        }
        foreach (var package in config.Packages)
        {
            foreach (var path in Directory.EnumerateFiles(package.Path, "*.asmdef", SearchOption.AllDirectories))
            {
                if (PackageImportIgnored(package.Path, path)) continue;
                Register(JsonDocument.Parse(File.ReadAllText(path)).RootElement.GetProperty("name").GetString()!, path);
            }
            foreach (var path in Directory.EnumerateFiles(package.Path, "*.dll", SearchOption.AllDirectories))
            {
                // Burst ships platform compiler binaries under .Runtime. Unity does
                // not import hidden folders as managed plug-ins; they are not PE assemblies.
                if (PackageImportIgnored(package.Path, path)) continue;
                // Newtonsoft has target-specific duplicate binaries; report each separately only if Assets conflicts.
                using var stream = File.OpenRead(path);
                using var pe = new PEReader(stream);
                if (!pe.HasMetadata) continue;
                var metadata = pe.GetMetadataReader();
                var name = metadata.GetString(metadata.GetAssemblyDefinition().Name);
                if (assemblyOwners.TryGetValue(name, out var owners) && owners.Any(p => p.StartsWith(assets))) Register(name, path);
            }
        }
        var conflicts = assemblyOwners.Where(p => p.Value.Count > 1).Select(p => new { Assembly = p.Key, Paths = p.Value }).ToArray();
        foreach (var conflict in conflicts) errors.Add("Assembly identity conflict: " + conflict.Assembly);
        var stem = Path.GetFileNameWithoutExtension(config.Report);
        var output = Path.Combine(Path.GetDirectoryName(config.Report)!,
            (stem.EndsWith("-script-migration") ? stem.Replace("-script-migration", "-migration-verification") : stem + "-verification") + ".json");
        File.WriteAllText(output, JsonSerializer.Serialize(new {
            VerifiedAssets = verifiedAssets, References = mappings.Length, Errors = errors,
            DuplicateGuids = duplicateGuids, AssemblyIdentityConflicts = conflicts,
            MissingMetaPendingUnityImport = missingMeta, PlaceholderShadersForP2 = placeholders,
            Scope = "Exact script-reference-only rewrite; package GUID and assembly identities. Not Unity compilation or Missing Script acceptance."
        }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Verified assets={verifiedAssets}; references={mappings.Length}; errors={errors.Count}; missing meta={missingMeta.Length}; placeholder shaders={placeholders.Length}");
        foreach (var error in errors.Take(20)) Console.Error.WriteLine(error);
        return errors.Count == 0 ? 0 : 1;
    }
}
