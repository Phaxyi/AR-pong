using UnityEngine;

/// <summary>
/// Pong ball data.
/// </summary>
public class PongBall : MonoBehaviour
{
	public Vector3 Velocity { get; set; }
	public float Radius => transform.localScale.x * 0.5f;
}
