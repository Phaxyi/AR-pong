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

	[SerializeField] private GameObject paddlePrefab;
	private ImageHandler imageHandler;
	private readonly Dictionary<MonoBehaviour, bool> readyStates = new();
	private Action<MonoBehaviour, bool> readyChanged;
	
	private void Start()
	{
		imageHandler = GetComponent<ImageHandler>();
		readyStates.Add(imageHandler, false);

		PrepareGame();
	}

	public void PrepareGame()
	{
		foreach (var script in readyStates.Keys) script.enabled = true;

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
	}

	public void StartGame()
	{
		if (Running) return;
		Running = true;

		Hits = 0;
		StartTime = Time.time;

		Instantiate(paddlePrefab, imageHandler.TrackedImage.transform);
	}

	public void PauseGame(bool pausing, bool autoPause)
	{
		if (!Running) return;
		Paused = pausing;

		// TODO: show buffer ui for autopause
	}

	public void StopGame()
	{
		if (!Running) return;
		Running = Paused = false;
		
		foreach (var script in readyStates.Keys)
		{
			script.enabled = false;
			readyStates[script] = false;
		}

		readyEvent -= readyChanged;
		readyChanged = null;
	}
}
