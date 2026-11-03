using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Usage: dotnet run --project tools/ScriptReferenceMigration -- config.json [--apply]
// Dry-run is default. All references must resolve uniquely before any asset is changed.
UnityFileId.SelfTest();
if (args.Length == 0) throw new ArgumentException("Expected migration configuration path");
var config = JsonSerializer.Deserialize<Config>(File.ReadAllText(args[0]), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;
if (args.Contains("--verify")) return MigrationVerification.Run(config);
var project = Path.GetFullPath(config.Project);
var backup = Path.GetFullPath(config.Backup);
if (backup.StartsWith(project + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
    throw new Exception("Backup must be outside the Unity project");
var apply = args.Contains("--apply");
var errors = new List<string>();
var sources = new Dictionary<string, List<Target>>();
var oldTypes = new Dictionary<(string Guid, int Id), List<string>>();
var moves = new List<(string Source, string Destination)>();
var guids = new HashSet<string>();
string Relative(string path) => Path.GetRelativePath(project, path).Replace('\\', '/');
string GuidOf(string path)
{
    var m = Regex.Match(File.ReadAllText(path + ".meta"), @"(?m)^guid: ([a-f0-9]{32})\s*$");
    if (!m.Success) throw new Exception("No GUID in " + path + ".meta");
    return m.Groups[1].Value;
}

foreach (var package in config.Packages)
{
    var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(package.Path, "package.json"))).RootElement;
    if (json.GetProperty("name").GetString() != package.Name || json.GetProperty("version").GetString() != package.Version)
        throw new Exception("Package identity mismatch: " + package.Path);
    foreach (var path in Directory.EnumerateFiles(package.Path, "*.cs", SearchOption.AllDirectories))
    {
        if (!File.Exists(path + ".meta")) continue;
        if (Path.GetRelativePath(package.Path, path).Split(Path.DirectorySeparatorChar).Any(p => p.EndsWith('~') || p == "Tests")) continue;
        var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetRoot();
        foreach (var type in root.DescendantNodes().OfType<ClassDeclarationSyntax>())
        {
            if (type.Ancestors().OfType<TypeDeclarationSyntax>().Any()) continue;
            var ns = string.Join(".", type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>().Reverse().Select(n => n.Name.ToString()));
            var name = (ns.Length == 0 ? "" : ns + ".") + type.Identifier.ValueText;
            // Unity associates a source MonoScript with its filename class, but lookup is by parsed full type identity.
            if (Path.GetFileNameWithoutExtension(path) != type.Identifier.ValueText) continue;
            if (!sources.TryGetValue(name, out var targets)) sources[name] = targets = new();
            var target = new Target(GuidOf(path), "Packages/" + package.Name + "/" + Path.GetRelativePath(package.Path, path).Replace('\\', '/'));
            if (!targets.Contains(target)) targets.Add(target);
        }
    }
}
foreach (var dll in config.Dlls)
{
    var path = Path.Combine(project, dll);
    var guid = GuidOf(path);
    guids.Add(guid);
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    var metadata = pe.GetMetadataReader();
    foreach (var handle in metadata.TypeDefinitions)
    {
        var type = metadata.GetTypeDefinition(handle);
        if (!type.GetDeclaringType().IsNil) continue;
        var ns = metadata.GetString(type.Namespace);
        var name = metadata.GetString(type.Name);
        var key = (guid, UnityFileId.Compute(ns, name));
        if (!oldTypes.TryGetValue(key, out var values)) oldTypes[key] = values = new();
        values.Add((ns.Length == 0 ? "" : ns + ".") + name);
    }
    foreach (var file in new[] { path, path + ".meta" })
    {
        var dest = Path.Combine(backup, Path.GetFileName(file));
        if (File.Exists(dest)) errors.Add("Backup already exists: " + dest);
        moves.Add((file, dest));
    }
}

var scriptPattern = new Regex(@"(?m)(m_Script:\s*\{\s*fileID:\s*)(-?\d+)(,\s*guid:\s*)([a-f0-9]{32})(,\s*type:\s*3\s*\})");
var referencePattern = new Regex(@"\{\s*fileID:\s*(-?\d+),\s*guid:\s*([a-f0-9]{32}),\s*type:\s*\d+\s*\}");
var edits = new Dictionary<string, string>();
var mappings = new List<Mapping>();
var extensions = new HashSet<string> { ".asset", ".prefab", ".unity", ".mat", ".controller", ".anim", ".overrideController", ".playable", ".meta" };
foreach (var path in Directory.EnumerateFiles(Path.Combine(project, "Assets"), "*", SearchOption.AllDirectories).Where(p => extensions.Contains(Path.GetExtension(p))))
{
    var original = File.ReadAllText(path);
    var rewritten = scriptPattern.Replace(original, match =>
    {
        var guid = match.Groups[4].Value;
        if (!guids.Contains(guid)) return match.Value;
        var id = int.Parse(match.Groups[2].Value);
        if (!oldTypes.TryGetValue((guid, id), out var names) || names.Count != 1)
        {
            errors.Add($"Unresolved DLL type: {Relative(path)} {guid}:{id}");
            return match.Value;
        }
        var name = names[0];
        if (!sources.TryGetValue(name, out var targets) || targets.Count != 1)
        {
            errors.Add($"Unresolved package script: {Relative(path)} {name} ({guid}:{id})");
            return match.Value;
        }
        var target = targets[0];
        mappings.Add(new(Relative(path), guid, id, name, target.Guid, 11500000, target.Path));
        return match.Groups[1].Value + "11500000" + match.Groups[3].Value + target.Guid + match.Groups[5].Value;
    });
    foreach (Match match in referencePattern.Matches(rewritten))
        if (guids.Contains(match.Groups[2].Value)) errors.Add($"Remaining DLL object reference: {Relative(path)} {match.Value}");
    if (rewritten != original) edits.Add(path, rewritten);
}

object MakeReport(bool applied) => new { Applied = applied, SourcePackageCount = config.Packages.Length, ChangedFiles = edits.Count,
    ReferenceCount = mappings.Count, Errors = errors.Distinct().ToArray(), Mappings = mappings,
    QuarantinedFiles = moves.Select(m => new { Source = Relative(m.Source), m.Destination }).ToArray() };
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(config.Report))!);
void SaveReport(bool applied) => File.WriteAllText(config.Report, JsonSerializer.Serialize(MakeReport(applied), new JsonSerializerOptions { WriteIndented = true }));
SaveReport(false);
Console.WriteLine($"Files={edits.Count}; References={mappings.Count}; Blockers={errors.Distinct().Count()}; Apply={apply}");
if (errors.Count > 0)
{
    foreach (var error in errors.Distinct().Take(30)) Console.Error.WriteLine(error);
    return 1;
}
if (apply)
{
    // Complete restore path before edits; interrupted runs retain original assets and DLLs.
    Directory.CreateDirectory(backup);
    foreach (var path in edits.Keys)
    {
        var dest = Path.Combine(backup, "assets", Path.GetRelativePath(project, path));
        if (File.Exists(dest)) throw new Exception("Asset backup exists: " + dest);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        File.Copy(path, dest);
    }
    foreach (var move in moves) File.Copy(move.Source, move.Destination);
    foreach (var edit in edits) File.WriteAllText(edit.Key, edit.Value, new UTF8Encoding(false));
    foreach (var move in moves) File.Delete(move.Source);
    SaveReport(true);
    Console.WriteLine("Applied script references; original assets and DLL/meta pairs retained in backup.");
}
return 0;

record Target(string Guid, string Path);
record Mapping(string Asset, string OldGuid, int OldFileId, string Type, string NewGuid, int NewFileId, string TargetScript);
record Package(string Name, string Version, string Path);
record Config(string Project, string Backup, string Report, Package[] Packages, string[] Dlls);
