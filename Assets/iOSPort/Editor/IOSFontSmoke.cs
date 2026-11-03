using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class IOSFontSmoke
{
    private const string Output="docs/evidence/fonts";
    private static readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    private static readonly Dictionary<TMP_FontAsset,TMP_FontAsset> copies=new Dictionary<TMP_FontAsset,TMP_FontAsset>();
    private static readonly List<string> checks=new List<string>();
    [Serializable] private class Report { public string device,failure; public string[] checks; }
    private static T Own<T>(T value) where T:UnityEngine.Object { owned.Add(value);return value; }
    private static void Require(bool ok,string message) { if(!ok)throw new BuildFailedException(message); checks.Add(message); }
    // Exercise original font data without baking test strings into production assets on Editor exit.
    private static TMP_FontAsset Copy(TMP_FontAsset source)
    {
        if(copies.TryGetValue(source,out var existing))return existing;
        var font=Own(UnityEngine.Object.Instantiate(source)); copies.Add(source,font);
        font.atlasTextures=source.atlasTextures.Select(a=>Own(UnityEngine.Object.Instantiate(a))).ToArray();
        font.material=Own(UnityEngine.Object.Instantiate(source.material)); font.material.mainTexture=font.atlasTextures[0];
        font.fallbackFontAssetTable=source.fallbackFontAssetTable.Where(f=>f!=null).Select(Copy).ToList();
        font.ReadFontAssetDefinition();return font;
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use a dedicated GPU editor");
        System.IO.Directory.CreateDirectory(Output);
        var report=new Report{device=SystemInfo.graphicsDeviceType+": "+SystemInfo.graphicsDeviceName};
        try
        {
            Require(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null,"Real GPU available");
            var loader=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Localization/FontLoader.prefab").GetComponent<FontLoader>();
            var camera=Own(new GameObject("Font smoke camera")).AddComponent<Camera>();
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(0.045f,0.055f,0.075f,1);
            camera.orthographic=true;camera.orthographicSize=384;camera.nearClipPlane=0.1f;camera.farClipPlane=100;
            camera.targetTexture=Own(new RenderTexture(1024,768,24,RenderTextureFormat.ARGB32));camera.targetTexture.Create();
            var canvas=Own(new GameObject("Font smoke canvas",typeof(RectTransform))).AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
            foreach(var code in new[]{"en","zh-Hans"})
            {
                var locale=Own(Locale.CreateLocale(code)); var texts=new List<TextMeshProUGUI>();
                int row=0;
                foreach(FontLoader.FontRole role in Enum.GetValues(typeof(FontLoader.FontRole)))
                {
                    var selected=loader.GetFontByRole(role,locale);Require(selected!=null,code+" "+role+" resolves through FontLoader");
                    var font=Copy(selected);
                    string plain=code=="en"?"Open! Items: 123, Price: 456.":"深空当铺：欢迎光临！物品 123，价格 456。保存进度";
                    Require(font.HasCharacters(plain,out uint[] missing,true,true),code+" "+role+" covers sample: "+string.Join(",",missing??new uint[0]));
                    var text=Text(canvas.transform,font,plain,32,-20-row*58,960,50);
                    text.text=code=="en"?plain.Replace("123","<color=#E9CC82><b>123</b></color>"):plain.Replace("保存进度","<color=#E9CC82><b>保存进度</b></color>");
                    texts.Add(text);row++;
                }
                Canvas.ForceUpdateCanvases();
                foreach(var text in texts) { text.ForceMeshUpdate();Require(text.textInfo.characterCount>20 && text.textInfo.meshInfo[0].vertexCount>0,"TMP generated glyph geometry: "+text.font.name); }
                Capture(camera,"roles-"+code);
                foreach(var text in texts) UnityEngine.Object.DestroyImmediate(text.gameObject);
            }
            // Both rebuilt atlases must add glyphs not in their recovery seed.
            foreach(var pair in new[]{new[]{"Assets/MonoBehaviour/YujiBoku-Regular SDF.asset","天地玄黄 宇宙洪荒"},new[]{"Assets/Resources/fonts & materials/LiberationSans SDF - Fallback.asset","Bonjour Grüße Ω"}})
            {
                var font=Copy(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(pair[0]));int before=font.characterTable.Count;
                Require(font.TryAddCharacters(pair[1],out string missing),"Rebuilt dynamic source adds characters: "+font.name+" "+missing);
                Require(font.characterTable.Count>before,"New glyphs written into recovered atlas: "+font.name);
            }
            // Imported Chinese atlas must support additions, not merely display exported glyphs.
            var chinese=Copy(loader.simplifiedChineseFont);var count=chinese.characterTable.Count;
            Require(chinese.TryAddCharacters("麒麟翡翠璀璨",out string absent),"Chinese source dynamically renders additional glyphs: "+absent);
            Require(chinese.characterTable.Count>count,"Chinese dynamic atlas grows beyond its exported glyph set");
            // A real fallback chain and masked UI child use TMP/UGUI, not an alternate text renderer.
            var latin=Copy(AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/fonts & materials/LiberationSans SDF.asset"));
            latin.fallbackFontAssetTable.Add(chinese);
            var fallback=Text(canvas.transform,latin,"Fallback 中文 0123 <b>Bold</b>",36,-45,920,60);
            fallback.ForceMeshUpdate();
            Require(fallback.textInfo.characterInfo.Any(c=>c.character=='中' && c.fontAsset==chinese),"TMP selects the Chinese fallback glyph asset");
            var panel=Own(new GameObject("RectMask clipping",typeof(RectTransform),typeof(RectMask2D)));panel.transform.SetParent(canvas.transform,false);
            var rect=(RectTransform)panel.transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(32,-170);rect.sizeDelta=new Vector2(470,80);
            var clipped=Text(panel.transform,chinese,"裁剪测试：文字不应超出边界。 1234567890",42,-10,950,70);
            clipped.outlineWidth=0.25f;clipped.outlineColor=Color.red;
            clipped.fontMaterial.EnableKeyword("OUTLINE_ON");clipped.ForceMeshUpdate();
            var maskImage=Capture(camera,"fallback-outline-clipping");
            Require(maskImage.GetPixels().Count(c=>c.r>0.5f && c.g<0.3f && c.b<0.3f)>50,"TMP outline produces red edge pixels");
            Require(maskImage.GetPixels(510,510,450,90).All(c=>c.r<0.2f),"RectMask2D clips the overflowing text and outline");
        }
        catch(Exception ex){report.failure=ex.ToString();throw;}
        finally
        {
            report.checks=checks.ToArray();File.WriteAllText(Output+"/smoke.json",JsonUtility.ToJson(report,true));
            foreach(var go in owned.OfType<GameObject>())if(go!=null)UnityEngine.Object.DestroyImmediate(go);
            foreach(var obj in owned)if(obj!=null)UnityEngine.Object.DestroyImmediate(obj);
            owned.Clear();copies.Clear();checks.Clear();
        }
    }
    private static TextMeshProUGUI Text(Transform parent,TMP_FontAsset font,string value,float size,float y,float width,float height)
    {
        var go=Own(new GameObject("Font line",typeof(RectTransform)));go.transform.SetParent(parent,false);
        var text=go.AddComponent<TextMeshProUGUI>();text.font=font;text.fontSize=size;text.color=Color.white;text.text=value;
        text.enableWordWrapping=false;text.overflowMode=TextOverflowModes.Overflow;
        var rt=text.rectTransform;rt.anchorMin=rt.anchorMax=new Vector2(0,1);rt.pivot=new Vector2(0,1);
        rt.anchoredPosition=new Vector2(32,y);rt.sizeDelta=new Vector2(width,height);return text;
    }
    private static Texture2D Capture(Camera camera,string name)
    {
        Canvas.ForceUpdateCanvases();camera.Render();
        var old=RenderTexture.active;RenderTexture.active=camera.targetTexture;
        var image=Own(new Texture2D(1024,768,TextureFormat.RGBA32,false));image.ReadPixels(new Rect(0,0,1024,768),0,0);image.Apply();RenderTexture.active=old;
        File.WriteAllBytes(Output+"/"+name+".png",image.EncodeToPNG());
        Require(image.GetPixels().Count(c=>c.r>0.5f && c.g>0.5f)>500,"GPU contains visible rendered text: "+name);
        return image;
    }
}
