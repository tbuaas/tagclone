using UnityEngine;
using TagGame.Core;

namespace TagGame.Input
{
    /// <summary>
    /// Keyboard input for a specific player slot (up to 5 keyboard players).
    /// Key bindings match the PyGame version exactly.
    /// </summary>
    public class KeyboardInputProvider : IInputProvider
    {
        private readonly int playerIndex;
        private bool prevJump;
        private bool prevUp, prevDown, prevLeft, prevRight;
        private bool prevConfirm, prevBack, prevPause;

        // Key bindings per player (matching PyGame KEYBOARD_BINDINGS)
        private static readonly KeyCode[][] BINDINGS = {
            // P1: WASD
            new[] { KeyCode.A, KeyCode.D, KeyCode.W },
            // P2: Arrow keys
            new[] { KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow },
            // P3: IJKL (JL move, I jump)
            new[] { KeyCode.J, KeyCode.L, KeyCode.I },
            // P4: Numpad
            new[] { KeyCode.Keypad4, KeyCode.Keypad6, KeyCode.Keypad8 },
            // P5: TFGH area
            new[] { KeyCode.F, KeyCode.H, KeyCode.T },
        };

        public KeyboardInputProvider(int playerIndex)
        {
            this.playerIndex = playerIndex;
        }

        public bool IsConnected => playerIndex < BINDINGS.Length;

        public bool GetLeft()
        {
            if (playerIndex >= BINDINGS.Length) return false;
            return UnityEngine.Input.GetKey(BINDINGS[playerIndex][0]);
        }

        public bool GetRight()
        {
            if (playerIndex >= BINDINGS.Length) return false;
            return UnityEngine.Input.GetKey(BINDINGS[playerIndex][1]);
        }

        public bool GetJumpPressed()
        {
            if (playerIndex >= BINDINGS.Length) return false;
            bool held = UnityEngine.Input.GetKey(BINDINGS[playerIndex][2]);
            bool pressed = held && !prevJump;
            prevJump = held;
            return pressed;
        }

        public bool GetJumpHeld()
        {
            if (playerIndex >= BINDINGS.Length) return false;
            return UnityEngine.Input.GetKey(BINDINGS[playerIndex][2]);
        }

        // Menu navigation (only player 1 keyboard controls menus)
        public bool GetMenuUp()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.UpArrow) || UnityEngine.Input.GetKey(KeyCode.W);
            bool pressed = cur && !prevUp;
            prevUp = cur;
            return pressed;
        }

        public bool GetMenuDown()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.DownArrow) || UnityEngine.Input.GetKey(KeyCode.S);
            bool pressed = cur && !prevDown;
            prevDown = cur;
            return pressed;
        }

        public bool GetMenuLeft()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.LeftArrow) || UnityEngine.Input.GetKey(KeyCode.A);
            bool pressed = cur && !prevLeft;
            prevLeft = cur;
            return pressed;
        }

        public bool GetMenuRight()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.RightArrow) || UnityEngine.Input.GetKey(KeyCode.D);
            bool pressed = cur && !prevRight;
            prevRight = cur;
            return pressed;
        }

        public bool GetMenuConfirm()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.Return) || UnityEngine.Input.GetKey(KeyCode.Space);
            bool pressed = cur && !prevConfirm;
            prevConfirm = cur;
            return pressed;
        }

        public bool GetMenuBack()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.Escape);
            bool pressed = cur && !prevBack;
            prevBack = cur;
            return pressed;
        }

        public bool GetPause()
        {
            bool cur = UnityEngine.Input.GetKey(KeyCode.Escape);
            bool pressed = cur && !prevPause;
            prevPause = cur;
            return pressed;
        }

        /// <summary>Get the key name for display in UI.</summary>
        public static string GetControlDescription(int playerIndex)
        {
            if (playerIndex >= BINDINGS.Length) return "";
            var keys = BINDINGS[playerIndex];
            string left = GetKeyName(keys[0]);
            string right = GetKeyName(keys[1]);
            string jump = GetKeyName(keys[2]);
            return $"Keyboard: {left}/{right} move, {jump} jump";
        }

        private static string GetKeyName(KeyCode key)
        {
            return key switch
            {
                KeyCode.A => "A",
                KeyCode.D => "D",
                KeyCode.W => "W",
                KeyCode.S => "S",
                KeyCode.LeftArrow => "\u2190",
                KeyCode.RightArrow => "\u2192",
                KeyCode.UpArrow => "\u2191",
                KeyCode.J => "J",
                KeyCode.L => "L",
                KeyCode.I => "I",
                KeyCode.Keypad4 => "Num4",
                KeyCode.Keypad6 => "Num6",
                KeyCode.Keypad8 => "Num8",
                KeyCode.F => "F",
                KeyCode.H => "H",
                KeyCode.T => "T",
                _ => key.ToString()
            };
        }
    }
}
