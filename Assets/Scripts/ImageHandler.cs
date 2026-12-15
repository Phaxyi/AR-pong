// initially disabled

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageHandler : MonoBehaviour
{
	public ARTrackedImage TrackedImage { get; private set; }

	private ARTrackedImageManager ImageManager;
	private Game Game;

	private void Start()
	{
		Game = GetComponent<Game>();
		ImageManager = GetComponent<ARTrackedImageManager>();
	}

	private void OnEnable()
	{
		ImageManager.trackablesChanged.AddListener(OnImageChanged);
	}

	private void OnDisable()
	{
		ImageManager.trackablesChanged.RemoveListener(OnImageChanged);
		TrackedImage = null;
	}

	private void OnImageChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
	{
		// assume only one image to track; also we don't really need .added
		foreach (var image in eventArgs.updated)
		{
			if (image.trackingState == TrackingState.Tracking)
			{
				Debug.Log("i am aready");
				Game.readyEvent(this, true);
			}
			else
			{
				Debug.Log("NOT READY. WARNING!");
				Game.readyEvent(this, false);
			}
		}
	}
}
