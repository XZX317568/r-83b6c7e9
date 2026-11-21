// Static port of ShowItemNames (物品名称常显) v2.4.10, author: ZhiGeBaiShui.
// Source: Mods/物品名称常显/ShowItemNames.dll, decompiled via ilspycmd into Port.cs.
// Harmony patches replaced by direct static calls injected by tools/BundledModHooks.
using System;
using UnityEngine;

namespace ProbablyStolen.Port.BundledMods.ShowItemNames
{
    internal static class StaticPort
    {
        internal const string Id = "ShowItemNames";
        internal static LoadedMod Mod { get; private set; }
        internal static bool Enabled => Mod != null && Mod.IsEnabled;

        internal static void Initialize()
        {
            if (!ProbablyStolen.Port.PortPlatform.Offline || Mod != null) return;
            var manifest = new ModManifest {
                ID = Id, Name = "物品名称常显 / Show Item Names", Author = "ZhiGeBaiShui",
                ModVersion = "2.4.10",
                Description = "蓝色标签打印机命名可视化：物品常显自定义名，F10 设置。",
                GameVersions = new System.Collections.Generic.List<string> { "0.46" }
            };
            var entry = new global::ShowItemNames.ModEntry();
            Mod = new LoadedMod { Manifest = manifest, Instance = entry,
                Assembly = typeof(StaticPort).Assembly,
                Source = ModSource.Local, TrustState = ModTrustState.Match,
                TrustNote = "Statically bundled decompiled source; no runtime patching" };
            entry.Init(manifest);
            // Bundle the mod's own Localization/*.csv so ModHelper.GetLocalized resolves
            // real zh/en strings instead of echoing keys. Source: Mods/物品名称常显/Localization/.
            Mod.Localization["en"] = new System.Collections.Generic.Dictionary<string, string> {
                { "ui_title", "Show Item Names" },
                { "opt_show", "Show the printed name on the item" },
                { "opt_position", "Name position" },
                { "pos_bottom", "Bottom" },
                { "pos_top", "Top" },
                { "pos_middle", "Middle" },
                { "opt_text_color", "Name colour" },
                { "opt_plate_color", "Plate colour" },
                { "opt_font", "Name size" },
                { "opt_plate_alpha", "Plate darkness" },
                { "opt_hotkey", "Hotkey" },
                { "hotkey_reset", "Reset" },
                { "press_key", "Press a key..." },
                { "save_close", "Save and close" },
                { "color_white", "White" },
                { "color_cream", "Cream" },
                { "color_amber", "Amber" },
                { "color_green", "Green" },
                { "color_cyan", "Cyan" },
                { "color_blue", "Blue" },
                { "color_red", "Red" },
                { "color_black", "Black" },
                { "plate_black", "Black" },
                { "plate_navy", "Navy" },
                { "plate_brown", "Brown" },
                { "plate_forest", "Forest" },
                { "plate_purple", "Purple" },
                { "plate_wine", "Wine" },
                { "plate_cream", "Cream" },
                { "plate_none", "None" },
                { "style_title", "Label look" },
                { "style_position", "Name position" },
                { "style_font", "Font" },
                { "style_size", "Name size" },
                { "style_alpha", "Plate darkness" },
                { "style_reset", "Reset item" },
                { "font_default", "Default font" },
                { "font_display", "Lubrifont" },
                { "close", "Close" },
                { "lock_suffix", "[Lock]" },
                { "lock_badge", "Lock" },
                { "page_badge", "P" },
            };
            Mod.Localization["zh"] = new System.Collections.Generic.Dictionary<string, string> {
                { "ui_title", "物品名称常显" },
                { "opt_show", "在物品上显示名称" },
                { "opt_position", "名称位置" },
                { "pos_bottom", "底部" },
                { "pos_top", "顶部" },
                { "pos_middle", "中间" },
                { "opt_text_color", "字体颜色" },
                { "opt_plate_color", "背景颜色" },
                { "opt_font", "名称大小" },
                { "opt_plate_alpha", "底色深浅" },
                { "opt_hotkey", "快捷键" },
                { "hotkey_reset", "重置" },
                { "press_key", "请按键…" },
                { "save_close", "保存并关闭" },
                { "color_white", "白色" },
                { "color_cream", "米白" },
                { "color_amber", "琥珀" },
                { "color_green", "浅绿" },
                { "color_cyan", "青色" },
                { "color_blue", "浅蓝" },
                { "color_red", "红色" },
                { "color_black", "黑色" },
                { "plate_black", "黑" },
                { "plate_navy", "深蓝" },
                { "plate_brown", "深棕" },
                { "plate_forest", "深绿" },
                { "plate_purple", "紫" },
                { "plate_wine", "深红" },
                { "plate_cream", "米色" },
                { "plate_none", "无色" },
                { "style_title", "标签外观" },
                { "style_position", "名称位置" },
                { "style_font", "字体样式" },
                { "style_size", "字体大小" },
                { "style_alpha", "底色深浅" },
                { "style_reset", "恢复默认" },
                { "font_default", "默认字体" },
                { "font_display", "Lubrifont" },
                { "close", "关闭" },
                { "lock_suffix", "[锁]" },
                { "lock_badge", "锁" },
                { "page_badge", "分" },
            };
            Mod.Localization["zh-Hans"] = Mod.Localization["zh"];
            Mod.Localization["zh-Hant"] = Mod.Localization["zh"];
            ModLoader.RegisterBundledMod(Mod);
            SetEnabled(ModLoader.EnabledMods.Contains(Id));
            Debug.Log("[iOSPort] Static ShowItemNames registered; enabled=" + Enabled);
        }

        internal static void SetEnabled(bool enabled)
        {
            if (Mod == null || Mod.IsEnabled == enabled) return;
            Mod.LoadError = null;
            if (!enabled)
            {
                Mod.IsEnabled = false;
                Mod.Instance.OnDisable();
                return;
            }
            Mod.IsEnabled = true;
            try { Mod.Instance.OnEnable(); }
            catch (Exception ex) { Mod.IsEnabled = false; Mod.LoadError = ex.ToString(); throw; }
        }
    }
}
