using UnityEngine;

public class Game : MonoBehaviour
{
	public static int Hits { get; private set; } = 0;
	public static float StartTime { get; private set; } = 0;

	private void Start() => RestartGame();

	public void RestartGame()
	{
		Hits = 0;
		StartTime = Time.time;

		
	}
}
