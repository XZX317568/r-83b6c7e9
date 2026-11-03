using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EPOOutline;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Exercises the retained Outliner/OutlineEffect/BlitUtility production path on the GPU.</summary>
public static class IOSOutlineShaderSmoke
{
    private const string Output = "docs/evidence/outline-shaders";
    private static readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
    private static readonly List<string> checks = new List<string>();
    private static readonly List<string> errors = new List<string>();
    [Serializable] private class Report { public string device; public string[] checks; public string[] errors; public string failure; }
    private static T Own<T>(T value) where T : UnityEngine.Object { owned.Add(value); return value; }
    private static void Require(bool ok, string text) { if (!ok) throw new BuildFailedException(text); checks.Add(text); }
    private static void Log(string message, string stack, LogType type) { if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) errors.Add(message); }
    public static void Run()
    {
        if (!Application.isBatchMode) throw new InvalidOperationException("Use a dedicated GPU batch editor.");
        System.IO.Directory.CreateDirectory(Output);
        var report = new Report { device = SystemInfo.graphicsDeviceType + ": " + SystemInfo.graphicsDeviceName };
        Application.logMessageReceived += Log;
        try
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Real GPU available");
            var paths = System.IO.Directory.GetFiles("Assets/Resources/easy performant outline/shaders", "*.shader", SearchOption.AllDirectories);
            Require(paths.Length == 18, "All 18 retained outline shaders present");
            foreach (var path in paths)
            {
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(path.Replace('\\','/'));
                if (shader != null && ShaderUtil.ShaderHasError(shader))
                    foreach (var message in ShaderUtil.GetShaderMessages(shader)) errors.Add(path + ":" + message.line + " " + message.message);
                Require(shader != null && shader.isSupported && !ShaderUtil.ShaderHasError(shader), Path.GetFileName(path) + " imports and is supported");
            }
            Render();
            Require(errors.Count == 0, "Production camera rendering emits no errors");
        }
        catch (Exception ex) { report.failure = ex.ToString(); throw; }
        finally
        {
            Application.logMessageReceived -= Log;
            report.checks = checks.ToArray(); report.errors = errors.ToArray();
            File.WriteAllText(Output + "/report.json", JsonUtility.ToJson(report, true));
            // Destroy scene objects first so their command buffers release before textures.
            foreach (var obj in owned.OfType<GameObject>()) if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            foreach (var obj in owned) if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            owned.Clear(); checks.Clear(); errors.Clear();
        }
    }
    private static Texture2D Capture(Camera camera, string name)
    {
        camera.Render(); camera.Render();
        var active = RenderTexture.active; RenderTexture.active = camera.targetTexture;
        var image = Own(new Texture2D(256, 256, TextureFormat.RGBA32, false, true));
        image.ReadPixels(new Rect(0,0,256,256),0,0); image.Apply(); RenderTexture.active = active;
        File.WriteAllBytes(Output + "/" + name + ".png", image.EncodeToPNG());
        return image;
    }
    private static int Yellow(Texture2D image) => image.GetPixels().Count(c => c.r > 0.2f && c.g > 0.2f && c.b < 0.1f);
    private static int Red(Texture2D image) => image.GetPixels().Count(c => c.r > 0.4f && c.g < 0.1f && c.b < 0.1f);
    private static Sprite Shape()
    {
        var texture = Own(new Texture2D(32,32,TextureFormat.RGBA32,false,true)); texture.filterMode = FilterMode.Point;
        var colors = new Color[1024];
        for (int y=0;y<32;y++) for (int x=0;x<32;x++)
            colors[y*32+x] = x>=4 && x<24 && y>=5 && y<27 && !(x>=12 && x<18 && y>=12 && y<18) ? Color.white : Color.clear;
        texture.SetPixels(colors); texture.Apply();
        return Own(Sprite.Create(texture,new Rect(0,0,32,32),Vector2.one * 0.5f,32,0,SpriteMeshType.FullRect));
    }
    private static void Render()
    {
        var go = Own(new GameObject("Production outline camera"));
        var camera = go.AddComponent<Camera>(); camera.orthographic=true; camera.orthographicSize=1;
        camera.nearClipPlane=0.1f; camera.farClipPlane=10; camera.clearFlags=CameraClearFlags.SolidColor;
        camera.backgroundColor=Color.black; camera.allowHDR=false; camera.allowMSAA=false;
        camera.stereoTargetEye=StereoTargetEyeMask.None;
        var rt = Own(new RenderTexture(256,256,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear)); rt.Create(); camera.targetTexture=rt;
        var outliner = go.AddComponent<Outliner>(); outliner.PrimaryBufferSizeMode=BufferSizeMode.Scaled;
        outliner.PrimaryRendererScale=1; outliner.DilateIterations=1; outliner.BlurIterations=0;
        var subject = Own(new GameObject("Sprite cutout subject")); subject.transform.position=new Vector3(0,0,2);
        var sprite = subject.AddComponent<SpriteRenderer>(); sprite.sprite=Shape(); sprite.color=new Color(0.25f,0.25f,0.25f,1);
        sprite.sharedMaterial=Own(new Material(Shader.Find("Sprites/Default")));
        var outlined = subject.AddComponent<Outlinable>(); outlined.AddAllChildRenderersToRenderingList();
        outlined.OutlineParameters.Color=Color.yellow;
        outliner.enabled=false;
        var baseline=Capture(camera,"01-disabled"); Require(Yellow(baseline)==0,"Disabled outliner leaves no colored border");
        outliner.enabled=true;
        var hard=Capture(camera,"02-cutout-hard");
        Require(Yellow(hard)>300,"Production Outliner draws a yellow border");
        Require(hard.GetPixel(100,100).b>0.1f && hard.GetPixel(100,100).r<0.4f,"Outline stencil preserves the object interior");
        Require(hard.GetPixel(128,128).r<0.01f,"Sprite transparent hole remains open");
        Require(hard.GetPixel(65,128).r<0.01f,"Alpha cutout excludes transparent sprite rectangle");
        outliner.DilateIterations=2;
        var thick=Capture(camera,"03-thicker"); Require(Yellow(thick)>Yellow(hard)+200,"Dilation iterations increase border area");
        outliner.DilateIterations=1; outliner.BlurIterations=1; outliner.BlurType=BlurType.Gaussian5x5;
        var soft=Capture(camera,"04-soft");
        Require(soft.GetPixels().Count(c=>c.r>0.01f && c.r<0.2f && c.b<0.01f)>50,"Gaussian blur produces soft outer coverage");
        outlined.OutlineParameters.BlurShift=0;
        var info=Capture(camera,"05-info-no-blur");
        Require(Yellow(info)>300,"Info-buffer path preserves Interactable's no-blur outline");
        Require(info.GetPixels().Count(c=>c.r>0.01f && c.r<0.2f && c.b<0.01f)<soft.GetPixels().Count(c=>c.r>0.01f && c.r<0.2f && c.b<0.01f),"Per-object zero BlurShift removes soft halo");
        outlined.OutlineParameters.BlurShift=1; outliner.BlurIterations=0;
        // Real front/back rendering against an opaque depth-writing occluder.
        var obstacle = Own(GameObject.CreatePrimitive(PrimitiveType.Quad)); obstacle.transform.position=new Vector3(0.25f,0,1);
        obstacle.transform.localScale=new Vector3(0.5f,1.4f,1);
        var opaque = Own(new Material(Shader.Find("Unlit/Color"))); opaque.color=new Color(0.05f,0.05f,0.05f,1);
        obstacle.GetComponent<Renderer>().sharedMaterial=opaque;
        outlined.RenderStyle=RenderStyle.FrontBack; outlined.FrontParameters.Color=Color.yellow; outlined.BackParameters.Color=Color.red;
        var depth=Capture(camera,"06-depth-front-back");
        Require(Yellow(depth)>100 && Red(depth)>100,"Depth-tested front and occluded back edges have separate colors");
        outlined.FrontParameters.FillPass.Shader=Resources.Load<Shader>("Easy performant outline/Shaders/Fills/ColorFill");
        outlined.FrontParameters.FillPass.SetVector("_PublicColor",new Vector4(0,1,0,0.5f));
        var fill=Capture(camera,"07-color-fill"); Require(fill.GetPixel(100,100).g>fill.GetPixel(100,100).r+0.2f,"Fill stencil colors visible object interior");
        Require(fill.GetPixel(220,220).r<0.01f && fill.GetPixel(220,220).g<0.01f,"Fill does not leak outside target");
        foreach (var style in new[] { "Dots", "Interlaced" })
        {
            outlined.FrontParameters.FillPass.Shader=Resources.Load<Shader>("Easy performant outline/Shaders/Fills/"+style);
            var pattern=Capture(camera,"fill-"+style);
            var region=new List<float>();
            for(int y=88;y<168;y++) for(int x=82;x<108;x++) region.Add(pattern.GetPixel(x,y).g);
            Require(region.Max()-region.Min()>0.1f,style+" fill creates a spatial pattern, not a flat replacement");
        }
        outlined.FrontParameters.FillPass.Shader=Resources.Load<Shader>("Easy performant outline/Shaders/Fills/Fresnel");
        var fresnel=Capture(camera,"fill-Fresnel");
        Require(fresnel.GetPixel(100,100).g>0.6f && fresnel.GetPixel(100,100).r<0.2f,"Fresnel fill uses the face-on inner color");
        outlined.FrontParameters.FillPass.Shader=null;
        obstacle.SetActive(false); outlined.RenderStyle=RenderStyle.Single;
        // An obstacle is represented in the production info buffer, not by a test-only mask.
        obstacle.SetActive(true);
        var blocked=obstacle.AddComponent<Outlinable>(); blocked.AddAllChildRenderersToRenderingList();
        blocked.DrawingMode=OutlinableDrawingMode.Obstacle;
        var masked=Capture(camera,"08-obstacle");
        Require(Yellow(masked)>100 && Yellow(masked)<Yellow(hard)-100,"Info-buffer obstacle suppresses covered edges while retaining visible edges");
        obstacle.SetActive(false);
        // Quality variants are exercised through production command-buffer keywords.
        foreach (var quality in new[] { DilateQuality.High,DilateQuality.Ultra })
        {
            outliner.DilateQuality=quality;
            Require(Yellow(Capture(camera,"quality-"+quality))>300,"Production dilation quality "+quality+" renders");
        }
        foreach (var type in new[] { BlurType.Anisotropic,BlurType.Box,BlurType.Gaussian9x9,BlurType.Gaussian13x13 })
        {
            outliner.BlurIterations=1; outliner.BlurType=type;
            Require(Yellow(Capture(camera,"blur-"+type))>100,"Production blur kernel "+type+" renders");
        }
    }
}
