// Claude
// Disabled because I can't test it with XR simulation.

using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

// Drives the scene's Directional Light and ambient light from AR light estimation, so the (lit) AI paddle and ball
// match the room's brightness, colour and, where the device provides it, light direction.
// Devices/simulation without light estimation just keep the editor-set lighting.
public class LightEstimator : MonoBehaviour
{
	[SerializeField] private Light directionalLight;
	[SerializeField] private float brightnessScale = 2f;    // average brightness is ~0.5 in a normal room; scaled so that is about the default intensity
	[SerializeField] private Vector2 intensityRange = new(0.2f, 2f);
	[SerializeField] private float lumensPerIntensity = 2500f;   // converts main-light lumens (where provided) into Light.intensity
	[SerializeField] private float smoothing = 6f;           // higher = reacts faster; the estimates are noisy frame to frame

	private ARCameraManager cameraManager;

	// baseline lighting to restore on disable
	private float baseIntensity;
	private Color baseColor;
	private Quaternion baseRotation;
	private AmbientMode baseAmbientMode;
	private SphericalHarmonicsL2 baseProbe;

	// smoothed targets
	private float targetIntensity;
	private Color targetColor;
	private Quaternion targetRotation;
	private bool hasEstimate;

	private void Awake()
	{
		cameraManager = GetComponent<XROrigin>().Camera.GetComponent<ARCameraManager>();
		if (directionalLight == null) directionalLight = FindAnyObjectByType<Light>();
	}

	private void OnEnable()
	{
		baseIntensity = directionalLight.intensity;
		baseColor = directionalLight.color;
		baseRotation = directionalLight.transform.rotation;
		baseAmbientMode = RenderSettings.ambientMode;
		baseProbe = RenderSettings.ambientProbe;

		targetIntensity = baseIntensity;
		targetColor = baseColor;
		targetRotation = baseRotation;

		// request everything; the provider keeps whatever the device supports
		cameraManager.requestedLightEstimation = LightEstimation.AmbientIntensity | LightEstimation.AmbientColor
			| LightEstimation.AmbientSphericalHarmonics | LightEstimation.MainLightDirection | LightEstimation.MainLightIntensity;
		cameraManager.frameReceived += OnFrameReceived;
	}

	private void OnDisable()
	{
		cameraManager.frameReceived -= OnFrameReceived;
		cameraManager.requestedLightEstimation = LightEstimation.None;

		directionalLight.intensity = baseIntensity;
		directionalLight.color = baseColor;
		directionalLight.transform.rotation = baseRotation;
		RenderSettings.ambientMode = baseAmbientMode;
		RenderSettings.ambientProbe = baseProbe;
		hasEstimate = false;
	}

	private void OnFrameReceived(ARCameraFrameEventArgs args)
	{
		var estimate = args.lightEstimation;

		if (estimate.averageBrightness.HasValue)
		{
			targetIntensity = estimate.averageBrightness.Value * brightnessScale;
			hasEstimate = true;
		}

		// HDR-style estimates (e.g. ARCore) supply a real main light; it replaces the brightness guess
		if (estimate.mainLightIntensityLumens.HasValue)
		{
			targetIntensity = estimate.mainLightIntensityLumens.Value / lumensPerIntensity;
			hasEstimate = true;
		}
		if (estimate.mainLightDirection.HasValue)
		{
			targetRotation = Quaternion.LookRotation(estimate.mainLightDirection.Value);
			hasEstimate = true;
		}

		// colour: a real main light colour wins, else the colour correction (which also covers colour temperature)
		if (estimate.mainLightColor.HasValue) targetColor = estimate.mainLightColor.Value;
		else if (estimate.colorCorrection.HasValue) targetColor = estimate.colorCorrection.Value;

		if (estimate.ambientSphericalHarmonics.HasValue)
		{
			RenderSettings.ambientMode = AmbientMode.Skybox;   // the probe below replaces the skybox's ambient
			RenderSettings.ambientProbe = estimate.ambientSphericalHarmonics.Value;
			hasEstimate = true;
		}
	}

	private void Update()
	{
		if (!hasEstimate) return;

		float t = 1f - Mathf.Exp(-smoothing * Time.deltaTime);
		float intensity = Mathf.Clamp(targetIntensity, intensityRange.x, intensityRange.y);

		directionalLight.intensity = Mathf.Lerp(directionalLight.intensity, intensity, t);
		directionalLight.color = Color.Lerp(directionalLight.color, targetColor, t);
		directionalLight.transform.rotation = Quaternion.Slerp(directionalLight.transform.rotation, targetRotation, t);
	}
}
