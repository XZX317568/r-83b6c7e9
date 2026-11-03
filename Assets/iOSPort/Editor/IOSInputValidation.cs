using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor.Build;
using UnityEngine;
using Newtonsoft.Json;

public static class IOSInputValidation
{
    public static void Validate()
    {
        var files = System.IO.Directory.GetFiles("Assets/Scripts/Assembly-CSharp", "*.cs", SearchOption.AllDirectories);
        var consumers = files.Where(path => Regex.IsMatch(File.ReadAllText(path), @"(?<![\w.])Input\.")).ToArray();
        foreach (var file in consumers)
            if (!File.ReadAllText(file).Contains("using Input = ProbablyStolen.Port.PortInput;"))
                throw new BuildFailedException("Raw game input bypass: " + file);
        foreach (var file in System.IO.Directory.GetFiles("Assets/iOSPort", "*.cs", SearchOption.AllDirectories))
            if (Regex.IsMatch(File.ReadAllText(file), @"\bclass\s+Input\b"))
                throw new BuildFailedException("Forbidden global Input shadow: " + file);
        var bridge = File.ReadAllText("Assets/iOSPort/Scripts/TouchInputBridge.cs");
        if (!bridge.Contains("RawInput.simulateMouseWithTouches = false") || !bridge.Contains("module.inputOverride = adapter"))
            throw new BuildFailedException("Touch bridge must own simulation and UGUI inputOverride");
        System.IO.Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/input-consumers.json", JsonConvert.SerializeObject(new {
            unity = Application.unityVersion, count = consumers.Length,
            consumers = consumers.Select(p => p.Replace('\\', '/')), hardwareVerified = false
        }, Formatting.Indented));
    }
}
