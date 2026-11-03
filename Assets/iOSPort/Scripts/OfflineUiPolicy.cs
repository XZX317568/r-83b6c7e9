using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ProbablyStolen.Port
{
    internal static class OfflineUiPolicy
    {
        private static readonly HashSet<string> ExternalActions = new HashSet<string> {
            "DiscordLink", "OnWishlistLink", "OnSurveyLink", "OnCreatorLink", "OnPrivacyPolicyClick",
            "OnJoinDemoClick", "OnDemoLink", "OnDiscordClicked", "OnWishListClicked", "OnFeedbackClicked"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Install()
        {
            SceneManager.sceneLoaded -= Apply;
            if (PortPlatform.Offline) SceneManager.sceneLoaded += Apply;
        }

        private static void Apply(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            foreach (var button in root.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                var target = button.onClick.GetPersistentTarget(i);
                if ((target is MainMenuUIController || target is EscapeUIManager) &&
                    ExternalActions.Contains(button.onClick.GetPersistentMethodName(i)))
                    button.interactable = false;
            }
        }
    }
}
