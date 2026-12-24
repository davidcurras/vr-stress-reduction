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
        bool isXrActive = XRSettings.isDeviceActive;

        if (xrOriginObject != null)
        {
            xrOriginObject.SetActive(isXrActive);
        }

        if (fallbackCamera != null)
        {
            fallbackCamera.gameObject.SetActive(!isXrActive);
            if (!isXrActive && !fallbackCamera.CompareTag("MainCamera"))
            {
                fallbackCamera.tag = "MainCamera";
            }

            AudioListener fallbackListener = fallbackCamera.GetComponent<AudioListener>();
            if (fallbackListener != null)
            {
                fallbackListener.enabled = !isXrActive;
            }
        }
    }
}