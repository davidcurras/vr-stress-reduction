using UnityEngine;
using UnityEngine.InputSystem;

namespace ArtExploration
{
    /// <summary>
    /// Permite observar libremente en 360° desde la posición sentada en Web Desktop
    /// arrastrando con el mouse o usando flechas, sin locomoción artificial.
    /// Se desactiva automáticamente cuando el modo inmersivo WebXR está activo.
    /// </summary>
    public class ArtEvalDesktopLook : MonoBehaviour
    {
        [SerializeField] private float dragSensitivity = 0.16f;
        [SerializeField] private float keySpeedDegPerSec = 52f;
        [SerializeField] private float minPitch = -55f;
        [SerializeField] private float maxPitch = 65f;

        private float _yaw;
        private float _pitch;
        private bool _lookEnabled = true;

        public void SetLookEnabled(bool enabled)
        {
            _lookEnabled = enabled;
        }

        public void ResetOrientation()
        {
            _yaw = 0f;
            _pitch = 0f;
            transform.localRotation = Quaternion.identity;
        }

        private void Update()
        {
            if (!_lookEnabled) return;

            Mouse mouse = Mouse.current;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed))
            {
                Vector2 delta = mouse.delta.ReadValue();
                _yaw += delta.x * dragSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * dragSensitivity, minPitch, maxPitch);
            }

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float dt = Time.unscaledDeltaTime;
                if (kb.qKey.isPressed) _yaw -= keySpeedDegPerSec * dt;
                if (kb.eKey.isPressed) _yaw += keySpeedDegPerSec * dt;
                if (kb.upArrowKey.isPressed) _pitch = Mathf.Clamp(_pitch - keySpeedDegPerSec * 0.7f * dt, minPitch, maxPitch);
                if (kb.downArrowKey.isPressed) _pitch = Mathf.Clamp(_pitch + keySpeedDegPerSec * 0.7f * dt, minPitch, maxPitch);
            }

            transform.localRotation = Quaternion.Euler(_pitch, _yaw, 0f);
        }
    }
}
