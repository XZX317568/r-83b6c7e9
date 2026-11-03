using System;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

public static class IOSLootValidation
{
    [MenuItem("Tools/iOS Port/Validate Recovered Loot")]
    public static void Validate()
    {
        var report = JObject.Parse(File.ReadAllText("docs/evidence/loot-recovery.json"));
        int count = 0, entries = 0;
        foreach (var row in report["assets"])
        {
            var asset = AssetDatabase.LoadMainAssetAtPath((string)row["assetPath"]);
            if (asset == null || asset.GetType().Name != (string)row["type"])
                throw new BuildFailedException("Missing recovered loot asset: " + row["assetPath"]);
            using (var serialized = new SerializedObject(asset))
                Check(serialized.FindProperty((string)row["field"]), row["data"], asset.name);
            count++;
            entries += row["data"]["m_ProbabilityItems"].Count();
        }
        var allLoot = AssetDatabase.FindAssets("t:LootTable").Concat(AssetDatabase.FindAssets("t:TableGroup")).Distinct().ToArray();
        if (count != (int)report["assetCount"] || allLoot.Length != count || entries != (int)report["itemCount"])
            throw new BuildFailedException("Recovered loot inventory differs from the original data");
        System.IO.Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/loot-validation.json", new JObject {
            ["unity"] = Application.unityVersion, ["assets"] = count, ["entries"] = entries,
            ["allSerializedFieldsMatchOriginal"] = true, ["errors"] = new JArray()
        }.ToString());
        Debug.Log("[iOSPort] Original loot preserved: " + count + " assets / " + entries + " entries");
    }

    private static void Check(SerializedProperty property, JToken expected, string path)
    {
        if (property == null) throw new BuildFailedException("Missing loot field: " + path);
        if (property.propertyType == SerializedPropertyType.AnimationCurve)
        {
            var curve = property.animationCurveValue;
            var keys = (JArray)expected["m_Curve"];
            // Serialized infinity mode 2 is constant extrapolation; the public
            // WrapMode API names this ClampForever (8), not Loop (2).
            Require(curve.keys.Length == keys.Count && (int)expected["m_PreInfinity"] == 2 &&
                (int)expected["m_PostInfinity"] == 2 && curve.preWrapMode == WrapMode.ClampForever &&
                curve.postWrapMode == WrapMode.ClampForever, path);
            for (int i = 0; i < keys.Count; i++)
            {
                var key = curve.keys[i]; var source = keys[i];
                Require(key.time == (float)source["time"] && key.value == (float)source["value"] &&
                    key.inTangent == (float)source["inSlope"] && key.outTangent == (float)source["outSlope"] &&
                    key.inWeight == (float)source["inWeight"] && key.outWeight == (float)source["outWeight"] &&
                    (int)key.weightedMode == (int)source["weightedMode"], path + "[" + i + "]");
            }
        }
        else if (property.propertyType == SerializedPropertyType.ObjectReference)
        {
            if ((long)expected["fileID"] == 0) Require(property.objectReferenceValue == null, path);
            else Require(property.objectReferenceValue != null &&
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(property.objectReferenceValue, out string guid, out long fileId) &&
                guid == (string)expected["guid"] && fileId == (long)expected["fileID"], path);
        }
        else if (expected is JArray array)
        {
            Require(property.isArray && property.arraySize == array.Count, path);
            for (int i = 0; i < array.Count; i++) Check(property.GetArrayElementAtIndex(i), array[i], path + "[" + i + "]");
        }
        else if (expected is JObject obj)
        {
            foreach (var field in obj.Properties()) Check(property.FindPropertyRelative(field.Name), field.Value, path + "." + field.Name);
        }
        else
        {
            switch (property.propertyType)
            {
                case SerializedPropertyType.Boolean: Require(property.boolValue == ((int)expected != 0), path); break;
                case SerializedPropertyType.Float: Require(property.floatValue == (float)expected, path); break;
                case SerializedPropertyType.String: Require(property.stringValue == (string)expected, path); break;
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.Enum: Require(property.longValue == (long)expected, path); break;
                default: throw new BuildFailedException("Unsupported loot property check: " + path + " " + property.propertyType);
            }
        }
    }

    private static void Require(bool valid, string path)
    {
        if (!valid) throw new BuildFailedException("Recovered loot differs from original: " + path);
    }
}
