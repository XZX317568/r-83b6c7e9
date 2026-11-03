using Input = ProbablyStolen.Port.PortInput;
using UnityEngine;

public class StoreMagnifyingWindow : MonoBehaviour
{
	private void Start()
	{
	}

	private void Update()
	{
		if (StoreUIManager.Instance.isMagnifyingMode)
		{
			if (Input.GetMouseButtonDown(1))
			{
				StoreUIManager.Instance.ExitMagnifyingMode();
			}
			else if (Input.GetMouseButtonDown(0) && !StoreUIManager.Instance.hoveringStoreUI && !UIDragHandler.isDraggingAnyUI)
			{
				StoreUIManager.Instance.ToggleMagnifyZoom();
			}
		}
	}
}
