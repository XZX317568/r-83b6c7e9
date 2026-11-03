using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class CreditsUI
{
	private struct TeamRow
	{
		public string roleKey;

		public string name;

		public string roleEnglish;

		public string Role
		{
			get
			{
				if (roleEnglish != null)
				{
					return LocHelper.GetLocalizedOrDefault("MainMenu", roleKey, roleEnglish);
				}
				return LocHelper.GetLocalizedMainMenu(roleKey);
			}
		}

		public TeamRow(string roleKey, string name, string roleEnglish = null)
		{
			this.roleKey = roleKey;
			this.name = name;
			this.roleEnglish = roleEnglish;
		}
	}

	public const string WINDOW_ID = "credits";

	private static CustomUIWindow window;

	private static CreditsFrame frame;

	private static readonly TeamRow[] TEAM = new TeamRow[10]
	{
		new TeamRow("credit_lead", "Bei Ning Pan"),
		new TeamRow("lead_art", "Elena Nazaire"),
		new TeamRow("character_artist", "MirrorFloria"),
		new TeamRow("credit_artist", "Yan \"Nucleose\" Rodriguex"),
		new TeamRow("credit_artist", "Tappyowo"),
		new TeamRow("composer", "A.L.I.S.O.N"),
		new TeamRow("composer", "M. Harvey Bee"),
		new TeamRow("sound_designer", "Vasiliy \"Mushroomer\" Kashnikov"),
		new TeamRow("sound_designer", "Sam \"Fauxless\" Dalwood"),
		new TeamRow("ui_designer", "Zakhareykin Sergey", "UI Designer")
	};

	private static readonly string[] ACKNOWLEDGEMENT_KEYS = new string[3] { "credit_inspo", "credit_zapsplat", "thanks_bowen" };

	private const string COMMUNITY = "Maslak, Alma Pons, AdrianNumbers, aleksandermg, Cahyo Melki, Ceurelian, Ch3kh0v, Chloroplaste, D E A N, DkRule, Eleanora, Grub, Honeydew81, Honeypot, Jack, Jmanis Catharg, Kingcat, l0v3rm4n69420, Lusatia, McVirusSempai, Ninija159, Persil, Qay, Resident_Neutral, Swat, TTX515, WREN_PL";

	public static bool IsOpen
	{
		get
		{
			if (window != null && window.IsAlive)
			{
				return window.IsVisible;
			}
			return false;
		}
	}

	public static void Open()
	{
		if (window != null && window.IsAlive)
		{
			window.Show();
			return;
		}
		if (CustomUIManager.Instance == null)
		{
			Debug.LogError("[CreditsUI] No CustomUIManager in the scene, cannot open the credits");
			return;
		}
		if (CustomUIManager.Instance.creditsPrefab == null)
		{
			Debug.LogError("[CreditsUI] CustomUIManager.creditsPrefab is not assigned. Run Build > Generate Credits UI Prefab in the menu scene.");
			return;
		}
		window = CustomUIManager.Instance.CreateWindow("credits", null, "menu", CustomUIManager.Instance.creditsPrefab).SetCloseOnEscape().OnClose(OnWindowClosed)
			.GetWindow();
		frame = ((window.root != null) ? window.root.GetComponent<CreditsFrame>() : null);
		if (frame == null)
		{
			Debug.LogError("[CreditsUI] creditsPrefab has no CreditsFrame on its root; regenerate it");
			window.Close();
			return;
		}
		frame.headerTitle.text = LocHelper.GetLocalizedMainMenu("credit");
		frame.backButton.onClick.AddListener(NewGameUIElements.PlayClick);
		BuildSections();
		window.Show();
		if (frame.scroll != null)
		{
			frame.scroll.verticalNormalizedPosition = 1f;
		}
		Canvas.ForceUpdateCanvases();
		if (frame.scroll != null)
		{
			frame.scroll.verticalNormalizedPosition = 1f;
		}
	}

	public static void Close()
	{
		if (window != null && window.IsAlive)
		{
			window.Close();
			return;
		}
		window = null;
		frame = null;
	}

	private static void OnWindowClosed()
	{
		window = null;
		frame = null;
	}

	private static void BuildSections()
	{
		NewGameUIElements.ClearChildren(frame.content);
		SectionTitle(LocHelper.GetLocalizedMainMenu("dev_team"));
		Rule();
		RectTransform rectTransform = NewGameUIElements.NewRect(frame.content, "TeamRows", 0f, 0f, 900f, 0f);
		VerticalLayoutGroup verticalLayoutGroup = rectTransform.gameObject.AddComponent<VerticalLayoutGroup>();
		verticalLayoutGroup.spacing = 8f;
		verticalLayoutGroup.childAlignment = TextAnchor.UpperLeft;
		verticalLayoutGroup.childControlWidth = true;
		verticalLayoutGroup.childControlHeight = true;
		verticalLayoutGroup.childForceExpandWidth = true;
		verticalLayoutGroup.childForceExpandHeight = false;
		TeamRow[] tEAM = TEAM;
		for (int i = 0; i < tEAM.Length; i++)
		{
			TeamRow teamRow = tEAM[i];
			TeamRowElement(rectTransform, teamRow.Role, teamRow.name);
		}
		SectionTitle(LocHelper.GetLocalizedMainMenu("credit_ack"));
		Rule();
		string[] array = new string[ACKNOWLEDGEMENT_KEYS.Length];
		for (int j = 0; j < ACKNOWLEDGEMENT_KEYS.Length; j++)
		{
			array[j] = LocHelper.GetLocalizedMainMenu(ACKNOWLEDGEMENT_KEYS[j]);
		}
		Paragraph("Acknowledgement", string.Join("\n", array), 22f, TextAlignmentOptions.TopLeft);
		SectionTitle(LocHelper.GetLocalizedMainMenu("credit_community"));
		Rule();
		Paragraph("Community", "Maslak, Alma Pons, AdrianNumbers, aleksandermg, Cahyo Melki, Ceurelian, Ch3kh0v, Chloroplaste, D E A N, DkRule, Eleanora, Grub, Honeydew81, Honeypot, Jack, Jmanis Catharg, Kingcat, l0v3rm4n69420, Lusatia, McVirusSempai, Ninija159, Persil, Qay, Resident_Neutral, Swat, TTX515, WREN_PL", 22f, TextAlignmentOptions.TopLeft);
		Paragraph("CommunityNote", LocHelper.GetLocalizedMainMenu("credit_community_note"), 24f, TextAlignmentOptions.Top);
	}

	private static void SectionTitle(string label)
	{
		TextMeshProUGUI textMeshProUGUI = NewGameUIElements.NewText(frame, frame.content, "SectionTitle", 0f, 0f, 900f, 38f, FontLoader.FontRole.Noto_Sans_Normal, 28f, NewGameStyle.CREDITS_SECTION_TITLE, TextAlignmentOptions.Center, wrap: false);
		textMeshProUGUI.fontStyle = FontStyles.UpperCase;
		textMeshProUGUI.text = label;
		textMeshProUGUI.gameObject.AddComponent<LayoutElement>().preferredHeight = 38f;
	}

	private static void Rule()
	{
		NewGameUIElements.NewImage(frame.content, "Rule", 0f, 0f, 900f, 2f, null, NewGameStyle.SEPARATOR).gameObject.AddComponent<LayoutElement>().preferredHeight = 2f;
	}

	private static void TeamRowElement(RectTransform rows, string role, string name)
	{
		RectTransform rectTransform = NewGameUIElements.NewRect(rows, "Row", 0f, 0f, 900f, 33f);
		rectTransform.gameObject.AddComponent<LayoutElement>().preferredHeight = 33f;
		TextMeshProUGUI textMeshProUGUI = NewGameUIElements.NewText(frame, rectTransform, "Role", 0f, 0f, 450f, 33f, FontLoader.FontRole.Noto_Sans_Normal, 24f, NewGameStyle.CREDITS_TEXT, TextAlignmentOptions.MidlineLeft, wrap: false);
		textMeshProUGUI.text = role;
		WildNetworkUI.AutoSize(textMeshProUGUI, 12f);
		TextMeshProUGUI textMeshProUGUI2 = NewGameUIElements.NewText(frame, rectTransform, "Name", 450f, 0f, 450f, 33f, FontLoader.FontRole.Noto_Sans_Normal, 24f, NewGameStyle.CREDITS_TEXT, TextAlignmentOptions.MidlineLeft, wrap: false);
		textMeshProUGUI2.text = name;
		WildNetworkUI.AutoSize(textMeshProUGUI2, 12f);
	}

	private static void Paragraph(string name, string body, float size, TextAlignmentOptions alignment)
	{
		NewGameUIElements.NewText(frame, frame.content, name, 0f, 0f, 900f, 0f, FontLoader.FontRole.Noto_Sans_Normal, size, NewGameStyle.CREDITS_TEXT, alignment, wrap: true).text = body;
	}
}
