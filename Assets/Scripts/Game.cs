// TODO: delay when starting game (countdown 3 2 1)
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class Game : MonoBehaviour
{
	public Action<MonoBehaviour, bool> readyEvent;

	public bool Running { get; private set; } = false;
	public bool Paused { get; private set; } = true;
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
	
	private void Awake()
	{
		imageHandler = GetComponent<ImageHandler>();
		pongField = GetComponent<PongField>();
		audioSource = GetComponent<AudioSource>();

		floorDetector = GetComponent<FloorDetector>();

		readyStates.Add(imageHandler, false);
		readyStates.Add(floorDetector, false);
	}

	private void Start() => PrepareGame();

	public void BallHit(bool plrHit)
	{
		if (!plrHit) return;
		Hits++;
	}

	private void PrepareGame()
	{
		readyChanged = (script, isReady) =>
		{
			if (readyStates[script] == isReady) return;
			readyStates[script] = isReady;

			// have all scripts to mark themselves ready before starting game
			// otherwise if already running and a script unreadies, auto-pause game
			bool allReady = readyStates.All(pair => pair.Value);
			if (allReady && !Running)
			{
				StartGame();
			}
			else if (Running)
			{
				PauseGame(!allReady, true);
			}
		};

		readyEvent += readyChanged;
		foreach (var script in readyStates.Keys.ToList()) script.enabled = true;
	}

	private void StartGame()
	{
		if (Running) return;
		Running = true;
		audioSource.PlayOneShot(startClip);

		Hits = 0;
		StartTime = Time.time;

		pongField.Begin(imageHandler.TrackedImage.transform, Camera.main);
	}

	public void PauseGame(bool pausing, bool? autoPause = null)
	{
		if (!Running) return;
		Paused = pausing;
		audioSource.PlayOneShot(pauseClip);

		Debug.Log("paused: " + pausing);

		// TODO: show buffer ui for autopause
	}

	public void StopGame()
	{
		if (!Running) return;
		Running = Paused = false;
		audioSource.PlayOneShot(gameOverClip);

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
