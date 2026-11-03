using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;

public static class SaveFiles
{
	public const string Index = "saves_index.es3";

	private const string HISTORY_KEY_PREFIX = "history_";

	private static readonly Regex HistoryStem = new Regex("^save_(\\d+)_day(\\d+)_\\d{8}-\\d{6}$");

	private static bool s_healingIndex = false;

	private const int IO_RETRY_ATTEMPTS = 3;

	private const int IO_RETRY_DELAY_MS = 150;

	public static string Slot(int slotId)
	{
		return $"save_{slotId}.es3";
	}

	public static string HistoryFile(int slotId, int dayCount, DateTime stamp)
	{
		return $"save_{slotId}_day{dayCount}_{stamp:yyyyMMdd-HHmmss}.es3";
	}

	public static bool IsHistoryStem(string stem, out int slotId)
	{
		Match match = HistoryStem.Match(stem);
		slotId = (match.Success ? int.Parse(match.Groups[1].Value) : (-1));
		return match.Success;
	}

	public static string AbsolutePath(string relativeName)
	{
		return Path.Combine(Application.persistentDataPath, relativeName);
	}

	public static List<SaveHistoryEntry> LoadHistory(int slotId)
	{
		List<SaveHistoryEntry> list = IndexLoad("history_" + slotId, new List<SaveHistoryEntry>()) ?? new List<SaveHistoryEntry>();
		int count = list.Count;
		list.RemoveAll((SaveHistoryEntry e) => e == null || string.IsNullOrEmpty(e.file) || !File.Exists(AbsolutePath(e.file)));
		list.Sort((SaveHistoryEntry a, SaveHistoryEntry b) => b.saveDateTime.CompareTo(a.saveDateTime));
		if (list.Count != count)
		{
			SaveHistory(slotId, list);
		}
		return list;
	}

	private static void SaveHistory(int slotId, List<SaveHistoryEntry> history)
	{
		if (history.Count == 0)
		{
			IndexDeleteKey("history_" + slotId);
		}
		else
		{
			IndexSave("history_" + slotId, history);
		}
	}

	public static string RotateIntoHistory(int slotId)
	{
		string text = AbsolutePath(Slot(slotId));
		if (!File.Exists(text))
		{
			return null;
		}
		SavePreviewData savePreviewData = IndexLoad<SavePreviewData>("preview_" + slotId, null);
		DateTime dateTime = ((savePreviewData != null && savePreviewData.lastSaveDateTime.Year > 1) ? savePreviewData.lastSaveDateTime : File.GetLastWriteTime(text));
		int dayCount = savePreviewData?.dayCount ?? 0;
		string historyName = HistoryFile(slotId, dayCount, dateTime);
		string text2 = AbsolutePath(historyName);
		if (File.Exists(text2))
		{
			File.Delete(text2);
		}
		File.Move(text, text2);
		List<SaveHistoryEntry> list = LoadHistory(slotId);
		list.RemoveAll((SaveHistoryEntry e) => e.file == historyName);
		list.Insert(0, new SaveHistoryEntry
		{
			file = historyName,
			dayCount = dayCount,
			credit = (savePreviewData?.credit ?? 0),
			saveDateTime = dateTime,
			version = ((savePreviewData != null) ? savePreviewData.version : "")
		});
		TrimHistory(list, EmporiumOption.SaveHistoryDays - 1);
		SaveHistory(slotId, list);
		return historyName;
	}

