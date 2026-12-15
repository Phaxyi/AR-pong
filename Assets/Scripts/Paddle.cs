using UnityEngine;

public class Paddle : MonoBehaviour
{
	public float HalfHeight => transform.localScale.y * 0.5f;
	public float Thickness => transform.localScale.z;

	public void SetVisible(bool visible)
	{
		foreach (var child in GetComponentsInChildren<Renderer>()) child.enabled = visible;
	}
}
