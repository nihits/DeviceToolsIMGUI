using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Anexas.Test
{
    public class TestDeviceMemoryProfilerIMGUIStarter : MonoBehaviour
    {
        private void ToggleDeviceMemoryProfilerIMGUI()
        {
            Anexas.DeviceToolsIMGUI.DeviceMemoryProfilerIMGUI.Instance.Show = !Anexas.DeviceToolsIMGUI.DeviceMemoryProfilerIMGUI.Instance.Show;
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        private void OnMouseDown()
        {
            ToggleDeviceMemoryProfilerIMGUI();
        }
#elif ENABLE_INPUT_SYSTEM
        public void OnClick(InputValue value)
        {
            if (!value.isPressed)
            {
                Vector2 position = (Touchscreen.current != null && Touchscreen.current.enabled) ?
                                        Touchscreen.current.primaryTouch.position.ReadValue() :
                                            Mouse.current.position.ReadValue();

                if (Camera.main != null)
                {
                    Ray ray = Camera.main.ScreenPointToRay(position);
                    RaycastHit hit;

                    if (Physics.Raycast(ray, out hit))
                    {
                        if (hit.collider.gameObject == gameObject)
                        {
                            ToggleDeviceMemoryProfilerIMGUI();
                        }
                    }
                }
            }
        }
#endif

        void Update()
        {
            bool keyPressed = false;

#if ENABLE_LEGACY_INPUT_MANAGER
            keyPressed |= Input.GetKeyDown(KeyCode.BackQuote);
#elif ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
            {
                keyPressed |= Keyboard.current.backquoteKey.wasPressedThisFrame;
            }
#endif

            if (keyPressed)
            {
                ToggleDeviceMemoryProfilerIMGUI();
            }
        }
    }
}
