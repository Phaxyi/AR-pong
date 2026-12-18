using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

/// <summary>
/// Handles all game UI, and also the intro.
/// </summary>
public class UI : MonoBehaviour
{
	public const string FOCUS_STATUS = "focus your camera on -->";

	[SerializeField] private TextMeshProUGUI Status;
	[SerializeField] private TextMeshProUGUI Hits;
	[SerializeField] private Image Ring;
	[SerializeField] private Image PongImage;

	[SerializeField] private GameObject Gameplay;
	[SerializeField] private GameObject Intro;
	private TextMeshProUGUI[] IntroTexts;

	private void Awake()
	{
		// has children of numbers in order
		IntroTexts = Intro.GetComponentsInChildren<TextMeshProUGUI>();
	}

	public IEnumerator PlayIntro()
	{
		Gameplay.SetActive(false);
		Intro.SetActive(true);

		foreach (var text in IntroTexts)
		{
			text.color = new Color(1, 1, 1, 0);
		}

		foreach (var text in IntroTexts)
		{
			// wait for tap/click
			text.DOColor(Color.white, 0.25f);
			yield return new WaitUntil(() => Pointer.current != null && Pointer.current.press.wasPressedThisFrame);

			text.DOColor(new Color(1, 1, 1, 0), 0.25f);
			yield return new WaitForSeconds(0.25f);
		}
		
		Gameplay.SetActive(true);
		Intro.SetActive(false);
	}

	public void UpdatePlaying(bool playing)
	{
		Ring.enabled = playing;
		Hits.text = playing ? "0" : "";
	}

	public void UpdateStatus(string status)
	{
		Status.text = status;
		PongImage.enabled = status == FOCUS_STATUS;
	}

	public void UpdateHits(int hits)
	{
		Hits.text = hits.ToString();

		// green flashes
		DOTween.Kill(Hits);
		Hits.color = Color.green;
		Hits.DOColor(Color.white, 0.5f);

		DOTween.Kill(Ring);
		Ring.color = new Color(0, 1, 0, 0.01f);
		Ring.DOColor(new Color(1, 1, 1, 0.01f), 0.5f);
	}
}
