using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    // The port notice is separate from the original game's credits and save slots.
    public static class PortNoticeUI
    {
        public const string AcceptedKey = "portNoticeAcceptedVersion";
        private const int NoticeVersion = 1;
        private static GameObject backdrop;
        private static RectTransform content;
        public static bool IsOpen => backdrop != null;
        public static bool IsAccepted => ES3.Load(AcceptedKey, 0) >= NoticeVersion;

        public static void ShowIfNeeded(Transform canvasRoot)
        {
            if (!PortPlatform.Offline || IsOpen || IsAccepted) return;
            backdrop = new GameObject("PortNotice", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)backdrop.transform;
            rect.SetParent(canvasRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();
            backdrop.GetComponent<Image>().color = new Color(0, 0, 0, .8f);
            content = new GameObject("PortNoticeContent", typeof(RectTransform)).transform as RectTransform;
            content.SetParent(rect, false);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, .5f);
            content.sizeDelta = new Vector2(920, 0);
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            LocalizationSettings.SelectedLocaleChanged += Rebuild;
            Build();
        }

        private static void Rebuild(Locale _) { if (IsOpen) Build(); }

        private static void Build()
        {
            CustomUIBuilder.ClearContainer(content);
            bool zh = LocHelper.GetCurrentLocaleCode().StartsWith("zh", System.StringComparison.OrdinalIgnoreCase);
            var ui = CustomUIManager.Instance.BuildInto(content, true, "port_notice");
            ui.BeginPanel(920, -1, TextAnchor.UpperLeft, 32, 16, "frame");
            ui.AddHeader(zh ? "iPad 移植说明" : "iPad port notice", "title");
            Format(ui.Last, 32, TextAlignmentOptions.Center);
            ui.AddSeparator();
            Label(ui, "credit", zh ? "非官方 iPad 移植与触控适配：海森堡" : "Unofficial iPad port and touch adaptation: Heisenberg (海森堡)", 26);
            Label(ui, "original", zh
                ? "原作开发：Questing Goose Studio　｜　发行：tinyBuild\n游戏内容及相关权利归各自权利人所有。"
                : "Original developer: Questing Goose Studio | Publisher: tinyBuild\nGame content and related rights belong to their respective rights holders.", 22);
            Label(ui, "free", zh ? "本移植版免费，仅供个人学习与交流，请勿用于商业用途。"
                : "This port is free of charge, for personal learning and discussion. Please do not use it commercially.", 24);
            Label(ui, "support", zh ? "请支持正版！在 Steam 购买原作，支持开发团队持续创作。\nhttps://store.steampowered.com/app/4348910/"
                : "Please support the original game and its creators by buying it on Steam.\nhttps://store.steampowered.com/app/4348910/", 24);
            Label(ui, "takedown", zh ? "侵删：如权利人认为相关内容涉及侵权，请联系海森堡，我会及时核实并下架相关内容。"
                : "Rights holders: please contact Heisenberg with any infringement concerns. I will promptly review the request and remove the relevant content.", 22);
            Label(ui, "contact", (zh ? "联系方式：" : "Contact: ") + "l3123109756@gmail.com", 24);
            ui.BeginRow(0, TextAnchor.MiddleCenter).AddFlexibleSpace();
            ui.AddButton(zh ? "我知道了，进入游戏" : "Continue to game", Accept, "continue");
            ui.Last.SetFixedWidth(360).SetPreferredSize(360, 64);
            Format(ui.Last, 26, TextAlignmentOptions.Center);
            ui.AddFlexibleSpace().End().End();
            Canvas.ForceUpdateCanvases();
            CustomUIBuilder.RebuildLayout(content);
        }

        private static void Label(CustomUIBuilder ui, string id, string text, float size)
        {
            ui.AddLabel(text, id);
            Format(ui.Last, size, TextAlignmentOptions.TopLeft);
        }

        private static void Format(CustomUIElement element, float size, TextAlignmentOptions alignment)
        {
            element.text.fontSize = size;
            element.text.enableAutoSizing = false;
            element.text.enableWordWrapping = true;
            element.text.alignment = alignment;
        }

        private static void Accept()
        {
            ES3.Save(AcceptedKey, NoticeVersion);
            LocalizationSettings.SelectedLocaleChanged -= Rebuild;
            Object.Destroy(backdrop);
            backdrop = null;
            content = null;
        }
    }
}
