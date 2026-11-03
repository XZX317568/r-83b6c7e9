using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build;
using UnityEngine;

public static class IOSAddressablesConfig
{
    public static string LocalBuildPathValue => AddressableAssetSettings.kLocalBuildPathValue;
    public static string LocalLoadPathValue => AddressableAssetSettings.kLocalLoadPathValue;

    [MenuItem("Tools/iOS Port/Fix Addressables Paths")]
    public static void FixAddressablesPathsMenu() { FixAddressablesPaths(); }

    public static bool FixAddressablesPaths()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            throw new BuildFailedException("Addressables settings missing. Complete localization/group reconstruction first.");
        if (string.IsNullOrEmpty(settings.profileSettings.GetProfileName(settings.activeProfileId)) ||
            string.IsNullOrEmpty(settings.profileSettings.GetVariableId(AddressableAssetSettings.kLocalBuildPath)) ||
            string.IsNullOrEmpty(settings.profileSettings.GetVariableId(AddressableAssetSettings.kLocalLoadPath)))
            throw new BuildFailedException("Active Addressables profile or default path variables are missing.");
        settings.profileSettings.SetValue(settings.activeProfileId, AddressableAssetSettings.kLocalBuildPath, LocalBuildPathValue);
        settings.profileSettings.SetValue(settings.activeProfileId, AddressableAssetSettings.kLocalLoadPath, LocalLoadPathValue);
        if (settings.profileSettings.GetValueByName(settings.activeProfileId, AddressableAssetSettings.kLocalBuildPath) != LocalBuildPathValue ||
            settings.profileSettings.GetValueByName(settings.activeProfileId, AddressableAssetSettings.kLocalLoadPath) != LocalLoadPathValue)
            throw new BuildFailedException("Addressables path settings did not persist.");
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
        return true;
    }

    public static void BuildContent()
    {
        FixAddressablesPaths();
        AddressableAssetSettings.BuildPlayerContent(out var result);
        if (result == null || !string.IsNullOrEmpty(result.Error))
            throw new BuildFailedException("Addressables content build failed: " + (result == null ? "no result" : result.Error));
        Debug.Log("[iOSPort] Addressables content built for " + EditorUserBuildSettings.activeBuildTarget);
    }
}
