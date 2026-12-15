using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CircleRoyale
{
    /// <summary>
    /// Unity 6000.7 safe input wrapper with automatic Keyboard+Mouse / Controller detection.
    /// Supports both the new Input System package and Legacy Input Manager.
    /// </summary>
    public static class InputAdapter
    {
        public static bool IsUsingController { get; private set; }

        private const string ControllerSensPrefKey = "CR_ControllerSens";
        public const float DefaultControllerSensitivity = 1.0f;
        public const float MinControllerSensitivity = 0.30f;
        public const float MaxControllerSensitivity = 2.50f;
        private static float _controllerSensitivity = -1f;

        public static float ControllerSensitivity
        {
            get
            {
                if (_controllerSensitivity < 0f)
                    _controllerSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(ControllerSensPrefKey, DefaultControllerSensitivity), MinControllerSensitivity, MaxControllerSensitivity);
                return _controllerSensitivity;
            }
        }

        public static void SetControllerSensitivity(float value)
        {
            _controllerSensitivity = Mathf.Clamp(value, MinControllerSensitivity, MaxControllerSensitivity);
            PlayerPrefs.SetFloat(ControllerSensPrefKey, _controllerSensitivity);
            PlayerPrefs.Save();
        }

        public static bool HasConnectedController
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Gamepad.current != null;
#else
                string[] joys = Input.GetJoystickNames();
                if (joys == null) return false;
                for (int i = 0; i < joys.Length; i++)
                {
                    if (!string.IsNullOrEmpty(joys[i])) return true;
                }
                return false;
#endif
            }
        }

        public static bool IsControllerAvailable => IsUsingController || HasConnectedController;

        private static int _lastPollFrame = -1;
        private static bool _rtHeld;
        private static bool _rtPrevHeld;
        private static bool _ltHeld;
        private static bool _controllerSprintLatched;
        private static Vector2 _lastLegacyMousePos;
        private static bool _hasLegacyMousePos;

        public static void PollActiveDevice()
        {
            if (_lastPollFrame == Time.frameCount) return;
            _lastPollFrame = Time.frameCount;

#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            _rtPrevHeld = _rtHeld;
            _rtHeld = pad != null && pad.rightTrigger.ReadValue() > 0.35f;
            _ltHeld = pad != null && pad.leftTrigger.ReadValue() > 0.25f;

            bool controllerActivity = false;
            if (pad != null)
            {
                if (pad.leftStick.ReadValue().sqrMagnitude > 0.04f ||
                    pad.rightStick.ReadValue().sqrMagnitude > 0.04f ||
                    pad.leftTrigger.ReadValue() > 0.15f ||
                    pad.rightTrigger.ReadValue() > 0.15f ||
                    pad.buttonSouth.isPressed ||
                    pad.buttonEast.isPressed ||
                    pad.buttonWest.isPressed ||
                    pad.buttonNorth.isPressed ||
                    pad.leftShoulder.isPressed ||
                    pad.rightShoulder.isPressed ||
                    pad.startButton.wasPressedThisFrame ||
                    pad.selectButton.wasPressedThisFrame ||
                    pad.leftStickButton.wasPressedThisFrame ||
                    pad.rightStickButton.wasPressedThisFrame ||
                    pad.dpad.ReadValue().sqrMagnitude > 0.25f)
                {
                    controllerActivity = true;
                }

                if (pad.leftStick.ReadValue().sqrMagnitude < 0.025f)
                    _controllerSprintLatched = false;
                else if (pad.leftStickButton.wasPressedThisFrame)
                    _controllerSprintLatched = !_controllerSprintLatched;
            }
            else
            {
                _controllerSprintLatched = false;
            }

            bool kbmActivity = false;
            if (kb != null && kb.anyKey.wasPressedThisFrame)
                kbmActivity = true;
            if (mouse != null && (mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.wasPressedThisFrame ||
                                  mouse.delta.ReadValue().sqrMagnitude > 6f || Mathf.Abs(mouse.scroll.ReadValue().y) > 0.05f))
                kbmActivity = true;

            if (controllerActivity)
                IsUsingController = true;
            else if (kbmActivity)
                IsUsingController = false;
#else
            _rtPrevHeld = _rtHeld;
            _rtHeld = false;
            _ltHeld = false;

            bool controllerActivity = false;
            for (int i = 0; i < 16; i++)
            {
                if (Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0 + i)))
                {
                    controllerActivity = true;
                    break;
                }
            }

            Vector2 curMouse = Input.mousePosition;
            bool mouseMoved = _hasLegacyMousePos && (curMouse - _lastLegacyMousePos).sqrMagnitude > 6f;
            _lastLegacyMousePos = curMouse;
            _hasLegacyMousePos = true;

            bool kbmActivity = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButtonDown(2) || mouseMoved;
            if (!kbmActivity && Input.anyKeyDown && !controllerActivity)
            {
                // Ignore joystick key events when attributing to keyboard
                kbmActivity = true;
            }

            if (controllerActivity)
                IsUsingController = true;
            else if (kbmActivity)
                IsUsingController = false;
