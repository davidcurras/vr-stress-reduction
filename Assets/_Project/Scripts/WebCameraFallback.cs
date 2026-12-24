using UnityEngine;
using UnityEngine.XR;

public class WebCameraFallback : MonoBehaviour
{
    [Header("VR Setup (Meta Quest 3)")]
    [SerializeField] private GameObject xrOriginObject;

    [Header("Fallback Camera (Web / Non-VR)")]
    [SerializeField] private Camera fallbackCamera;

    private void Awake()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        // En WebGL con WebXR Export se mantiene un único XRRig/MainCamera para alternar
        // entre Web Desktop y WebXR inmersivo sin duplicar cámaras ni AudioListeners.
        bool useXrRig = true;
#else
        bool useXrRig = XRSettings.isDeviceActive;
#endif

        if (xrOriginObject != null)
        {
            xrOriginObject.SetActive(useXrRig);
        }

        if (fallbackCamera != null)
        {
            fallbackCamera.gameObject.SetActive(!useXrRig);
            if (!useXrRig && !fallbackCamera.CompareTag("MainCamera"))
            {
                fallbackCamera.tag = "MainCamera";
            }

            AudioListener fallbackListener = fallbackCamera.GetComponent<AudioListener>();
            if (fallbackListener != null)
            {
                fallbackListener.enabled = !useXrRig;
            }
        }
    }
}