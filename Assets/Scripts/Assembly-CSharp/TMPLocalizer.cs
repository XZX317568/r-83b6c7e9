using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Components;
using UnityEngine.Localization.Settings;

[RequireComponent(typeof(LocalizeStringEvent))]
public class TMPLocalizer : MonoBehaviour
{
	private TextMeshProUGUI textMeshPro;

	private LocalizeStringEvent localizeStringEvent;

	private TMP_FontAsset originalFont;

	private TooltipContainer tooltipContainer;

	public bool ChangeFontOnly;

	public bool IsTooltipContainer;

	[TextArea]
	[Tooltip("Appended verbatim after the localized string. Use for non-translatable suffixes like <link>/<sprite> tags so translators don't need to author them.")]
	public string postfix;

	public FontLoader.FontRole fontRole;

	private void Awake()
	{
		if (IsTooltipContainer)
		{
			localizeStringEvent = GetComponent<LocalizeStringEvent>();
			tooltipContainer = GetComponent<TooltipContainer>();
			localizeStringEvent.OnUpdateString.AddListener((string localizedText) =>
			{
				tooltipContainer.content = ProbablyStolen.Port.PortTouchCopy.Localized(localizeStringEvent.StringReference, localizedText) + postfix;
			});
			return;
		}
		textMeshPro = GetComponent<TextMeshProUGUI>();
		if (textMeshPro == null)
		{
			Debug.LogError("TMPLocalizer requires a TextMeshProUGUI component on the same GameObject.");
			return;
		}
		originalFont = textMeshPro.font;
		if (!ChangeFontOnly)
		{
			localizeStringEvent = GetComponent<LocalizeStringEvent>();
			localizeStringEvent.OnUpdateString.AddListener((string localizedText) =>
			{
				// Localization can complete asynchronously. Change the font with the
				// translated text, not while the previous language is still visible.
				textMeshPro.text = ProbablyStolen.Port.PortTouchCopy.Localized(localizeStringEvent.StringReference, localizedText) + postfix;
				ApplyFont(LocalizationSettings.SelectedLocale);
			});
		}
	}

	private void Start()
	{
		if (localizeStringEvent != null)
		{
			localizeStringEvent.RefreshString();
		}
	}

	private void Update()
	{
	}

	protected virtual void OnLocaleChanged(Locale newLocale)
	{
		if (ChangeFontOnly) ApplyFont(newLocale);
	}

	private void ApplyFont(Locale newLocale)
	{
		if (FontLoader.Instance == null)
		{
			Debug.LogError("TMPLocalizer requires an initialized FontLoader.");
			return;
		}
		textMeshPro.font = FontLoader.Instance.GetFontByRole(fontRole, newLocale);
	}

	protected virtual void OnEnable()
	{
		if (!IsTooltipContainer)
		{
			LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;
			OnLocaleChanged(LocalizationSettings.SelectedLocale);
		}
	}

	protected virtual void OnDisable()
	{
		if (!IsTooltipContainer)
		{
			LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;
		}
	}
}