#endif
        }

        public static Vector2 GetMoveVector()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            Vector2 kbVec = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) kbVec.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) kbVec.x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) kbVec.y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) kbVec.y += 1f;
                if (kbVec.sqrMagnitude > 1f) kbVec.Normalize();
            }

            Vector2 padVec = Vector2.zero;
            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 raw = pad.leftStick.ReadValue();
                float mag = raw.magnitude;
                const float deadzone = 0.16f;
                if (mag > deadzone)
                {
                    float scaled = Mathf.Clamp01((mag - deadzone) / (1f - deadzone));
                    padVec = (raw / mag) * scaled;
                }
            }

            Vector2 combined = padVec.sqrMagnitude > kbVec.sqrMagnitude ? padVec : kbVec;
            return combined.sqrMagnitude > 1f ? combined.normalized : combined;
#else
            Vector2 v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            return v.sqrMagnitude > 1f ? v.normalized : v;
#endif
        }

        public static Vector2 GetRightStickAimVector()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return Vector2.zero;
            Vector2 raw = pad.rightStick.ReadValue();
            float mag = raw.magnitude;
            const float deadzone = 0.18f;
            if (mag <= deadzone) return Vector2.zero;
            float t = Mathf.Clamp01((mag - deadzone) / (1f - deadzone));
            // Gentle exponential response curve for crisp micro-aiming + fast flicks
            float curved = Mathf.Pow(t, 1.35f);
            return (raw / mag) * curved;
#else
            return Vector2.zero;
#endif
        }

        public static Vector2 GetMouseScreenPosition()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            return mouse != null ? mouse.position.ReadValue() : Vector2.zero;
#else
            return Input.mousePosition;
#endif
        }

        public static Vector2 GetAimScreenPosition(Vector3 playerWorldPos, Vector2 aimDir, Camera cam = null)
        {
            PollActiveDevice();
            if (!IsUsingController)
                return GetMouseScreenPosition();

            Camera c = cam != null ? cam : Camera.main;
            if (c == null)
                return new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            Vector2 dir = aimDir.sqrMagnitude > 0.001f ? aimDir.normalized : Vector2.right;
            Vector3 worldTarget = playerWorldPos + (Vector3)(dir * 7.5f);
            Vector3 sp = c.WorldToScreenPoint(worldTarget);
            float x = Mathf.Clamp(sp.x, 12f, Mathf.Max(12f, Screen.width - 12f));
            float y = Mathf.Clamp(sp.y, 12f, Mathf.Max(12f, Screen.height - 12f));
            return new Vector2(x, y);
        }

        public static bool GetPrecisionAimHeld()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            return IsUsingController && _ltHeld;
#else
            return false;
