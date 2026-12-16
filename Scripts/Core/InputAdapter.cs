using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CircleRoyale
{
    public enum BindableAction
    {
        MoveUp,
        MoveDown,
        MoveLeft,
        MoveRight,
        Fire,
        PrecisionAim,
        Reload,
        Interact,
        Dash,
        Sprint,
        Drop,
        Inventory,
        Map,
        Ping,
        Killstreak,
        SlotPrev,
        SlotNext,
        Slot1,
        Slot2,
        Slot3,
        Slot4,
        Slot5,
        Pause
    }

    [Serializable]
    public class KeybindEntry
    {
        public string action;
        public string kbm;
        public string controller;
    }

    [Serializable]
    public class KeybindSaveData
    {
        public int version = 1;
        public List<KeybindEntry> entries = new List<KeybindEntry>();
    }

    /// <summary>
    /// Unity 6000.7 safe input wrapper with automatic Keyboard+Mouse / Controller detection,
    /// full runtime keybind customization for both devices, and JSON file persistence.
    /// Supports both the new Input System package and Legacy Input Manager.
    /// </summary>
    public static class InputAdapter
    {
        public static bool IsUsingController { get; private set; }
        public static bool IsCapturingKeybind { get; set; }

        private const string ControllerSensPrefKey = "CR_ControllerSens";
        private const string KeybindFileName = "keybinds.json";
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

        // ────────────────────── REBINDABLE KEYBIND STORE + FILE PERSISTENCE ──────────────────────

        public struct ActionMeta
        {
            public BindableAction action;
            public string displayName;
            public bool supportsKbm;
            public bool supportsController;
            public string defaultKbm;
            public string defaultController;
        }

        public static readonly ActionMeta[] AllBindableActions =
        {
            new ActionMeta { action = BindableAction.MoveUp, displayName = "Hoch / Vorwärts", supportsKbm = true, supportsController = false, defaultKbm = "W", defaultController = "" },
            new ActionMeta { action = BindableAction.MoveDown, displayName = "Runter / Zurück", supportsKbm = true, supportsController = false, defaultKbm = "S", defaultController = "" },
            new ActionMeta { action = BindableAction.MoveLeft, displayName = "Nach Links", supportsKbm = true, supportsController = false, defaultKbm = "A", defaultController = "" },
            new ActionMeta { action = BindableAction.MoveRight, displayName = "Nach Rechts", supportsKbm = true, supportsController = false, defaultKbm = "D", defaultController = "" },
            new ActionMeta { action = BindableAction.Fire, displayName = "Schießen / Angriff", supportsKbm = true, supportsController = true, defaultKbm = "MouseLeft", defaultController = "RightTrigger" },
            new ActionMeta { action = BindableAction.PrecisionAim, displayName = "Präzisions-Zielen", supportsKbm = true, supportsController = true, defaultKbm = "MouseRight", defaultController = "LeftTrigger" },
            new ActionMeta { action = BindableAction.Reload, displayName = "Nachladen", supportsKbm = true, supportsController = true, defaultKbm = "R", defaultController = "ButtonWest" },
            new ActionMeta { action = BindableAction.Interact, displayName = "Aufheben / Kiste / Revive", supportsKbm = true, supportsController = true, defaultKbm = "E", defaultController = "ButtonEast" },
            new ActionMeta { action = BindableAction.Dash, displayName = "Dash / Ausweichen", supportsKbm = true, supportsController = true, defaultKbm = "Space", defaultController = "ButtonSouth" },
            new ActionMeta { action = BindableAction.Sprint, displayName = "Sprinten", supportsKbm = true, supportsController = true, defaultKbm = "LeftShift", defaultController = "LeftStickPress" },
            new ActionMeta { action = BindableAction.Drop, displayName = "Item ablegen", supportsKbm = true, supportsController = true, defaultKbm = "G", defaultController = "DpadDown" },
            new ActionMeta { action = BindableAction.Inventory, displayName = "Inventar & Augments", supportsKbm = true, supportsController = true, defaultKbm = "Tab", defaultController = "ButtonNorth" },
            new ActionMeta { action = BindableAction.Map, displayName = "Karte öffnen", supportsKbm = true, supportsController = true, defaultKbm = "M", defaultController = "DpadLeft" },
            new ActionMeta { action = BindableAction.Ping, displayName = "Squad-Ping", supportsKbm = true, supportsController = true, defaultKbm = "MouseMiddle", defaultController = "DpadUp" },
            new ActionMeta { action = BindableAction.Killstreak, displayName = "Killstreak aktivieren", supportsKbm = true, supportsController = true, defaultKbm = "F", defaultController = "DpadRight" },
            new ActionMeta { action = BindableAction.SlotPrev, displayName = "Vorheriger Slot", supportsKbm = true, supportsController = true, defaultKbm = "Q", defaultController = "LeftShoulder" },
            new ActionMeta { action = BindableAction.SlotNext, displayName = "Nächster Slot", supportsKbm = true, supportsController = true, defaultKbm = "C", defaultController = "RightShoulder" },
            new ActionMeta { action = BindableAction.Slot1, displayName = "Hotbar Slot 1", supportsKbm = true, supportsController = false, defaultKbm = "Digit1", defaultController = "" },
            new ActionMeta { action = BindableAction.Slot2, displayName = "Hotbar Slot 2", supportsKbm = true, supportsController = false, defaultKbm = "Digit2", defaultController = "" },
            new ActionMeta { action = BindableAction.Slot3, displayName = "Hotbar Slot 3", supportsKbm = true, supportsController = false, defaultKbm = "Digit3", defaultController = "" },
            new ActionMeta { action = BindableAction.Slot4, displayName = "Hotbar Slot 4", supportsKbm = true, supportsController = false, defaultKbm = "Digit4", defaultController = "" },
            new ActionMeta { action = BindableAction.Slot5, displayName = "Hotbar Slot 5", supportsKbm = true, supportsController = false, defaultKbm = "Digit5", defaultController = "" },
            new ActionMeta { action = BindableAction.Pause, displayName = "Pause / Optionen", supportsKbm = true, supportsController = true, defaultKbm = "Escape", defaultController = "Start" }
        };

        private static readonly Dictionary<BindableAction, string> _kbmBinds = new Dictionary<BindableAction, string>();
        private static readonly Dictionary<BindableAction, string> _ctrlBinds = new Dictionary<BindableAction, string>();
        private static bool _bindsLoaded;

        public static string KeybindsFilePath => Path.Combine(Application.persistentDataPath, KeybindFileName);

        private static void EnsureBindsLoaded()
        {
            if (_bindsLoaded) return;
            _bindsLoaded = true;
            ApplyDefaultsInternal();
            LoadKeybindsFromFile();
        }

        private static void ApplyDefaultsInternal()
        {
            _kbmBinds.Clear();
            _ctrlBinds.Clear();
            for (int i = 0; i < AllBindableActions.Length; i++)
            {
                var m = AllBindableActions[i];
                if (m.supportsKbm) _kbmBinds[m.action] = m.defaultKbm;
                if (m.supportsController) _ctrlBinds[m.action] = m.defaultController;
            }
        }

        public static void LoadKeybindsFromFile()
        {
            try
            {
                string path = KeybindsFilePath;
                if (!File.Exists(path)) return;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return;
                var data = JsonUtility.FromJson<KeybindSaveData>(json);
                if (data == null || data.entries == null) return;

                for (int i = 0; i < data.entries.Count; i++)
                {
                    var e = data.entries[i];
                    if (e == null || string.IsNullOrEmpty(e.action)) continue;
                    if (!Enum.TryParse<BindableAction>(e.action, true, out var act)) continue;
                    if (!string.IsNullOrEmpty(e.kbm)) _kbmBinds[act] = e.kbm;
                    if (!string.IsNullOrEmpty(e.controller)) _ctrlBinds[act] = e.controller;
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InputAdapter] Keybinds laden fehlgeschlagen: {ex.Message}");
            }
        }

        public static void SaveKeybindsToFile()
        {
            EnsureBindsLoaded();
            try
            {
                var data = new KeybindSaveData();
                for (int i = 0; i < AllBindableActions.Length; i++)
                {
                    var m = AllBindableActions[i];
                    data.entries.Add(new KeybindEntry
                    {
                        action = m.action.ToString(),
                        kbm = m.supportsKbm && _kbmBinds.TryGetValue(m.action, out var k) ? k : "",
                        controller = m.supportsController && _ctrlBinds.TryGetValue(m.action, out var c) ? c : ""
                    });
                }
                string dir = Path.GetDirectoryName(KeybindsFilePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(KeybindsFilePath, JsonUtility.ToJson(data, true));
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[InputAdapter] Keybinds speichern fehlgeschlagen: {ex.Message}");
            }
        }

        public static void ResetKeybindsToDefault(bool kbm = true, bool controller = true)
        {
            EnsureBindsLoaded();
            for (int i = 0; i < AllBindableActions.Length; i++)
            {
                var m = AllBindableActions[i];
                if (kbm && m.supportsKbm) _kbmBinds[m.action] = m.defaultKbm;
                if (controller && m.supportsController) _ctrlBinds[m.action] = m.defaultController;
            }
            SaveKeybindsToFile();
        }

        public static string GetBindingToken(BindableAction action, bool forController)
        {
            EnsureBindsLoaded();
            var dict = forController ? _ctrlBinds : _kbmBinds;
            if (dict.TryGetValue(action, out var tok) && !string.IsNullOrEmpty(tok))
                return tok;
            for (int i = 0; i < AllBindableActions.Length; i++)
            {
                if (AllBindableActions[i].action == action)
                    return forController ? AllBindableActions[i].defaultController : AllBindableActions[i].defaultKbm;
            }
            return "";
        }

        public static void SetBindingToken(BindableAction action, bool forController, string token)
        {
            EnsureBindsLoaded();
            if (string.IsNullOrEmpty(token)) return;
            var dict = forController ? _ctrlBinds : _kbmBinds;
            string oldToken = dict.TryGetValue(action, out var cur) ? cur : "";

            // Swap with any conflicting action on the same device so no action becomes unbound
            BindableAction? conflict = null;
            foreach (var kvp in dict)
            {
                if (kvp.Key != action && kvp.Value == token)
                {
                    conflict = kvp.Key;
                    break;
                }
            }
            if (conflict.HasValue && !string.IsNullOrEmpty(oldToken))
                dict[conflict.Value] = oldToken;

            dict[action] = token;
            SaveKeybindsToFile();
        }

        public static string GetBindingLabel(BindableAction action, bool forController)
        {
            string tok = GetBindingToken(action, forController);
            return forController ? FormatControllerToken(tok) : FormatKbmToken(tok);
        }

        public static string GetPromptTag(BindableAction action)
        {
            return $"[{GetBindingLabel(action, IsUsingController)}]";
        }

        public static string FormatKbmToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return "-";
            return token switch
            {
                "MouseLeft" => "LMB",
                "MouseRight" => "RMB",
                "MouseMiddle" => "MMB",
                "MouseBack" => "MB4",
                "MouseForward" => "MB5",
                "Space" => "SPACE",
                "LeftShift" => "L-SHIFT",
                "RightShift" => "R-SHIFT",
                "LeftCtrl" => "L-CTRL",
                "RightCtrl" => "R-CTRL",
                "LeftAlt" => "L-ALT",
                "RightAlt" => "ALT GR",
                "Tab" => "TAB",
                "Escape" => "ESC",
                "Backspace" => "BACK",
                "Enter" => "ENTER",
                "UpArrow" => "▲",
                "DownArrow" => "▼",
                "LeftArrow" => "◀",
                "RightArrow" => "▶",
                "Digit0" => "0",
                "Digit1" => "1",
                "Digit2" => "2",
                "Digit3" => "3",
                "Digit4" => "4",
                "Digit5" => "5",
                "Digit6" => "6",
                "Digit7" => "7",
                "Digit8" => "8",
                "Digit9" => "9",
                _ => token.ToUpperInvariant()
            };
        }

        public static string FormatControllerToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return "-";
            return token switch
            {
                "ButtonSouth" => "A",
                "ButtonEast" => "B",
                "ButtonWest" => "X",
                "ButtonNorth" => "Y",
                "LeftShoulder" => "LB",
                "RightShoulder" => "RB",
                "LeftTrigger" => "LT",
                "RightTrigger" => "RT",
                "LeftStickPress" => "L3",
                "RightStickPress" => "R3",
                "DpadUp" => "DP ▲",
                "DpadDown" => "DP ▼",
                "DpadLeft" => "DP ◀",
                "DpadRight" => "DP ▶",
                "Start" => "Start",
                "Select" => "Select",
                _ => token
            };
        }

        // ────────────────────── DEVICE & FRAME STATE POLLING ──────────────────────

        private static int _lastPollFrame = -1;
        private static bool _controllerSprintLatched;
        private static Vector2 _lastLegacyMousePos;
        private static bool _hasLegacyMousePos;

#if ENABLE_INPUT_SYSTEM
        private static uint _padCurMask;
        private static uint _padPrevMask;

        private static readonly string[] _padMaskTokens =
        {
            "ButtonSouth", "ButtonEast", "ButtonWest", "ButtonNorth",
            "LeftShoulder", "RightShoulder", "LeftTrigger", "RightTrigger",
            "LeftStickPress", "RightStickPress",
            "DpadUp", "DpadDown", "DpadLeft", "DpadRight",
            "Start", "Select"
        };

        private static uint BuildPadMask(Gamepad pad)
        {
            if (pad == null) return 0u;
            uint m = 0u;
            if (pad.buttonSouth.isPressed) m |= 1u << 0;
            if (pad.buttonEast.isPressed) m |= 1u << 1;
            if (pad.buttonWest.isPressed) m |= 1u << 2;
            if (pad.buttonNorth.isPressed) m |= 1u << 3;
            if (pad.leftShoulder.isPressed) m |= 1u << 4;
            if (pad.rightShoulder.isPressed) m |= 1u << 5;
            if (pad.leftTrigger.ReadValue() > 0.30f) m |= 1u << 6;
            if (pad.rightTrigger.ReadValue() > 0.35f) m |= 1u << 7;
            if (pad.leftStickButton.isPressed) m |= 1u << 8;
            if (pad.rightStickButton.isPressed) m |= 1u << 9;
            if (pad.dpad.up.isPressed) m |= 1u << 10;
            if (pad.dpad.down.isPressed) m |= 1u << 11;
            if (pad.dpad.left.isPressed) m |= 1u << 12;
            if (pad.dpad.right.isPressed) m |= 1u << 13;
            if (pad.startButton.isPressed) m |= 1u << 14;
            if (pad.selectButton.isPressed) m |= 1u << 15;
            return m;
        }

        private static int PadTokenToBit(string token)
        {
            for (int i = 0; i < _padMaskTokens.Length; i++)
            {
                if (_padMaskTokens[i] == token) return i;
            }
            return -1;
        }
#else
        private static bool _rtHeld;
        private static bool _rtPrevHeld;
        private static bool _ltHeld;
#endif

        public static void PollActiveDevice()
        {
            EnsureBindsLoaded();
            if (_lastPollFrame == Time.frameCount) return;
            _lastPollFrame = Time.frameCount;

#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            _padPrevMask = _padCurMask;
            _padCurMask = BuildPadMask(pad);

            bool controllerActivity = false;
            if (pad != null)
            {
                if (_padCurMask != 0u ||
                    pad.leftStick.ReadValue().sqrMagnitude > 0.04f ||
                    pad.rightStick.ReadValue().sqrMagnitude > 0.04f ||
                    pad.leftTrigger.ReadValue() > 0.15f ||
                    pad.rightTrigger.ReadValue() > 0.15f)
                {
                    controllerActivity = true;
                }

                if (pad.leftStick.ReadValue().sqrMagnitude < 0.025f)
                    _controllerSprintLatched = false;
                else if (IsPadTokenDown(GetBindingToken(BindableAction.Sprint, true)))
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
            if (!controllerActivity && (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.35f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.35f))
                controllerActivity = true;

            Vector2 curMouse = Input.mousePosition;
            bool mouseMoved = _hasLegacyMousePos && (curMouse - _lastLegacyMousePos).sqrMagnitude > 6f;
            _lastLegacyMousePos = curMouse;
            _hasLegacyMousePos = true;

            bool kbmActivity = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButtonDown(2) || mouseMoved;
            if (!kbmActivity && Input.anyKeyDown && !controllerActivity)
                kbmActivity = true;

            if (controllerActivity)
                IsUsingController = true;
            else if (kbmActivity)
                IsUsingController = false;
#endif
        }

        // ────────────────────── TOKEN MATCHING & REBIND CAPTURE ──────────────────────

#if ENABLE_INPUT_SYSTEM
        private static bool IsPadTokenHeld(string token)
        {
            int bit = PadTokenToBit(token);
            return bit >= 0 && (_padCurMask & (1u << bit)) != 0u;
        }

        private static bool IsPadTokenDown(string token)
        {
            int bit = PadTokenToBit(token);
            return bit >= 0 && (_padCurMask & (1u << bit)) != 0u && (_padPrevMask & (1u << bit)) == 0u;
        }

        private static Key? TokenToInputSystemKey(string token)
        {
            if (string.IsNullOrEmpty(token)) return null;
            if (Enum.TryParse<Key>(token, true, out var parsed) && parsed != Key.None)
                return parsed;
            return null;
        }

        private static string InputSystemKeyToToken(Key key)
        {
            return key.ToString();
        }
#else
        private static KeyCode TokenToLegacyKey(string token)
        {
            if (string.IsNullOrEmpty(token)) return KeyCode.None;
            if (token.StartsWith("Digit") && token.Length == 6 && char.IsDigit(token[5]))
                return (KeyCode)((int)KeyCode.Alpha0 + (token[5] - '0'));
            return token switch
            {
                "Enter" => KeyCode.Return,
                "ButtonSouth" => KeyCode.JoystickButton0,
                "ButtonEast" => KeyCode.JoystickButton1,
                "ButtonWest" => KeyCode.JoystickButton2,
                "ButtonNorth" => KeyCode.JoystickButton3,
                "LeftShoulder" => KeyCode.JoystickButton4,
                "RightShoulder" => KeyCode.JoystickButton5,
                "Select" => KeyCode.JoystickButton6,
                "Start" => KeyCode.JoystickButton7,
                "LeftStickPress" => KeyCode.JoystickButton8,
                "RightStickPress" => KeyCode.JoystickButton9,
                _ => Enum.TryParse<KeyCode>(token, true, out var kc) ? kc : KeyCode.None
            };
        }
#endif

        private static bool IsKbmTokenHeld(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (token == "MouseLeft") return mouse.leftButton.isPressed;
                if (token == "MouseRight") return mouse.rightButton.isPressed;
                if (token == "MouseMiddle") return mouse.middleButton.isPressed;
                if (token == "MouseBack") return mouse.backButton.isPressed;
                if (token == "MouseForward") return mouse.forwardButton.isPressed;
            }
            var kb = Keyboard.current;
            var k = TokenToInputSystemKey(token);
            return kb != null && k.HasValue && kb[k.Value].isPressed;
#else
            if (token == "MouseLeft") return Input.GetMouseButton(0);
            if (token == "MouseRight") return Input.GetMouseButton(1);
            if (token == "MouseMiddle") return Input.GetMouseButton(2);
            if (token == "MouseBack") return Input.GetMouseButton(3);
            if (token == "MouseForward") return Input.GetMouseButton(4);
            var kc = TokenToLegacyKey(token);
            return kc != KeyCode.None && Input.GetKey(kc);
#endif
        }

        private static bool IsKbmTokenDown(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
#if ENABLE_INPUT_SYSTEM
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (token == "MouseLeft") return mouse.leftButton.wasPressedThisFrame;
                if (token == "MouseRight") return mouse.rightButton.wasPressedThisFrame;
                if (token == "MouseMiddle") return mouse.middleButton.wasPressedThisFrame;
                if (token == "MouseBack") return mouse.backButton.wasPressedThisFrame;
                if (token == "MouseForward") return mouse.forwardButton.wasPressedThisFrame;
            }
            var kb = Keyboard.current;
            var k = TokenToInputSystemKey(token);
            return kb != null && k.HasValue && kb[k.Value].wasPressedThisFrame;
#else
            if (token == "MouseLeft") return Input.GetMouseButtonDown(0);
            if (token == "MouseRight") return Input.GetMouseButtonDown(1);
            if (token == "MouseMiddle") return Input.GetMouseButtonDown(2);
            if (token == "MouseBack") return Input.GetMouseButtonDown(3);
            if (token == "MouseForward") return Input.GetMouseButtonDown(4);
            var kc = TokenToLegacyKey(token);
            return kc != KeyCode.None && Input.GetKeyDown(kc);
#endif
        }

        private static bool IsControllerTokenHeld(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
#if ENABLE_INPUT_SYSTEM
            return IsPadTokenHeld(token);
#else
            var kc = TokenToLegacyKey(token);
            return kc != KeyCode.None && Input.GetKey(kc);
#endif
        }

        private static bool IsControllerTokenDown(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
#if ENABLE_INPUT_SYSTEM
            return IsPadTokenDown(token);
#else
            var kc = TokenToLegacyKey(token);
            return kc != KeyCode.None && Input.GetKeyDown(kc);
#endif
        }

        private static bool IsActionHeld(BindableAction action)
        {
            EnsureBindsLoaded();
            return IsKbmTokenHeld(GetBindingToken(action, false)) ||
                   IsControllerTokenHeld(GetBindingToken(action, true));
        }

        private static bool IsActionDown(BindableAction action)
        {
            EnsureBindsLoaded();
            return IsKbmTokenDown(GetBindingToken(action, false)) ||
                   IsControllerTokenDown(GetBindingToken(action, true));
        }

        public static bool TryCaptureKeyboardMouseBind(out string token, out bool cancelled)
        {
            token = null;
            cancelled = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    cancelled = true;
                    return true;
                }
                foreach (var kCtrl in kb.allKeys)
                {
                    if (kCtrl == null || !kCtrl.wasPressedThisFrame) continue;
                    if (kCtrl.keyCode == Key.None || kCtrl.keyCode == Key.LeftMeta || kCtrl.keyCode == Key.RightMeta)
                        continue;
                    token = InputSystemKeyToToken(kCtrl.keyCode);
                    return true;
                }
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame) { token = "MouseLeft"; return true; }
                if (mouse.rightButton.wasPressedThisFrame) { token = "MouseRight"; return true; }
                if (mouse.middleButton.wasPressedThisFrame) { token = "MouseMiddle"; return true; }
                if (mouse.backButton.wasPressedThisFrame) { token = "MouseBack"; return true; }
                if (mouse.forwardButton.wasPressedThisFrame) { token = "MouseForward"; return true; }
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                cancelled = true;
                return true;
            }
            if (Input.GetMouseButtonDown(0)) { token = "MouseLeft"; return true; }
            if (Input.GetMouseButtonDown(1)) { token = "MouseRight"; return true; }
            if (Input.GetMouseButtonDown(2)) { token = "MouseMiddle"; return true; }
            foreach (KeyCode kc in Enum.GetValues(typeof(KeyCode)))
            {
                if (kc == KeyCode.None || kc >= KeyCode.Mouse0) continue;
                if (Input.GetKeyDown(kc))
                {
                    string s = kc.ToString();
                    if (s.StartsWith("Alpha") && s.Length == 6) s = "Digit" + s[5];
                    else if (kc == KeyCode.Return) s = "Enter";
                    token = s;
                    return true;
                }
            }
