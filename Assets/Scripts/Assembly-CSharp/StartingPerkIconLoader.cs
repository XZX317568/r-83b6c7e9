using System.Collections.Generic;
using UnityEngine;

public class StartingPerkIconLoader : MonoBehaviour
{
	[SerializeField]
	private List<PerkIconEntry> perkIconList = new List<PerkIconEntry>();

	[ES3NonSerializable]
	public static Dictionary<string, Sprite> perkIcons { get; private set; } = new Dictionary<string, Sprite>();

	private void Start()
	{
		perkIcons.Clear();
		foreach (PerkIconEntry perkIcon in perkIconList)
		{
			if (!string.IsNullOrEmpty(perkIcon.perkName) && perkIcon.Sprite != null)
			{
				perkIcons[perkIcon.perkName] = perkIcon.Sprite;
			}
		}
	}
}