#endif
        }

        public static bool GetFireHeld()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            return (mouse != null && mouse.leftButton.isPressed) || _rtHeld;
#else
            return Input.GetMouseButton(0);
#endif
        }

        public static bool GetFireDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            bool mouseDown = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool rtDown = _rtHeld && !_rtPrevHeld;
            return mouseDown || rtDown;
#else
            return Input.GetMouseButtonDown(0);
#endif
        }

        public static bool GetReloadDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.rKey.wasPressedThisFrame) ||
                   (pad != null && pad.buttonWest.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton2);
#endif
        }

        public static bool GetInteractDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.eKey.wasPressedThisFrame) ||
                   (pad != null && pad.buttonEast.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
        }

        public static bool GetInteractHeld()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.eKey.isPressed) ||
                   (pad != null && pad.buttonEast.isPressed);
#else
            return Input.GetKey(KeyCode.E) || Input.GetKey(KeyCode.JoystickButton1);
#endif
        }

        public static bool GetDropDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.gKey.wasPressedThisFrame) ||
                   (pad != null && pad.dpad.down.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.G);
#endif
        }

        public static bool GetInventoryToggleDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && (kb.tabKey.wasPressedThisFrame || kb.iKey.wasPressedThisFrame)) ||
                   (pad != null && pad.buttonNorth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Tab) || Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.JoystickButton3);
#endif
        }

        public static bool GetMapToggleDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.mKey.wasPressedThisFrame) ||
                   (pad != null && (pad.selectButton.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame));
#else
            return Input.GetKeyDown(KeyCode.M) || Input.GetKeyDown(KeyCode.JoystickButton6);
#endif
        }

        public static bool GetSprintHeld()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            bool kbSprint = kb != null && kb.leftShiftKey.isPressed;
            bool padSprint = pad != null && (pad.leftStickButton.isPressed || _controllerSprintLatched);
            return kbSprint || padSprint;
#else
            return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.JoystickButton8);
#endif
        }

        public static bool GetCancelDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.escapeKey.wasPressedThisFrame) ||
                   (pad != null && pad.startButton.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton7);
#endif
        }

        public static bool GetControllerBackDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            return pad != null && pad.buttonEast.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
        }

        public static int GetHotbarKeyDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb == null) return -1;
            if (kb.digit1Key.wasPressedThisFrame) return 0;
            if (kb.digit2Key.wasPressedThisFrame) return 1;
            if (kb.digit3Key.wasPressedThisFrame) return 2;
            if (kb.digit4Key.wasPressedThisFrame) return 3;
            if (kb.digit5Key.wasPressedThisFrame) return 4;
            return -1;
#else
            if (Input.GetKeyDown(KeyCode.Alpha1)) return 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return 1;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return 2;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return 3;
            if (Input.GetKeyDown(KeyCode.Alpha5)) return 4;
            return -1;
#endif
        }

        public static int GetHotbarCycleDir()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return 0;
            if (pad.rightShoulder.wasPressedThisFrame) return 1;
            if (pad.leftShoulder.wasPressedThisFrame) return -1;
            return 0;
#else
            if (Input.GetKeyDown(KeyCode.JoystickButton5)) return 1;
            if (Input.GetKeyDown(KeyCode.JoystickButton4)) return -1;
            return 0;
#endif
        }

        public static int GetAugmentControllerPick()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return -1;
            if (pad.leftShoulder.wasPressedThisFrame) return 0;
            if (pad.dpad.left.wasPressedThisFrame) return 1;
            if (pad.buttonNorth.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) return 2;
            if (pad.dpad.right.wasPressedThisFrame) return 3;
            if (pad.rightShoulder.wasPressedThisFrame) return 4;
            return -1;
