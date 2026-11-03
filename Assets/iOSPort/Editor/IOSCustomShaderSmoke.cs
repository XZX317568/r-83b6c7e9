using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using IO = System.IO;

/// <summary>GPU checks of production materials and ScratchInput.DrawPixel, not replacement shaders.</summary>
public static class IOSCustomShaderSmoke
{
    private const string Output = "docs/evidence/custom-shaders";
    private static readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    private static readonly List<string> checks = new List<string>();
    [Serializable] private class Report { public string graphicsDevice; public string[] checks; public string error; }
    private static T Own<T>(T obj) where T : UnityEngine.Object { owned.Add(obj); return obj; }
    private static void Require(bool condition, string message) { if (!condition) throw new BuildFailedException(message); checks.Add(message); }

    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Run GPU checks in a dedicated batch editor.");
        IO.Directory.CreateDirectory(Output);
        var report = new Report { graphicsDevice = SystemInfo.graphicsDeviceType + ": " + SystemInfo.graphicsDeviceName };
        var active = RenderTexture.active;
        float guiZTest = Shader.GetGlobalFloat("unity_GUIZTestMode");
        try
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Graphics device is available (not -nographics)");
            Shader.SetGlobalFloat("unity_GUIZTestMode", (float)CompareFunction.Always);
            foreach (string path in new[] { "Emporium_ScratchBrushPixel", "UI_ScratchReveal", "UI_Grayscale", "Sprites_SolidBlend", "QFSW_Blur" })
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Shader/" + path + ".shader");
                Require(shader != null && !ShaderUtil.ShaderHasError(shader) && shader.isSupported, path + " imports and is supported");
            }
            Scratch();
            Grayscale();
            SolidBlend();
            Blur();
            Debug.Log("[iOSPort] Custom Shader GPU checks passed: " + checks.Count);
        }
        catch (Exception exception) { report.error = exception.ToString(); throw; }
        finally
        {
            report.checks = checks.ToArray();
            File.WriteAllText(Output + "/report.json", JsonUtility.ToJson(report, true));
            RenderTexture.active = active;
            Shader.SetGlobalFloat("unity_GUIZTestMode", guiZTest);
            foreach (var obj in owned) if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            owned.Clear(); checks.Clear();
        }
    }

    private static Material Material(string name) => Own(new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/Material/" + name + ".mat")));
    private static RenderTexture Target(int size = 56)
    {
        var rt = Own(new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear));
        rt.filterMode = FilterMode.Point; rt.Create(); return rt;
    }
    private static Texture2D Read(RenderTexture target, string file = null)
    {
        var old = RenderTexture.active; RenderTexture.active = target;
        var image = Own(new Texture2D(target.width, target.height, TextureFormat.RGBA32, false, true));
        image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply(); RenderTexture.active = old;
        if (file != null) File.WriteAllBytes(Output + "/" + file + ".png", image.EncodeToPNG());
        return image;
    }
    private static Texture2D Draw(Material material, string file)
    {
        var rt = Target(); var old = RenderTexture.active; RenderTexture.active = rt;
        GL.Clear(true, true, Color.clear); GL.PushMatrix(); GL.LoadOrtho();
        if (!material.SetPass(0)) throw new BuildFailedException("Cannot bind material " + material.name);
        GL.Begin(GL.QUADS); GL.Color(Color.white);
        GL.TexCoord2(0,0); GL.Vertex3(0,0,0);
        GL.TexCoord2(1,0); GL.Vertex3(1,0,0);
        GL.TexCoord2(1,1); GL.Vertex3(1,1,0);
        GL.TexCoord2(0,1); GL.Vertex3(0,1,0);
        GL.End(); GL.PopMatrix(); RenderTexture.active = old;
        return Read(rt, file);
    }
    private static Texture2D Pattern()
    {
        var texture = Own(new Texture2D(56, 56, TextureFormat.RGBA32, false, true));
        texture.filterMode = FilterMode.Point;
        var pixels = new Color[56 * 56];
        for (int y = 0; y < 56; y++) for (int x = 0; x < 56; x++)
            pixels[y * 56 + x] = y < 4 ? Color.clear : ((x / 7 + y / 7) % 2 == 0 ? Color.red : Color.blue);
        texture.SetPixels(pixels); texture.Apply(); return texture;
    }
    private static void Scratch()
    {
        var target = Target(); var old = RenderTexture.active; RenderTexture.active = target; GL.Clear(true, true, Color.black); RenderTexture.active = old;
        var brush = Material("ScratchBrush_Mat");
        var go = Own(new GameObject("Scratch production renderer check")); go.SetActive(false);
        var scratch = go.AddComponent<ScratchInput>();
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(ScratchInput).GetField("mask", flags).SetValue(scratch, target);
        typeof(ScratchInput).GetField("brushMaterialInstance", flags).SetValue(scratch, brush);
        var draw = typeof(ScratchInput).GetMethod("DrawPixel", flags);
        foreach (var point in new[] { new Vector2Int(12,12), new Vector2Int(43,12), new Vector2Int(12,43), new Vector2Int(43,43) })
        {
            draw.Invoke(scratch, new object[] { point.x, point.y });
            Require(Read(target).GetPixel(point.x, 55 - point.y).r > 0.5f, "Production brush reaches " + point + " with top-left game coordinates");
        }
        var mask = Read(target, "scratch-mask");
        Require(mask.GetPixel(12,43).r > 0.5f && mask.GetPixel(27,27).r < 0.01f, "New scratches preserve previous marks and do not expose untouched pixels");
        var reveal = Material("ScratchReveal_Mat"); reveal.SetTexture("_MaskTex", target);
        Draw(reveal, "scratch-production-partial");
        reveal.SetTexture("_CoverTex", Texture2D.whiteTexture); reveal.SetTexture("_MainTex", Texture2D.blackTexture);
        var partial = Draw(reveal, "scratch-numeric-partial");
        Require(partial.GetPixel(12,43).r < 0.5f && partial.GetPixel(27,27).r > 0.99f, "Scratch reveal uses mask instead of revealing the whole ticket");
        scratch.RevealAll(); Require(Read(target).GetPixels().All(c => c.r > 0.99f), "Production RevealAll clears the entire mask to white");
        scratch.ResetScratch(); Require(Read(target).GetPixels().All(c => c.r < 0.01f), "Production ResetScratch clears the entire mask to black");
    }
    private static void Grayscale()
    {
        var material = Material("GrayscaleMaterial"); material.mainTexture = Pattern();
        material.SetFloat("_GrayscaleAmount", 0); var color = Draw(material, "grayscale-off");
        material.SetFloat("_GrayscaleAmount", 1); var gray = Draw(material, "grayscale-on");
        Color a = color.GetPixel(10,10), b = gray.GetPixel(10,10);
        Require(a.r > 0.9f && a.g < 0.01f && Mathf.Abs(b.r-b.g) < 0.01f && Mathf.Abs(b.r-b.b) < 0.01f && b.r > 0.1f, "Grayscale amount 0 preserves color and 1 produces luminance");
        Require(gray.GetPixel(10,1).a < 0.01f, "Grayscale retains transparent pixels");
        material.EnableKeyword("UNITY_UI_CLIP_RECT"); material.SetVector("_ClipRect", new Vector4(0,0,0.5f,1));
        var clipped = Draw(material, "grayscale-clipped");
        Require(clipped.GetPixel(40,20).a < 0.01f && clipped.GetPixel(10,20).a > 0.99f, "UI rectangle clipping is respected");
    }
    private static void SolidBlend()
    {
        var material = Material("ClientSolidBlend"); material.mainTexture = Pattern();
        material.SetFloat("_SolidBlend", 0); var normal = Draw(material, "client-texture");
        material.SetFloat("_SolidBlend", 1); var silhouette = Draw(material, "client-silhouette");
        var expected = material.GetColor("_SolidColor"); var actual = silhouette.GetPixel(10,10);
        Require(normal.GetPixel(10,10).r > 0.9f && Mathf.Abs(actual.r-expected.r) < 0.02f && Mathf.Abs(actual.b-expected.b) < 0.02f, "Client solid blend restores texture at 0 and the configured silhouette at 1");
        Require(silhouette.GetPixel(10,1).a < 0.01f, "Client silhouette preserves sprite transparency");
    }
    private static void Blur()
    {
        var cameraGo = Own(new GameObject("Blur capture camera")); var camera = cameraGo.AddComponent<Camera>();
        camera.orthographic = true; camera.orthographicSize = 1; camera.aspect = 1;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
        camera.nearClipPlane = 0.1f; camera.farClipPlane = 10; camera.targetTexture = Target();
        var background = Own(GameObject.CreatePrimitive(PrimitiveType.Quad)); background.transform.position = new Vector3(0,0,2); background.transform.localScale = Vector3.one * 2;
        var bg = Own(new Material(Shader.Find("Unlit/Texture"))); bg.mainTexture = Pattern(); background.GetComponent<Renderer>().sharedMaterial = bg;
        var panel = Own(GameObject.CreatePrimitive(PrimitiveType.Quad)); panel.transform.position = new Vector3(0,0,1); panel.transform.localScale = Vector3.one * 2;
        var blur = Material("Blur Panel"); blur.SetColor("_Color", Color.white); blur.SetColor("_OverlayColor", Color.clear); panel.GetComponent<Renderer>().sharedMaterial = blur;
        blur.SetFloat("_Radius", 0); camera.Render(); var sharp = Read(camera.targetTexture, "blur-off");
        blur.SetFloat("_Radius", 3); camera.Render(); var soft = Read(camera.targetTexture, "blur-on");
        int mixedSharp = sharp.GetPixels().Count(c => c.r > 0.05f && c.b > 0.05f);
        int mixedSoft = soft.GetPixels().Count(c => c.r > 0.05f && c.b > 0.05f);
        Require(mixedSoft > mixedSharp + 200, "Actual camera GrabPass increases mixed edge pixels at nonzero blur radius");
    }
}
