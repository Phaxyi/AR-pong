using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>
/// Claude. Finds the floor height from AR plane detection.
/// Enabled by Game.cs
/// </summary>
public class FloorDetector : MonoBehaviour
{
	public float FloorWorldY { get; private set; }
	public bool Found { get; private set; }

	[SerializeField] private float fallbackAfterSeconds = 10f;
	[SerializeField] private float fallbackHeight = 1.3f;

	private ARPlaneManager planeManager;
	private Game game;
	private float enabledAt;
	private float nextCheck;

	private void Awake()
	{
		game = GetComponent<Game>();
		planeManager = GetComponent<ARPlaneManager>();
	}

	private void OnEnable()
	{
		enabledAt = Time.time;

		// floor is already known upon restarting game
		if (Found) game.readyEvent?.Invoke(this, true);
	}

	private void Update()
	{
		if (Time.time < nextCheck) return;
		nextCheck = Time.time + 0.25f;

		if (TryFindFloor(out float floorY))
		{
			FloorWorldY = floorY;
			ReportFound();
		}
		else if (!Found && Time.time - enabledAt > fallbackAfterSeconds)
		{
			FloorWorldY = Camera.main.transform.position.y - fallbackHeight;
			Debug.LogWarning("No floor plane detected; assuming the floor is " + fallbackHeight + " m below the phone.");
			ReportFound();
		}
	}

	private void ReportFound()
	{
		if (Found) return;
		Found = true;
		game.readyEvent?.Invoke(this, true);
	}

	private bool TryFindFloor(out float floorY)
	{
		floorY = 0f;
		bool found = false, foundClassified = false;

		foreach (var plane in planeManager.trackables)
		{
			if (plane.alignment != PlaneAlignment.HorizontalUp) continue;

			bool classified = plane.classifications.HasFlag(PlaneClassifications.Floor);
			float planeY = plane.transform.position.y;

			// a plane classified as floor beats an unclassified one,
			// otherwise the lowest upward-facing plane wins
			if (classified && !foundClassified)
			{
				floorY = planeY;
				foundClassified = found = true;
			}
			else if (classified == foundClassified && (!found || planeY < floorY))
			{
				floorY = planeY;
				found = true;
			}
		}

		return found;
	}
}