#else
            if (Input.GetKeyDown(KeyCode.JoystickButton4)) return 0;
            if (Input.GetKeyDown(KeyCode.JoystickButton2)) return 1;
            if (Input.GetKeyDown(KeyCode.JoystickButton3)) return 2;
            if (Input.GetKeyDown(KeyCode.JoystickButton0)) return 3;
            if (Input.GetKeyDown(KeyCode.JoystickButton5)) return 4;
            return -1;
#endif
        }

        public static float GetScrollDelta()
        {
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            return mouse != null ? mouse.scroll.ReadValue().y : 0f;
#else
            return Input.mouseScrollDelta.y;
#endif
        }

        public static bool GetDashDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.spaceKey.wasPressedThisFrame) ||
                   (pad != null && pad.buttonSouth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        public static bool GetPingDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            var pad = Gamepad.current;
            return (mouse != null && mouse.middleButton.wasPressedThisFrame) ||
                   (pad != null && pad.dpad.up.wasPressedThisFrame);
#else
            return Input.GetMouseButtonDown(2);
#endif
        }

        public static bool GetKillstreakDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.fKey.wasPressedThisFrame) ||
                   (pad != null && pad.dpad.right.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.F);
#endif
        }

        public static int GetSpectateCycleDir()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.rightShoulder.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame) return 1;
                if (pad.leftShoulder.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame) return -1;
            }
            if (kb == null) return 0;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) return 1;
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) return -1;
            return 0;
#else
            if (Input.GetKeyDown(KeyCode.JoystickButton5) || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) return 1;
            if (Input.GetKeyDown(KeyCode.JoystickButton4) || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) return -1;
            return 0;
#endif
        }

        public static Vector2 GetOrbitalMapStick()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return Vector2.zero;
            Vector2 r = pad.rightStick.ReadValue();
            Vector2 l = pad.leftStick.ReadValue();
            Vector2 best = r.sqrMagnitude >= l.sqrMagnitude ? r : l;
            return best.sqrMagnitude > 0.02f ? best : Vector2.zero;
#else
            return Vector2.zero;
#endif
        }

        public static bool GetOrbitalPlaceDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || (_rtHeld && !_rtPrevHeld));
#else
            return Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        public static bool GetOrbitalUndoDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && kb.backspaceKey.wasPressedThisFrame) ||
                   (pad != null && pad.buttonWest.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton2);
#endif
        }

        public static bool GetOrbitalLaunchDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            return (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                   (pad != null && pad.buttonNorth.wasPressedThisFrame);
#else
            return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton3);
#endif
        }

        public static int GetUiHorizontalStep()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.right.wasPressedThisFrame) return 1;
                if (pad.dpad.left.wasPressedThisFrame) return -1;
            }
            return 0;
#else
            return 0;
#endif
        }

        public static Vector2 GetUiNavVector()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return Vector2.zero;
            Vector2 dpad = pad.dpad.ReadValue();
            if (dpad.sqrMagnitude > 0.20f)
                return dpad;

            Vector2 ls = pad.leftStick.ReadValue();
            if (ls.magnitude > 0.42f)
                return ls;
            return Vector2.zero;
#else
            return Vector2.zero;
#endif
        }

        public static bool GetUiConfirmDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            return pad != null && pad.buttonSouth.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        public static bool GetUiBackDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            return pad != null && pad.buttonEast.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
        }

        public static int GetUiTabCycleDir()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return 0;
            if (pad.rightShoulder.wasPressedThisFrame) return 1;
            if (pad.leftShoulder.wasPressedThisFrame) return -1;
            return 0;
#else
            if (Input.GetKeyDown(KeyCode.JoystickButton5)) return 1;
            if (Input.GetKeyDown(KeyCode.JoystickButton4)) return -1;
            return 0;
#endif
        }

        public static float GetUiScrollY()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad == null) return 0f;
            float y = pad.rightStick.ReadValue().y;
            return Mathf.Abs(y) > 0.25f ? y : 0f;
#else
            return 0f;
#endif
        }
    }
}
