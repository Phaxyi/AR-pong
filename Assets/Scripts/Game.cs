using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Game : MonoBehaviour
{
	public Action<MonoBehaviour, bool> readyEvent;

	public bool Running { get; private set; } = false;
	public bool Paused { get; private set; } = false;
	public int Hits { get; private set; } = 0;
	public float StartTime { get; private set; } = 0;

	[SerializeField] private AudioClip startClip; 
	[SerializeField] private AudioClip pauseClip; 
	[SerializeField] private AudioClip gameOverClip; 

	private PongField pongField;
	private ImageHandler imageHandler;
	private FloorDetector floorDetector;
	private readonly Dictionary<MonoBehaviour, bool> readyStates = new();
	private Action<MonoBehaviour, bool> readyChanged;
	private AudioSource audioSource;
	private UI UI;

	private void Awake()
	{
		pongField = GetComponent<PongField>();
		audioSource = GetComponent<AudioSource>();
		UI = GameObject.Find("/Canvas").GetComponent<UI>();

		imageHandler = GetComponent<ImageHandler>();
		floorDetector = GetComponent<FloorDetector>();
		readyStates.Add(imageHandler, false);
		readyStates.Add(floorDetector, false);
	}

	private IEnumerator Start()
	{
		UI.UpdatePlaying(false); // init
		yield return UI.PlayIntro();
		PrepareGame();
	}

	public void BallHit(bool plrHit)
	{
		if (!plrHit) return;

		Hits++;
		UI.UpdateHits(Hits);
	}

	private void PrepareGame()
	{
		UI.UpdateStatus(UI.FOCUS_STATUS);

		readyChanged = (script, isReady) =>
		{
			if (readyStates[script] == isReady) return;
			readyStates[script] = isReady;

			// have all scripts to mark themselves ready before starting game
			bool allReady = readyStates.All(pair => pair.Value);
			if (allReady && !Running)
			{
				StartCoroutine(StartCountdown());
			}
			else if (Running)
			{
				// technically don't need to pause since field saves the pose beforehand
				// ( image is persistent and doesn't move )
				// PauseGame(!allReady, true, UI.FOCUS_STATUS);
			}
		};

		readyEvent += readyChanged;
		foreach (var script in readyStates.Keys.ToList()) script.enabled = true;
	}

	private IEnumerator StartCountdown()
	{
		for (int i = 3; i > 0; i--)
		{
			UI.UpdateStatus("countdown — " + i);
			yield return new WaitForSeconds(0.75f);
		}

		UI.UpdateStatus("");
		StartGame();
	}

	private void StartGame()
	{
		if (Running) return;

		Running = true;
		audioSource.PlayOneShot(startClip);
		UI.UpdatePlaying(true);

		Hits = 0;
		StartTime = Time.time;

		pongField.Begin(imageHandler.TrackedImage.transform, Camera.main);
	}

	public void PauseGame(bool pausing, bool? autoPause = null, string pauseReason = "")
	{
		if (!Running) return;

		Paused = pausing;
		audioSource.PlayOneShot(pauseClip);
		UI.UpdateStatus(pausing ? "paused" + (pauseReason == "" ? "" : ": " + pauseReason) : "");
	}

	public void StopGame()
	{
		if (!Running) return;

		Running = Paused = false;
		audioSource.PlayOneShot(gameOverClip);
		UI.UpdatePlaying(false);

		foreach (var script in readyStates.Keys.ToList())
		{
			script.enabled = false;
			readyStates[script] = false;
		}

		readyEvent -= readyChanged;
		readyChanged = null;

		PrepareGame();
	}
}