	private static void TrimHistory(List<SaveHistoryEntry> history, int keepCount)
	{
		keepCount = Mathf.Max(0, keepCount);
		while (history.Count > keepCount)
		{
			SaveHistoryEntry saveHistoryEntry = history[history.Count - 1];
			history.RemoveAt(history.Count - 1);
			try
			{
				string abs = AbsolutePath(saveHistoryEntry.file);
				if (File.Exists(abs))
				{
					WithIORetry(() =>
					{
						File.Delete(abs);
					});
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[SaveFiles] Could not delete old history file " + saveHistoryEntry.file + ": " + ex.Message);
			}
		}
	}

	public static void RestoreFromHistory(int slotId, string historyName)
	{
		if (string.IsNullOrEmpty(historyName))
		{
			return;
		}
		try
		{
			string latest = AbsolutePath(Slot(slotId));
			string historyAbs = AbsolutePath(historyName);
			if (File.Exists(historyAbs) && !File.Exists(latest))
			{
				WithIORetry(() =>
				{
					File.Move(historyAbs, latest);
				});
			}
			List<SaveHistoryEntry> list = LoadHistory(slotId);
			list.RemoveAll((SaveHistoryEntry e) => e.file == historyName);
			SaveHistory(slotId, list);
		}
		catch (Exception ex)
		{
			Debug.LogError($"[SaveFiles] Could not restore {historyName} as the latest save of slot {slotId}: {ex.Message}");
		}
	}

	public static string ResolveLoadFile(NewGameData data)
	{
		if (data == null)
		{
			return null;
		}
		if (!string.IsNullOrEmpty(data.saveFile))
		{
			if (File.Exists(AbsolutePath(data.saveFile)))
			{
				return data.saveFile;
			}
			Debug.LogError($"[SaveFiles] Earlier day {data.saveFile} is missing, loading the latest day of slot {data.saveSlot} instead");
			data.saveFile = null;
		}
		return Slot(data.saveSlot);
	}

	public static int DuplicateSlot(int slotId, string copyName)
	{
		string source = AbsolutePath(Slot(slotId));
		if (!File.Exists(source))
		{
			return -1;
		}
		SavePreviewData savePreviewData = IndexLoad<SavePreviewData>("preview_" + slotId, null);
		int newSlotId = NextFreeSlotId();
		try
		{
			WithIORetry(() =>
			{
				File.Copy(source, AbsolutePath(Slot(newSlotId)), overwrite: false);
			});
		}
		catch (Exception ex)
		{
			Debug.LogError($"[SaveFiles] Could not duplicate slot {slotId}: {ex.Message}");
			return -1;
		}
		List<SaveHistoryEntry> list = LoadHistory(slotId);
		List<SaveHistoryEntry> list2 = new List<SaveHistoryEntry>(list.Count);
		foreach (SaveHistoryEntry entry in list)
		{
			string copiedName = HistoryFile(newSlotId, entry.dayCount, entry.saveDateTime);
			try
			{
				WithIORetry(() =>
				{
					File.Copy(AbsolutePath(entry.file), AbsolutePath(copiedName), overwrite: true);
				});
				list2.Add(new SaveHistoryEntry
				{
					file = copiedName,
					dayCount = entry.dayCount,
					credit = entry.credit,
					saveDateTime = entry.saveDateTime,
					version = entry.version
				});
			}
			catch (Exception ex2)
			{
				Debug.LogWarning($"[SaveFiles] Earlier day {entry.file} was not copied with slot {slotId}: {ex2.Message}");
			}
		}
		if (list2.Count > 0)
		{
			SaveHistory(newSlotId, list2);
		}
		SavePreviewData savePreviewData2 = ((savePreviewData != null) ? savePreviewData.CloneForSlot(newSlotId) : BuildPreviewFromStore(ReadStoreForPreview(new ES3Settings(AbsolutePath(Slot(newSlotId)), ES3.Location.File)), newSlotId, AbsolutePath(Slot(newSlotId))));
		savePreviewData2.customName = copyName;
		RegisterSlot(newSlotId, savePreviewData2);
		Debug.Log($"[SaveFiles] Duplicated slot {slotId} as slot {newSlotId} with {list2.Count} earlier day(s)");
		return newSlotId;
	}

	public static void RenameSlot(int slotId, string name)
	{
		SavePreviewData savePreviewData = IndexLoad<SavePreviewData>("preview_" + slotId, null);
		if (savePreviewData != null)
		{
			savePreviewData.customName = (string.IsNullOrWhiteSpace(name) ? null : name.Trim());
			IndexSave("preview_" + slotId, savePreviewData);
			SaveUIManager.UpdateCacheEntry(slotId, savePreviewData);
		}
	}

	public static void WithIORetry(Action fileOperation)
	{
		int num = 0;
		while (true)
		{
			try
			{
				fileOperation();
				break;
			}
			catch (IOException ex) when (num < 3)
			{
				Debug.LogWarning($"[SaveFiles] File locked ({ex.Message}), retry {num + 1}/{3}");
				Thread.Sleep(150);
			}
			num++;
		}
	}

	public static T IndexLoad<T>(string key, T defaultValue)
	{
		try
		{
			T result = defaultValue;
			WithIORetry(() =>
			{
				result = ES3.Load(key, "saves_index.es3", defaultValue);
			});
			return result;
		}
		catch (IOException ex)
		{
			Debug.LogError("[SaveFiles] Index read of '" + key + "' skipped, file stayed locked: " + ex.Message);
			return defaultValue;
		}
		catch (Exception cause)
		{
			if (!TryHealIndex(cause))
			{
				return defaultValue;
			}
			try
			{
				return ES3.Load(key, "saves_index.es3", defaultValue);
			}
			catch (Exception ex2)
			{
				Debug.LogError("[SaveFiles] Index read of '" + key + "' failed even after rebuild: " + ex2.Message);
				return defaultValue;
			}
		}
	}

	public static void IndexSave<T>(string key, T value)
	{
		try
		{
			WithIORetry(() =>
			{
				ES3.Save(key, value, "saves_index.es3");
			});
		}
		catch (IOException ex)
		{
			Debug.LogError("[SaveFiles] Index write of '" + key + "' skipped, file stayed locked: " + ex.Message);
		}
		catch (Exception cause)
		{
			if (!TryHealIndex(cause))
			{
				return;
			}
			try
			{
				ES3.Save(key, value, "saves_index.es3");
			}
			catch (Exception ex2)
			{
				Debug.LogError("[SaveFiles] Index write of '" + key + "' failed even after rebuild: " + ex2.Message);
			}
		}
	}

	public static void IndexDeleteKey(string key)
	{
		try
		{
			WithIORetry(() =>
			{
				ES3.DeleteKey(key, "saves_index.es3");
			});
		}
		catch (IOException ex)
		{
			Debug.LogError("[SaveFiles] Index delete of '" + key + "' skipped, file stayed locked: " + ex.Message);
		}
		catch (Exception cause)
		{
			if (!TryHealIndex(cause))
			{
				return;
			}
			try
			{
				ES3.DeleteKey(key, "saves_index.es3");
			}
			catch
			{
			}
		}
	}

	private static bool TryHealIndex(Exception cause)
	{
		if (s_healingIndex)
		{
			return false;
		}
		s_healingIndex = true;
		try
		{
			Debug.LogError("[SaveFiles] Index file is unreadable (" + cause.Message + "). Quarantining and rebuilding it.");
			if (!QuarantineFile("saves_index.es3"))
			{
				return false;
			}
			SaveUIManager.InvalidateCache();
			ScanAndRegisterOrphans();
			return true;
		}
		catch (Exception arg)
		{
			Debug.LogError($"[SaveFiles] Index rebuild failed: {arg}");
			return false;
		}
		finally
		{
			s_healingIndex = false;
		}
	}

	public static bool QuarantineFile(string relativeName)
	{
		if (string.IsNullOrEmpty(relativeName) || Path.GetFileName(relativeName) != relativeName)
		{
			Debug.LogError("[SaveFiles] QuarantineFile takes a file name inside the save folder, not '" + relativeName + "'");
			return false;
		}
		string abs = Path.Combine(Application.persistentDataPath, relativeName);
		if (!File.Exists(abs))
		{
			return true;
		}
		string quarantined = abs + ".corrupt-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
		try
		{
			WithIORetry(() =>
			{
				if (File.Exists(quarantined))
				{
					File.Delete(quarantined);
				}
				File.Move(abs, quarantined);
			});
			Debug.LogWarning("[SaveFiles] Quarantined unreadable file to " + quarantined);
			return true;
		}
		catch (Exception ex)
		{
			Debug.LogError("[SaveFiles] Could not quarantine " + relativeName + ": " + ex.Message);
			return false;
		}
	}

	public static int ImportFromFile(string absoluteSourcePath)
	{
		if (!File.Exists(absoluteSourcePath))
		{
			return -1;
		}
		ES3Settings settings = new ES3Settings(absoluteSourcePath, ES3.Location.File);
		try
		{
			if (!ES3.KeyExists("playerStore", settings))
			{
				return -1;
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SaveFiles] Cannot import unreadable save file " + absoluteSourcePath + ": " + ex.Message);
			return -1;
		}
		int num = NextFreeSlotId();
		string path = Slot(num);
		string destFileName = Path.Combine(Application.persistentDataPath, path);
		File.Copy(absoluteSourcePath, destFileName, overwrite: false);
		SavePreviewData preview = BuildPreviewFromStore(ReadStoreForPreview(settings), num, absoluteSourcePath);
		RegisterSlot(num, preview);
		Debug.Log($"[SaveFiles] Imported save as slot {num} from {absoluteSourcePath}");
		return num;
	}

	public static List<int> ScanAndRegisterOrphans()
	{
		List<int> list = new List<int>();
		List<int> list2 = IndexLoad("activeSaveSlotId", new List<int>());
		string[] files = System.IO.Directory.GetFiles(Application.persistentDataPath, "save_*.es3");
		foreach (string text in files)
		{
			try
			{
				string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(text);
				bool flag = int.TryParse(fileNameWithoutExtension.Substring("save_".Length), out var result) && result >= 0 && fileNameWithoutExtension == "save_" + result;
				if ((flag && list2.Contains(result)) || (IsHistoryStem(fileNameWithoutExtension, out var slotId) && list2.Contains(slotId)))
				{
					continue;
				}
				ES3Settings settings = new ES3Settings(text, ES3.Location.File);
				if (ES3.KeyExists("playerStore", settings))
				{
					if (!flag)
					{
						result = NextFreeSlotId(list2);
						string text2 = Path.Combine(Application.persistentDataPath, Slot(result));
						File.Move(text, text2);
						settings = new ES3Settings(text2, ES3.Location.File);
						Debug.Log($"[SaveFiles] Moved non-canonical save {text} to slot {result}");
					}
					SavePreviewData savePreviewData = BuildPreviewFromStore(ReadStoreForPreview(settings), result, AbsolutePath(Slot(result)));
					list2.Add(result);
					IndexSave("preview_" + result, savePreviewData);
					SaveUIManager.UpdateCacheEntry(result, savePreviewData);
					list.Add(result);
					Debug.Log($"[SaveFiles] Registered orphan slot {result} from {text}");
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[SaveFiles] Skipped unreadable save file " + text + ": " + ex.Message);
			}
		}
		if (list.Count > 0)
		{
			IndexSave("activeSaveSlotId", list2);
			int num = list2.Max();
			int num2 = IndexLoad("slotIdGenerator", 0);
			if (num >= num2)
			{
				IndexSave("slotIdGenerator", num + 1);
			}
		}
		return list;
	}

	public static int NextFreeSlotId(List<int> knownActive = null)
	{
		int i;
		for (i = IndexLoad("slotIdGenerator", 0); ES3.FileExists(Slot(i)) || (knownActive != null && knownActive.Contains(i)); i++)
		{
		}
		IndexSave("slotIdGenerator", i + 1);
		return i;
	}

	public static void RegisterSlot(int slotId, SavePreviewData preview)
	{
		List<int> list = IndexLoad("activeSaveSlotId", new List<int>());
		if (!list.Contains(slotId))
		{
			list.Add(slotId);
		}
		IndexSave("activeSaveSlotId", list);
		IndexSave("preview_" + slotId, preview);
		SaveUIManager.UpdateCacheEntry(slotId, preview);
	}

	public static void DeleteSlot(int slotId)
	{
		List<int> list = IndexLoad("activeSaveSlotId", new List<int>());
		list.Remove(slotId);
		IndexSave("activeSaveSlotId", list);
		IndexDeleteKey("preview_" + slotId);
		if (ES3.FileExists(Slot(slotId)))
		{
			ES3.DeleteFile(Slot(slotId));
		}
		List<SaveHistoryEntry> history = LoadHistory(slotId);
		TrimHistory(history, 0);
		SaveHistory(slotId, history);
		SaveUIManager.RemoveCacheEntry(slotId);
	}

	private static PlayerStore ReadStoreForPreview(ES3Settings settings)
	{
		PlayerStore playerStore = (PlayerStore)FormatterServices.GetUninitializedObject(typeof(PlayerStore));
		ES3.LoadInto("playerStore", playerStore, settings);
		return playerStore;
	}

	private static SavePreviewData BuildPreviewFromStore(PlayerStore store, int slotId, string absolutePath)
	{
		DateTime lastSaveDateTime = DateTime.Now;
		try
		{
			if (File.Exists(absolutePath))
			{
				lastSaveDateTime = File.GetLastWriteTime(absolutePath);
			}
		}
		catch
		{
		}
		return new SavePreviewData
		{
			slotId = slotId,
			credit = store.playerCash,
			lastSaveDateTime = lastSaveDateTime,
			startName = NewGameData.GetStartDisplayName(store.startType, store.startScenarioId),
			version = store.saveVersion,
			startType = store.startType,
			startScenarioId = store.startScenarioId,
			startLocale = store.startLocale,
			dayCount = 0
		};
	}
}
