using TMPro;
using UnityEngine;

public class UI : MonoBehaviour
{
	[SerializeField] private TextMeshProUGUI Status;
	[SerializeField] private TextMeshProUGUI Hits;

	public void UpdateStatus(string status)
	{
		Status.text = status;
	}

	// @hits = 0 to disable
	public void UpdateHits(int hits)
	{
		Hits.text = hits == 0 ? "" : "hits: " + hits;
	}
}
