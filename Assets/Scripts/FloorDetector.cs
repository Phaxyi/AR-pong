// initially disabled; Game.PrepareGame enables it (same pattern as ImageHandler)

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Finds the floor height from AR plane detection. It counts as a "ready" script, so Game waits until a floor is known.
public class FloorDetector : MonoBehaviour
{
	public float FloorY { get; private set; }   // world height of the floor
	public bool Found { get; private set; }

	[SerializeField] private float fallbackAfterSeconds = 10f;  // no floor plane by then: assume one
	[SerializeField] private float assumedPhoneHeight = 1.3f;   // ...this far below the phone

	private ARPlaneManager planeManager;
	private Game game;
	private float enabledAt;
	private float nextCheck;

	// Awake, not Start: Game enables this component before Start would run
	private void Awake()
	{
		game = GetComponent<Game>();
		planeManager = GetComponent<ARPlaneManager>();
	}

	private void OnEnable()
	{
		enabledAt = Time.time;

		// restarting after a miss: the floor is already known, so report it straight away
		if (Found) game.readyEvent?.Invoke(this, true);
	}

	private void Update()
	{
		if (Time.time < nextCheck) return;
		nextCheck = Time.time + 0.25f;

		if (TryFindFloor(out float floorY))
		{
			FloorY = floorY;
			ReportFound();
		}
		else if (!Found && Time.time - enabledAt > fallbackAfterSeconds)
		{
			FloorY = Camera.main.transform.position.y - assumedPhoneHeight;
			Debug.LogWarning("No floor plane detected; assuming the floor is " + assumedPhoneHeight + " m below the phone.");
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

			// a plane classified as floor beats an unclassified one; otherwise the lowest upward-facing plane wins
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
