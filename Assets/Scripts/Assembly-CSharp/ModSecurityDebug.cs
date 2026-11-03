using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using QFSW.QC;

public static class ModSecurityDebug
{
	[Command("mod-scan", "Scans a mod's assemblies and prints the capabilities it would need to declare, every finding, and any hard flag", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string Scan(string idOrFolder)
	{
		LoadedMod loadedMod = ModLoader.Mods.Find((LoadedMod m) => m.Manifest.ID == idOrFolder);
		string text;
		ModManifest modManifest;
		if (loadedMod != null)
		{
			text = loadedMod.FolderPath;
			modManifest = loadedMod.Manifest;
		}
		else
		{
			if (!System.IO.Directory.Exists(idOrFolder))
			{
				return "No mod with ID '" + idOrFolder + "' and no such folder.";
			}
			text = idOrFolder;
			modManifest = ModLoader.ParseManifestForTools(text, out var problem);
			if (modManifest == null)
			{
				return "Cannot scan: " + problem;
			}
		}
		ModScanResult modScanResult = ModScanner.Scan(ModLoader.ListedAssemblyPaths(text, modManifest), null, text, loadedMod == null || loadedMod.Source == ModSource.Local);
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(ModLoader.GetModLabel(modManifest) + " (" + text + ")");
		stringBuilder.AppendLine("  assemblies: " + string.Join(", ", modManifest.Assemblies));
		List<string> list = ModLoader.UnlistedAssemblyFiles(text, modManifest);
		if (list.Count > 0)
		{
			stringBuilder.AppendLine("  unlisted DLLs (never loaded): " + string.Join(", ", list));
		}
		stringBuilder.AppendLine($"  methods scanned: {modScanResult.MethodsScanned}");
		if (modScanResult.Error != null)
		{
			stringBuilder.AppendLine("  ERROR: " + modScanResult.Error);
		}
		stringBuilder.AppendLine("  declared: " + ModCapability.FormatIds(modManifest.Capabilities));
		stringBuilder.AppendLine("  detected: " + ModCapability.FormatIds(modScanResult.Capabilities));
		List<string> list2 = ModCapability.Undeclared(modScanResult.Capabilities, modManifest.Capabilities);
		stringBuilder.AppendLine((list2.Count == 0) ? "  manifest covers everything detected" : ("  UNDECLARED (enable would be refused): " + string.Join(", ", list2)));
		if (modScanResult.HardFlags.Count > 0)
		{
			stringBuilder.AppendLine($"  HARD FLAGS ({modScanResult.HardFlags.Count}, enable would be refused):");
			foreach (ModScanFinding hardFlag in modScanResult.HardFlags)
			{
				stringBuilder.AppendLine("    " + hardFlag);
			}
		}
		if (modScanResult.Findings.Count > 0)
		{
			stringBuilder.AppendLine($"  findings ({modScanResult.Findings.Count}):");
			foreach (ModScanFinding finding in modScanResult.Findings)
			{
				stringBuilder.AppendLine("    " + finding);
			}
		}
		ModFingerprint modFingerprint = ModFingerprint.Compute(text, modManifest);
		stringBuilder.AppendLine("  fingerprint: " + modFingerprint.Combined);
		foreach (var (text2, text3) in modFingerprint.Files)
		{
			stringBuilder.AppendLine("    " + text2 + ": " + text3);
		}
		return stringBuilder.ToString();
	}

	[Command("mod-trust", "Lists the trust records on this computer (what the player approved, with hashes and capabilities), or one mod's record", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string Trust(string id = null)
	{
		StringBuilder stringBuilder = new StringBuilder();
		IEnumerable<ModTrustRecord> enumerable = ModTrust.Records;
		if (!string.IsNullOrEmpty(id))
		{
			enumerable = enumerable.Where((ModTrustRecord r) => r.id == id);
		}
		int num = 0;
		foreach (ModTrustRecord item in enumerable)
		{
			num++;
			stringBuilder.AppendLine(item.id + "  source=" + item.source + " workshop=" + item.workshopId + " dev=" + (item.developerMode ? "on" : "off"));
			stringBuilder.AppendLine("  approved " + item.approvedAt + "  updated " + item.updatedAt + "  game " + item.gameVersion);
			stringBuilder.AppendLine("  declared: " + ModCapability.FormatIds(item.declared) + "   detected: " + ModCapability.FormatIds(item.detected));
			stringBuilder.AppendLine("  hash: " + item.combinedHash);
			foreach (string file in item.files)
			{
				stringBuilder.AppendLine("    " + file);
			}
		}
		if (num == 0)
		{
			stringBuilder.AppendLine(string.IsNullOrEmpty(id) ? "No trust records." : ("No trust record for '" + id + "'."));
		}
		stringBuilder.AppendLine("Mods this session (workshop item id and publisher Steam id are what the trust list's blockedWorkshopItems / blockedPublishers take):");
		foreach (LoadedMod mod in ModLoader.Mods)
		{
			string text = ((mod.WorkshopId != 0L && ModWorkshop.TryGetOwner(mod.WorkshopId, out var ownerSteamId)) ? ownerSteamId.ToString() : ((mod.WorkshopId != 0L) ? "unknown yet" : "-"));
			stringBuilder.AppendLine(string.Format("  {0}: {1}{2}{3}  workshop={4} publisher={5}", mod.Manifest.ID, mod.TrustState, (mod.ListVerdict != ModListVerdict.None) ? $", {mod.ListVerdict}" : "", (mod.TrustNote != null) ? (" (" + mod.TrustNote + ")") : "", mod.WorkshopId, text));
		}
		return stringBuilder.ToString();
	}

	[Command("mod-steam-guard", "Shows the runtime Steam tripwire (methods guarded, calls blocked this session) and the mod versions it stopped on this computer", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string SteamGuard()
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine($"{ModSteamGuard.GuardedCount} Steam method(s) guarded, {ModSteamGuard.BlockedCount} call(s) blocked this session.");
		foreach (ModTrust.StoppedEntry item in ModTrust.Stopped)
		{
			stringBuilder.AppendLine("  stopped " + item.id + " at " + item.at + ": " + item.reason + "  hash=" + item.hash);
		}
		return stringBuilder.ToString();
	}

	[Command("mod-trust-list", "Shows the state of the remote trust list (issued date, counts, kill switch, last fetch error)", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string TrustList()
	{
		return ModTrustList.Describe();
	}

	[Command("mod-trust-list-load", "devMode only: loads an unsigned trust list payload from a file for testing; not cached", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string TrustListLoad(string path)
	{
		if (!File.Exists(path))
		{
			return "No such file: " + path;
		}
		if (!ModTrustList.LoadUnsigned(path, out var error))
		{
			return "Not loaded: " + error;
		}
		return "Loaded (unsigned, this session only). " + ModTrustList.Describe();
	}

	[Command("mod-trust-list-fetch", "Fetches the remote trust list now instead of waiting for the next start", Platform.AllPlatforms, MonoTargetType.Single)]
	public static string TrustListFetch()
	{
		if (!ModTrustList.IsConfigured)
		{
			return "Remote list disabled (no public key configured).";
		}
		if (ModLoader.Instance == null)
		{
			return "ModLoader is not running.";
		}
		ModLoader.Instance.StartCoroutine(ModTrustList.Fetch());
		return "Fetching... (mod-trust-list shows the result)";
	}
}
