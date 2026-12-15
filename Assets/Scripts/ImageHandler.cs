using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class DoStuff : MonoBehaviour
{
	public bool ready { get; private set; } = false;
	
	[SerializeField] private GameObject prefab;
	[SerializeField] private ARTrackedImageManager imageManager;

	private void OnEnable()
	{
		imageManager.trackablesChanged.AddListener(OnImageChanged);
	}

	private void OnDisable()
	{
		if (imageManager == null) return;
		imageManager.trackablesChanged.RemoveListener(OnImageChanged);
	}

	private void OnImageChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
	{
		if (eventArgs.added[0])
		{
			ARTrackedImage image = eventArgs.added[0];
			Instantiate(prefab, image.transform);

			Debug.Log("created: " + image.name);
		}
		else if (eventArgs.updated[0])
		{
			ARTrackedImage image = eventArgs.updated[0];
			if (image.trackingState == TrackingState.Tracking)
			{
				Debug.Log("i am aready");
				ready = true;
			}
			else
			{
				Debug.Log("NOT READY. WARNING!");
				ready = false;
			}
		}
	}
}
