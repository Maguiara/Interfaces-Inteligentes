using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;

/**
 * Ajusta la luz direccional a la iluminación real que estima ARCore
 * (paso "Estimación de iluminación" del codelab).
 */
[RequireComponent(typeof(Light))]
public class LightEstimation : MonoBehaviour
{
    public ARCameraManager ARCameraManager;
    public Light Light;

    private void Start()
    {
        Light = GetComponent<Light>();
        ARCameraManager.frameReceived += FrameReceived;
    }

    private void OnDestroy()
    {
        if (ARCameraManager != null) ARCameraManager.frameReceived -= FrameReceived;
    }

    private void FrameReceived(ARCameraFrameEventArgs args)
    {
        ARLightEstimationData lightEstimation = args.lightEstimation;

        if (lightEstimation.averageBrightness.HasValue)
            Light.intensity = lightEstimation.averageBrightness.Value;
        if (lightEstimation.averageColorTemperature.HasValue)
            Light.colorTemperature = lightEstimation.averageColorTemperature.Value;
        if (lightEstimation.colorCorrection.HasValue)
            Light.color = lightEstimation.colorCorrection.Value;
        if (lightEstimation.mainLightDirection.HasValue)
            Light.transform.rotation = Quaternion.LookRotation(lightEstimation.mainLightDirection.Value);
        if (lightEstimation.mainLightColor.HasValue)
            Light.color = lightEstimation.mainLightColor.Value;
        if (lightEstimation.averageMainLightBrightness.HasValue)
            Light.intensity = lightEstimation.averageMainLightBrightness.Value;
        if (lightEstimation.ambientSphericalHarmonics.HasValue)
        {
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.ambientProbe = lightEstimation.ambientSphericalHarmonics.Value;
        }
    }
}