#endif
            return false;
        }

        public static bool TryCaptureControllerBind(out string token, out bool cancelled)
        {
            PollActiveDevice();
            token = null;
            cancelled = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                cancelled = true;
                return true;
            }
            if (Gamepad.current != null)
            {
                for (int i = 0; i < _padMaskTokens.Length; i++)
                {
                    if (IsPadTokenDown(_padMaskTokens[i]))
                    {
                        token = _padMaskTokens[i];
                        return true;
                    }
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                cancelled = true;
                return true;
            }
            string[] legacyTokens = { "ButtonSouth", "ButtonEast", "ButtonWest", "ButtonNorth", "LeftShoulder", "RightShoulder", "Select", "Start", "LeftStickPress", "RightStickPress" };
            for (int i = 0; i < legacyTokens.Length; i++)
            {
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0 + i)))
                {
                    token = legacyTokens[i];
                    return true;
                }
            }
#endif
            return false;
        }

        // ────────────────────── GAMEPLAY & UI QUERIES ──────────────────────

        public static Vector2 GetMoveVector()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            Vector2 kbVec = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveLeft, false)) || kb.leftArrowKey.isPressed) kbVec.x -= 1f;
                if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveRight, false)) || kb.rightArrowKey.isPressed) kbVec.x += 1f;
                if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveDown, false)) || kb.downArrowKey.isPressed) kbVec.y -= 1f;
                if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveUp, false)) || kb.upArrowKey.isPressed) kbVec.y += 1f;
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
            Vector2 v = Vector2.zero;
            if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveLeft, false)) || Input.GetKey(KeyCode.LeftArrow)) v.x -= 1f;
            if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveRight, false)) || Input.GetKey(KeyCode.RightArrow)) v.x += 1f;
            if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveDown, false)) || Input.GetKey(KeyCode.DownArrow)) v.y -= 1f;
            if (IsKbmTokenHeld(GetBindingToken(BindableAction.MoveUp, false)) || Input.GetKey(KeyCode.UpArrow)) v.y += 1f;
            if (v.sqrMagnitude < 0.01f)
                v = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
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
            return IsActionHeld(BindableAction.PrecisionAim);
        }

        public static bool GetFireHeld()
        {
            PollActiveDevice();
            return IsActionHeld(BindableAction.Fire);
        }

        public static bool GetFireDown()
        {
            PollActiveDevice();
            return IsActionDown(BindableAction.Fire);
        }

        public static bool GetReloadDown()
        {
            PollActiveDevice();
            return IsActionDown(BindableAction.Reload);
        }

        public static bool GetInteractDown()
        {
            PollActiveDevice();
            return IsActionDown(BindableAction.Interact);
        }

        public static bool GetInteractHeld()
        {
            PollActiveDevice();
            return IsActionHeld(BindableAction.Interact);
        }

        public static bool GetDropDown()
        {
            PollActiveDevice();
            return IsActionDown(BindableAction.Drop);
        }

        public static bool GetInventoryToggleDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            bool extraI = kb != null && kb.iKey.wasPressedThisFrame && GetBindingToken(BindableAction.Inventory, false) == "Tab";
            return IsActionDown(BindableAction.Inventory) || extraI;
