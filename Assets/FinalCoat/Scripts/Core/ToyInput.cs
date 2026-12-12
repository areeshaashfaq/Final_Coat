using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace FinalCoat{
    public enum ControlScheme { WASD, Arrows }
    public enum GameKey { Left, Right, Jump, Tug, Hold }
    public enum PadButton { South, East, West, North, LeftShoulder, RightShoulder, LeftTrigger, RightTrigger }
    public static class ToyInput{
        public const float StickDeadZone = 0.25f;
        public static event Action BindingsChanged;
        public static readonly GameKey[] Actions = { GameKey.Left, GameKey.Right, GameKey.Jump, GameKey.Hold, GameKey.Tug };
        const string Prefix = "FinalCoat.Bind.";
        static readonly Key[,] DefaultKeys = {
            { Key.A, Key.D, Key.W, Key.LeftShift, Key.S },
            { Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.RightShift, Key.DownArrow }
        };
        static readonly PadButton[] DefaultPads = { PadButton.South, PadButton.South, PadButton.South, PadButton.West, PadButton.East };
        static Key[,] keys;
        static PadButton[,] pads;
        public static int PlayerOf(ControlScheme scheme) => scheme == ControlScheme.Arrows ? 1 : 0;
        public static float Horizontal(ControlScheme scheme){
            int p = PlayerOf(scheme);
            float x = 0f;
            if (KeyHeld(p, GameKey.Left)) x -= 1f;
            if (KeyHeld(p, GameKey.Right)) x += 1f;
            if (x == 0f) x = PadHorizontal(p);
            return x;
        }

        public static bool Held(ControlScheme scheme, GameKey key){
            int p = PlayerOf(scheme);
            if (key == GameKey.Left || key == GameKey.Right) return KeyHeld(p, key);
            return KeyHeld(p, key) || PadHeld(p, key);
        }

        public static bool Pressed(ControlScheme scheme, GameKey key){
            int p = PlayerOf(scheme);
            return KeyPressed(p, key) || PadPressed(p, key);
        }

        public static bool Released(ControlScheme scheme, GameKey key){
            int p = PlayerOf(scheme);
            return KeyReleased(p, key) || PadReleased(p, key);
        }

        public static bool PausePressed => RawPressed(Key.Escape) || AnyPad(true);
        public static bool RestartPressed => RawPressed(Key.R) || AnyPad(false);
        public static bool HelpPressed => RawPressed(Key.F1);
        public static bool BackPressed => RawPressed(Key.Escape) || AnyPadBack();
        public static bool CancelPressed => RawPressed(Key.Escape);
        public static Key GetKey(int player, GameKey key){
            Load();
            return keys[player, (int)key];
        }

        public static PadButton GetPad(int player, GameKey key){
            Load();
            return pads[player, (int)key];
        }

        public static void SetKey(int player, GameKey key, Key value){
            Load();
            keys[player, (int)key] = value;
            PlayerPrefs.SetInt(Prefix + "Key" + player + "." + key, (int)value);
            PlayerPrefs.Save();
            BindingsChanged?.Invoke();
        }

        public static void SetPad(int player, GameKey key, PadButton value){
            Load();
            pads[player, (int)key] = value;
            PlayerPrefs.SetInt(Prefix + "Pad" + player + "." + key, (int)value);
            PlayerPrefs.Save();
            BindingsChanged?.Invoke();
        }

        public static void ResetBindings(){
            for (int p = 0; p < 2; p++){
                foreach (GameKey key in Enum.GetValues(typeof(GameKey))){
                    PlayerPrefs.DeleteKey(Prefix + "Key" + p + "." + key);
                    PlayerPrefs.DeleteKey(Prefix + "Pad" + p + "." + key);
                }
            }
            PlayerPrefs.Save();
            keys = null;
            Load();
            BindingsChanged?.Invoke();
        }

        static void Load(){
            if (keys != null) return;
            keys = new Key[2, 5];
            pads = new PadButton[2, 5];
            for (int p = 0; p < 2; p++){
                foreach (GameKey key in Enum.GetValues(typeof(GameKey))){
                    int k = (int)key;
                    keys[p, k] = (Key)PlayerPrefs.GetInt(Prefix + "Key" + p + "." + key, (int)DefaultKeys[p, k]);
                    pads[p, k] = (PadButton)PlayerPrefs.GetInt(Prefix + "Pad" + p + "." + key, (int)DefaultPads[k]);
                }
            }
        }

        public static string ActionName(GameKey key){
            switch (key){
                case GameKey.Left: return "Move left";
                case GameKey.Right: return "Move right";
                case GameKey.Jump: return "Jump";
                case GameKey.Hold: return "Hold on";
                default: return "Strand";
            }
        }

        public static string KeyName(Key key){
            var keyboard = Keyboard.current;
            if (keyboard != null && key != Key.None){
                string name = keyboard[key].displayName;
                if (!string.IsNullOrEmpty(name)) return name;
            }
            return key.ToString();
        }

        public static string PadName(PadButton button){
            switch (button){
                case PadButton.South: return "A";
                case PadButton.East: return "B";
                case PadButton.West: return "X";
                case PadButton.North: return "Y";
                case PadButton.LeftShoulder: return "LB";
                case PadButton.RightShoulder: return "RB";
                case PadButton.LeftTrigger: return "LT";
                default: return "RT";
            }
        }

        public static bool TryReadKey(out Key key){
            key = Key.None;
            var keyboard = Keyboard.current;
            if (keyboard == null) return false;
            foreach (var control in keyboard.allKeys){
                if (control == null || !control.wasPressedThisFrame) continue;
                if (control.keyCode == Key.Escape || control.keyCode == Key.F1) continue;
                key = control.keyCode;
                return true;
            }
            return false;
        }

        public static bool TryReadPad(int player, out PadButton button){
            button = PadButton.South;
            var pad = Pad(player);
            if (pad == null) return false;
            foreach (PadButton b in Enum.GetValues(typeof(PadButton))){
                if (!PadControl(pad, b).wasPressedThisFrame) continue;
                button = b;
                return true;
            }
            return false;
        }

        static Gamepad Pad(int index){
            var all = Gamepad.all;
            return index < all.Count ? all[index] : null;
        }

        static ButtonControl PadControl(Gamepad pad, PadButton button){
            switch (button){
                case PadButton.South: return pad.buttonSouth;
                case PadButton.East: return pad.buttonEast;
                case PadButton.West: return pad.buttonWest;
                case PadButton.North: return pad.buttonNorth;
                case PadButton.LeftShoulder: return pad.leftShoulder;
                case PadButton.RightShoulder: return pad.rightShoulder;
                case PadButton.LeftTrigger: return pad.leftTrigger;
                default: return pad.rightTrigger;
            }
        }

        static ButtonControl PadKey(Gamepad pad, int player, GameKey key){
            if (key == GameKey.Left) return pad.dpad.left;
            if (key == GameKey.Right) return pad.dpad.right;
            return PadControl(pad, GetPad(player, key));
        }

        static float PadHorizontal(int index){
            var pad = Pad(index);
            if (pad == null) return 0f;
            float x = pad.leftStick.x.ReadValue();
            if (Mathf.Abs(x) < StickDeadZone) x = 0f;
            if (pad.dpad.left.isPressed) x = -1f;
            if (pad.dpad.right.isPressed) x = 1f;
            return Mathf.Clamp(x, -1f, 1f);
        }

        static bool PadHeld(int player, GameKey key){
            var pad = Pad(player);
            return pad != null && PadKey(pad, player, key).isPressed;
        }

        static bool PadPressed(int player, GameKey key){
            var pad = Pad(player);
            return pad != null && PadKey(pad, player, key).wasPressedThisFrame;
        }

        static bool PadReleased(int player, GameKey key){
            var pad = Pad(player);
            return pad != null && PadKey(pad, player, key).wasReleasedThisFrame;
        }

        static bool AnyPadBack(){
            foreach (var pad in Gamepad.all)
                if (pad.buttonEast.wasPressedThisFrame) return true;
            return false;
        }

        static bool AnyPad(bool start){
            foreach (var pad in Gamepad.all){
                var button = start ? pad.startButton : pad.buttonNorth;
                if (button.wasPressedThisFrame) return true;
            }
            return false;
        }

        static KeyControl Control(int player, GameKey key){
            var keyboard = Keyboard.current;
            var k = GetKey(player, key);
            if (keyboard == null || k == Key.None) return null;
            return keyboard[k];
        }

        static bool KeyHeld(int player, GameKey key){
            var c = Control(player, key);
            return c != null && c.isPressed;
        }

        static bool KeyPressed(int player, GameKey key){
            var c = Control(player, key);
            return c != null && c.wasPressedThisFrame;
        }

        static bool KeyReleased(int player, GameKey key){
            var c = Control(player, key);
            return c != null && c.wasReleasedThisFrame;
        }

        static bool RawPressed(Key key){
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard[key].wasPressedThisFrame;
        }
    }
}
