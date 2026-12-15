// enabled by Game.cs

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageHandler : MonoBehaviour
{
	public ARTrackedImage TrackedImage { get; private set; }

	private ARTrackedImageManager imageManager;
	private Game game;

	private void Awake()
	{
		game = GetComponent<Game>();
		imageManager = GetComponent<ARTrackedImageManager>();
	}

	private void OnEnable()
	{
		imageManager.trackablesChanged.AddListener(OnImageChanged);

		// events only fire on changes, so pick up an image that is already tracked (e.g. when restarting after a miss)
		foreach (var image in imageManager.trackables) Evaluate(image);
	}

	private void OnDisable()
	{
		imageManager.trackablesChanged.RemoveListener(OnImageChanged);

		TrackedImage = null;
	}

	private void OnImageChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
	{
		// assume only one image to track
		foreach (var image in eventArgs.added) Evaluate(image);
		foreach (var image in eventArgs.updated) Evaluate(image);

		foreach (var _ in eventArgs.removed)
		{
			TrackedImage = null;
			game.readyEvent?.Invoke(this, false);
		}
	}

	private void Evaluate(ARTrackedImage image)
	{
		TrackedImage = image;
		game.readyEvent?.Invoke(this, image.trackingState == TrackingState.Tracking);
	}
}
