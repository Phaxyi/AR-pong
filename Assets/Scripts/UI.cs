using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI : MonoBehaviour
{
	[SerializeField] private TextMeshProUGUI Status;
	[SerializeField] private TextMeshProUGUI Hits;
	[SerializeField] private Image Ring;

	public void GameStateChanged(bool playing)
	{
		Ring.enabled = playing;
		Hits.text = playing ? "hits: 0" : "";
	}

	public void UpdateStatus(string status)
	{
		Status.text = status;
	}

	public void UpdateHits(int hits)
	{
		Hits.text = "hits: " + hits;

		// green flashes
		DOTween.Kill(Hits);
		Hits.color = Color.green;
		Hits.DOColor(Color.white, 0.5f);

		DOTween.Kill(Ring);
		Ring.color = new Color(0, 1, 0, 0.01f);
		Ring.DOColor(new Color(1, 1, 1, 0.01f), 0.5f);
	}
}
