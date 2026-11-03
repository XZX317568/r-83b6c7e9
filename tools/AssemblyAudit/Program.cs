using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

// Read metadata only; never load or execute the inspected assemblies.
if (args.Length != 2) throw new ArgumentException("Usage: AssemblyAudit <managed-directory> <report.json>");
var assemblies = new List<object>();
foreach (var path in Directory.EnumerateFiles(args[0], "*.dll", SearchOption.AllDirectories).Order())
{
    using var stream = File.OpenRead(path);
    using var pe = new PEReader(stream);
    if (!pe.HasMetadata) continue;
    var md = pe.GetMetadataReader();
    var name = md.GetString(md.GetAssemblyDefinition().Name);
    var references = md.AssemblyReferences.Select(h => md.GetString(md.GetAssemblyReference(h).Name)).Order().ToArray();
    var types = md.TypeReferences.Select(h => md.GetTypeReference(h))
        .Where(t => t.ResolutionScope.Kind == HandleKind.AssemblyReference)
        .Select(t => new { assembly = md.GetString(md.GetAssemblyReference((AssemblyReferenceHandle)t.ResolutionScope).Name),
            type = md.GetString(t.Namespace) + "." + md.GetString(t.Name) }).ToArray();
    assemblies.Add(new { name, path = Path.GetRelativePath(args[0], path), references, types });
}
File.WriteAllText(args[1], JsonSerializer.Serialize(assemblies, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"Inspected {assemblies.Count} assemblies -> {args[1]}");
