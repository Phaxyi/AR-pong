using System;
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

	[SerializeField] private PongField fieldPrefab;
	private PongField pongField;
	private ImageHandler imageHandler;
	private readonly Dictionary<MonoBehaviour, bool> readyStates = new();
	private Action<MonoBehaviour, bool> readyChanged;
	
	private void Awake()
	{
		imageHandler = GetComponent<ImageHandler>();
		readyStates.Add(imageHandler, false);
	}

	private void Start() => PrepareGame();

	public void AddHit() => Hits++;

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
		foreach (var pair in readyStates) pair.Key.enabled = true;
	}

	private void StartGame()
	{
		if (Running) return;
		Running = true;

		Hits = 0;
		StartTime = Time.time;

		pongField = Instantiate(fieldPrefab);
		pongField.Begin(imageHandler.TrackedImage.transform, Camera.main);
	}

	public void PauseGame(bool pausing, bool autoPause)
	{
		if (!Running) return;
		Paused = pausing;

		// TODO: show buffer ui for autopause
	}

	public void GameResult(bool isWin)
	{
		Debug.Log(isWin ? "You win" : "You lose");

		StopGame();
		PrepareGame();
	}

	private void StopGame()
	{
		if (!Running) return;
		Running = Paused = false;

		Destroy(pongField.gameObject);
		pongField = null;

		foreach (var script in readyStates.Keys.ToList())
		{
			script.enabled = false;
			readyStates[script] = false;
		}

		readyEvent -= readyChanged;
		readyChanged = null;
	}
}
