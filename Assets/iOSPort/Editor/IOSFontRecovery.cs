using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class IOSFontRecovery
{
    private const string Output = "docs/evidence/fonts";
    [Serializable] private class FontInfo
    {
        public string path, mode, source, material, sourceGuid;
        public int width,height,glyphs,characters;
        public string[] atlases, fallbacks, issues;
    }
    [Serializable] private class Report { public FontInfo[] fonts; public string[] changes; }
    private static TMP_FontAsset[] Fonts() => AssetDatabase.FindAssets("t:TMP_FontAsset",new[]{"Assets"})
        .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>).Where(f=>f!=null).ToArray();
    public static void Audit() => WriteReport("audit.json",new string[0]);
    public static void Validate()
    {
        var report=WriteReport("validation.json",new string[0]);
        var issues=report.fonts.SelectMany(f=>f.issues.Select(i=>f.path+": "+i)).ToArray();
        if(issues.Length!=0) throw new BuildFailedException(string.Join("\n",issues));
    }
    private static Report WriteReport(string file, string[] changes)
    {
        System.IO.Directory.CreateDirectory(Output);
        var records=new List<FontInfo>();
        foreach(var font in Fonts())
        {
            var issues=new List<string>(); var atlases=font.atlasTextures ?? new Texture2D[0];
            var names=new List<string>();
            foreach(var atlas in atlases)
            {
                if(atlas==null) { issues.Add("Missing atlas"); names.Add("MISSING"); continue; }
                names.Add(AssetDatabase.GetAssetPath(atlas)+" ["+atlas.width+"x"+atlas.height+", "+atlas.format+"]");
                if(atlas.width!=font.atlasWidth || atlas.height!=font.atlasHeight) issues.Add("Atlas dimensions differ from glyph coordinate space");
                if(font.atlasPopulationMode==AtlasPopulationMode.Dynamic && atlas.format!=TextureFormat.Alpha8)
                    issues.Add("Dynamic SDF atlas is not writable Alpha8: "+atlas.format);
            }
            if(font.material==null) issues.Add("Missing material");
            else if(atlases.Length>0 && font.material.mainTexture!=atlases[0]) issues.Add("Material points to a different atlas");
            if(font.atlasPopulationMode==AtlasPopulationMode.Dynamic && font.sourceFontFile==null) issues.Add("Dynamic font has no source");
            foreach(var glyph in font.glyphTable)
                if(glyph.atlasIndex>=atlases.Length || glyph.glyphRect.x+glyph.glyphRect.width>font.atlasWidth || glyph.glyphRect.y+glyph.glyphRect.height>font.atlasHeight)
                    issues.Add("Glyph outside atlas: "+glyph.index);
            var serialized=new SerializedObject(font);
            records.Add(new FontInfo { path=AssetDatabase.GetAssetPath(font),mode=font.atlasPopulationMode.ToString(),source=AssetDatabase.GetAssetPath(font.sourceFontFile),
                sourceGuid=serialized.FindProperty("m_SourceFontFileGUID").stringValue,material=AssetDatabase.GetAssetPath(font.material),
                width=font.atlasWidth,height=font.atlasHeight,glyphs=font.glyphTable.Count,characters=font.characterTable.Count,
                atlases=names.ToArray(),fallbacks=font.fallbackFontAssetTable?.Where(f=>f!=null).Select(AssetDatabase.GetAssetPath).ToArray(),issues=issues.Distinct().ToArray() });
        }
        var report=new Report {fonts=records.ToArray(),changes=changes};
        File.WriteAllText(Output+"/"+file,JsonUtility.ToJson(report,true));
        return report;
    }
    public static void RepairMissingAtlases()
    {
        var changes=new List<string>();
        // Only these two empty dynamic assets have a missing atlas and an available source.
        Repair("Assets/MonoBehaviour/YujiBoku-Regular SDF.asset","日本語の手書き 0123456789",changes);
        Repair("Assets/Resources/fonts & materials/LiberationSans SDF - Fallback.asset","Fallback 0123456789 € £ …",changes);
        // Restore editor source references from the existing real Font object, not the stale export GUID.
        foreach(var font in Fonts())
        {
            if(font.sourceFontFile==null) continue;
            var source=AssetDatabase.GetAssetPath(font.sourceFontFile);
            var so=new SerializedObject(font);
            so.FindProperty("m_SourceFontFileGUID").stringValue=AssetDatabase.AssetPathToGUID(source);
            so.FindProperty("m_SourceFontFile_EditorRef").objectReferenceValue=font.sourceFontFile;
            so.FindProperty("m_CreationSettings").FindPropertyRelative("sourceFontFileGUID").stringValue=AssetDatabase.AssetPathToGUID(source);
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(font);
            changes.Add("Source identity restored from Font reference: "+AssetDatabase.GetAssetPath(font));
            if(font.atlasPopulationMode!=AtlasPopulationMode.Dynamic) continue;
            foreach(var atlas in font.atlasTextures)
            {
                var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(atlas)) as TextureImporter;
                if(importer==null) continue; // Recovered native texture assets already use Alpha8.
                importer.isReadable=true; importer.sRGBTexture=false; importer.mipmapEnabled=false;
                importer.alphaIsTransparency=false; importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.maxTextureSize=Mathf.NextPowerOfTwo(Mathf.Max(font.atlasWidth,font.atlasHeight));
                foreach(var platform in new[]{"DefaultTexturePlatform","Standalone","iPhone"})
                {
                    var settings=importer.GetPlatformTextureSettings(platform);
                    settings.format=TextureImporterFormat.Alpha8; settings.maxTextureSize=importer.maxTextureSize;
                    settings.textureCompression=TextureImporterCompression.Uncompressed;
                    settings.overridden=platform!="DefaultTexturePlatform";
                    importer.SetPlatformTextureSettings(settings);
                }
                importer.SaveAndReimport();
                changes.Add("Writable full-size dynamic atlas: "+AssetDatabase.GetAssetPath(atlas));
            }
        }
        AssetDatabase.SaveAssets();
        WriteReport("recovery.json",changes.ToArray());
    }
    private static void Repair(string path,string sample,List<string> changes)
    {
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(font==null || font.sourceFontFile==null || font.material==null || font.atlasPopulationMode!=AtlasPopulationMode.Dynamic)
            throw new BuildFailedException("Cannot restore missing dynamic atlas: "+path);
        Texture2D texture=font.atlasTextures.Length==1 ? font.atlasTextures[0] : null;
        // TMP's pre-build clearer writes a native texture asset immediately, but the font's
        // serialized glyph table can remain on disk. Keep these recovered assets coherent.
        var serialized=new SerializedObject(font);
        serialized.FindProperty("m_ClearDynamicDataOnBuild").boolValue=false;
        serialized.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(font);
        if(texture!=null)
        {
            if(texture.width==font.atlasWidth && texture.height==font.atlasHeight) return;
            if(texture.width!=0 || texture.height!=0 || !texture.name.EndsWith("Recovered Atlas"))
                throw new BuildFailedException("Unexpected existing atlas dimensions: "+path);
            font.ClearFontAssetData();
            changes.Add("Repaired TMP build-cleared recovered atlas: "+path);
        }
        else
        {
            if(font.glyphTable.Count!=0 || font.characterTable.Count!=0)
                throw new BuildFailedException("Refuse to replace populated glyph coordinates: "+path);
            // A writable Alpha8 Unity texture asset can grow dynamically on iOS; a compressed PNG cannot.
            texture=new Texture2D(font.atlasWidth,font.atlasHeight,TextureFormat.Alpha8,false,true);
            texture.name=font.name+" Recovered Atlas"; texture.filterMode=FilterMode.Bilinear; texture.wrapMode=TextureWrapMode.Clamp;
            texture.SetPixels32(new Color32[font.atlasWidth*font.atlasHeight]); texture.Apply();
            var atlasPath=Path.GetDirectoryName(path).Replace('\\','/')+"/"+texture.name+".asset";
            if(File.Exists(atlasPath)) throw new BuildFailedException("Recovery destination exists: "+atlasPath);
            AssetDatabase.CreateAsset(texture,atlasPath);
        }
        font.atlasTextures=new[]{texture}; font.material.mainTexture=texture;
        font.material.SetFloat("_TextureWidth",font.atlasWidth); font.material.SetFloat("_TextureHeight",font.atlasHeight);
        font.isMultiAtlasTexturesEnabled=true;
        font.ReadFontAssetDefinition();
        if(!font.TryAddCharacters(sample,out string missing)) throw new BuildFailedException("Source cannot render recovery sample: "+missing);
        EditorUtility.SetDirty(texture); EditorUtility.SetDirty(font); EditorUtility.SetDirty(font.material);
        changes.Add("Rebuilt empty atlas from source at "+font.atlasWidth+"x"+font.atlasHeight+": "+path);
    }
}
