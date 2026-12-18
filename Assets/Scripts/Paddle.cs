using UnityEngine;

/// <summary>
/// Paddle data. 
/// </summary>
public class Paddle : MonoBehaviour
{
	public static float HalfHeight = 0.3f;
	public static float Thickness = 0.05f;

	private void Start()
	{
		// init the paddle scale with its properties
		transform.localScale = new(transform.localScale.x, HalfHeight * 2f, Thickness);
	}
}
