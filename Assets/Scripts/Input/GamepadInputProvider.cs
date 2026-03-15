using UnityEngine;
using UnityEngine.InputSystem;
using TagGame.Core;

namespace TagGame.Input
{
    /// <summary>
    /// Gamepad input provider for a specific controller index.
    /// Following ARClone's pattern of direct Gamepad.all[i] access.
    /// Supports Xbox, PS4, and generic controllers.
    /// </summary>
    public class GamepadInputProvider : IInputProvider
    {
        private readonly int gamepadIndex;
        private Gamepad gamepad;

        // Edge detection state
        private bool prevJump;
        private bool prevDpadUp, prevDpadDown, prevDpadLeft, prevDpadRight;
        private bool prevStart;
        private bool prevA, prevB;

        public GamepadInputProvider(int gamepadIndex)
        {
            this.gamepadIndex = gamepadIndex;
            RefreshGamepad();
        }

        private void RefreshGamepad()
        {
            var all = Gamepad.all;
            gamepad = gamepadIndex < all.Count ? all[gamepadIndex] : null;
        }

        public bool IsConnected
        {
            get
            {
                RefreshGamepad();
                return gamepad != null;
            }
        }

        public bool GetLeft()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            // Left stick
            float stickX = gamepad.leftStick.ReadValue().x;
            if (stickX < -GameConstants.GAMEPAD_DEADZONE) return true;

            // D-pad
            if (gamepad.dpad.left.isPressed) return true;

            return false;
        }

        public bool GetRight()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            float stickX = gamepad.leftStick.ReadValue().x;
            if (stickX > GameConstants.GAMEPAD_DEADZONE) return true;

            if (gamepad.dpad.right.isPressed) return true;

            return false;
        }

        public bool GetJumpPressed()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            // A button (buttonSouth) = jump
            bool held = gamepad.buttonSouth.isPressed;
            bool pressed = held && !prevJump;
            prevJump = held;
            return pressed;
        }

        public bool GetJumpHeld()
        {
            RefreshGamepad();
            if (gamepad == null) return false;
            return gamepad.buttonSouth.isPressed;
        }

        public bool GetMenuUp()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.dpad.up.isPressed;
            bool pressed = cur && !prevDpadUp;
            prevDpadUp = cur;

            // Also check left stick
            float stickY = gamepad.leftStick.ReadValue().y;
            if (stickY > GameConstants.GAMEPAD_DEADZONE && !prevDpadUp)
            {
                pressed = true;
            }

            return pressed;
        }

        public bool GetMenuDown()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.dpad.down.isPressed;
            bool pressed = cur && !prevDpadDown;
            prevDpadDown = cur;

            float stickY = gamepad.leftStick.ReadValue().y;
            if (stickY < -GameConstants.GAMEPAD_DEADZONE && !prevDpadDown)
            {
                pressed = true;
            }

            return pressed;
        }

        public bool GetMenuLeft()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.dpad.left.isPressed;
            bool pressed = cur && !prevDpadLeft;
            prevDpadLeft = cur;

            float stickX = gamepad.leftStick.ReadValue().x;
            if (stickX < -GameConstants.GAMEPAD_DEADZONE && !prevDpadLeft)
            {
                pressed = true;
            }

            return pressed;
        }

        public bool GetMenuRight()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.dpad.right.isPressed;
            bool pressed = cur && !prevDpadRight;
            prevDpadRight = cur;

            float stickX = gamepad.leftStick.ReadValue().x;
            if (stickX > GameConstants.GAMEPAD_DEADZONE && !prevDpadRight)
            {
                pressed = true;
            }

            return pressed;
        }

        public bool GetMenuConfirm()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.buttonSouth.isPressed; // A button
            bool pressed = cur && !prevA;
            prevA = cur;
            return pressed;
        }

        public bool GetMenuBack()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.buttonEast.isPressed; // B button
            bool pressed = cur && !prevB;
            prevB = cur;
            return pressed;
        }

        public bool GetPause()
        {
            RefreshGamepad();
            if (gamepad == null) return false;

            bool cur = gamepad.startButton.isPressed;
            bool pressed = cur && !prevStart;
            prevStart = cur;
            return pressed;
        }
    }
}