#else
            return IsActionDown(BindableAction.Inventory) || (GetBindingToken(BindableAction.Inventory, false) == "Tab" && Input.GetKeyDown(KeyCode.I));
#endif
        }

        public static bool GetMapToggleDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            bool extraSel = pad != null && pad.selectButton.wasPressedThisFrame && GetBindingToken(BindableAction.Map, true) == "DpadLeft";
            return IsActionDown(BindableAction.Map) || extraSel;
#else
            return IsActionDown(BindableAction.Map) || (GetBindingToken(BindableAction.Map, true) == "DpadLeft" && Input.GetKeyDown(KeyCode.JoystickButton6));
#endif
        }

        public static bool GetSprintHeld()
        {
            PollActiveDevice();
            return IsKbmTokenHeld(GetBindingToken(BindableAction.Sprint, false)) ||
                   IsControllerTokenHeld(GetBindingToken(BindableAction.Sprint, true)) ||
                   _controllerSprintLatched;
        }

        public static bool GetCancelDown()
        {
            PollActiveDevice();
            if (IsCapturingKeybind) return false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            bool esc = kb != null && kb.escapeKey.wasPressedThisFrame;
            return esc || IsActionDown(BindableAction.Pause);
#else
            return Input.GetKeyDown(KeyCode.Escape) || IsActionDown(BindableAction.Pause);
#endif
        }

        public static bool GetControllerBackDown()
        {
            PollActiveDevice();
            if (IsCapturingKeybind) return false;
#if ENABLE_INPUT_SYSTEM
            return IsPadTokenDown("ButtonEast");
#else
            return Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
        }

        public static int GetHotbarKeyDown()
        {
            PollActiveDevice();
            if (IsKbmTokenDown(GetBindingToken(BindableAction.Slot1, false))) return 0;
            if (IsKbmTokenDown(GetBindingToken(BindableAction.Slot2, false))) return 1;
            if (IsKbmTokenDown(GetBindingToken(BindableAction.Slot3, false))) return 2;
            if (IsKbmTokenDown(GetBindingToken(BindableAction.Slot4, false))) return 3;
            if (IsKbmTokenDown(GetBindingToken(BindableAction.Slot5, false))) return 4;
            return -1;
        }

        public static int GetHotbarCycleDir()
        {
            PollActiveDevice();
            if (IsControllerTokenDown(GetBindingToken(BindableAction.SlotNext, true))) return 1;
            if (IsControllerTokenDown(GetBindingToken(BindableAction.SlotPrev, true))) return -1;
            if (IsKbmTokenDown(GetBindingToken(BindableAction.SlotNext, false))) return 1;
            if (IsKbmTokenDown(GetBindingToken(BindableAction.SlotPrev, false))) return -1;
            return 0;
        }

        public static int GetAugmentControllerPick()
        {
            PollActiveDevice();
            if (IsCapturingKeybind) return -1;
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
            return IsActionDown(BindableAction.Dash);
        }

        public static bool GetPingDown()
        {
            PollActiveDevice();
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            bool extraQ = kb != null && kb.qKey.wasPressedThisFrame && GetBindingToken(BindableAction.Ping, false) == "MouseMiddle" &&
                          GetBindingToken(BindableAction.SlotPrev, false) != "Q";
            return IsActionDown(BindableAction.Ping) || extraQ;
#else
            return IsActionDown(BindableAction.Ping);
#endif
        }

        public static bool GetKillstreakDown()
        {
            PollActiveDevice();
            return IsActionDown(BindableAction.Killstreak);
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
            return pad != null && (pad.buttonSouth.wasPressedThisFrame || IsPadTokenDown("RightTrigger"));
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
            float hx = Input.GetAxisRaw("Horizontal");
            return Mathf.Abs(hx) > 0.65f ? (hx > 0f ? 1 : -1) : 0;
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
            float hx = Input.GetAxisRaw("Horizontal");
            float hy = Input.GetAxisRaw("Vertical");
            Vector2 v = new Vector2(hx, hy);
            return v.magnitude > 0.42f ? v : Vector2.zero;
#endif
        }

        public static bool GetUiConfirmDown()
        {
            PollActiveDevice();
            if (IsCapturingKeybind) return false;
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
            if (IsCapturingKeybind) return false;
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
            if (IsCapturingKeybind) return 0;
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
            float y = Input.GetAxisRaw("Vertical");
            return Mathf.Abs(y) > 0.45f ? y : 0f;
#endif
        }
    }
}
