using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TagGame.Core;

namespace TagGame.Input
{
    /// <summary>
    /// Manages input providers for all players.
    /// Keyboard players (0-4) get KeyboardInputProvider.
    /// All players also get GamepadInputProvider (merged input).
    /// </summary>
    public class InputManager
    {
        private readonly KeyboardInputProvider[] keyboardProviders;
        private readonly GamepadInputProvider[] gamepadProviders;

        public InputManager()
        {
            keyboardProviders = new KeyboardInputProvider[5];
            for (int i = 0; i < 5; i++)
                keyboardProviders[i] = new KeyboardInputProvider(i);

            gamepadProviders = new GamepadInputProvider[GameConstants.MAX_PLAYERS];
            for (int i = 0; i < GameConstants.MAX_PLAYERS; i++)
                gamepadProviders[i] = new GamepadInputProvider(i);
        }

        /// <summary>
        /// Get merged input for a player (keyboard + gamepad combined).
        /// </summary>
        public PlayerInput GetPlayerInput(int playerIndex)
        {
            var result = new PlayerInput();

            // Keyboard input (players 0-4)
            if (playerIndex < keyboardProviders.Length)
            {
                var kb = keyboardProviders[playerIndex];
                if (kb.IsConnected)
                {
                    result.left |= kb.GetLeft();
                    result.right |= kb.GetRight();
                    result.jumpPressed |= kb.GetJumpPressed();
                    result.jumpHeld |= kb.GetJumpHeld();
                }
            }

            // Gamepad input (all players)
            if (playerIndex < gamepadProviders.Length)
            {
                var gp = gamepadProviders[playerIndex];
                if (gp.IsConnected)
                {
                    result.left |= gp.GetLeft();
                    result.right |= gp.GetRight();
                    result.jumpPressed |= gp.GetJumpPressed();
                    result.jumpHeld |= gp.GetJumpHeld();
                }
            }

            return result;
        }

        /// <summary>
        /// Get menu navigation input from any source (keyboard or any gamepad).
        /// </summary>
        public MenuInput GetMenuInput()
        {
            var result = new MenuInput();

            // Keyboard (player 1 controls)
            var kb = keyboardProviders[0];
            result.up |= kb.GetMenuUp();
            result.down |= kb.GetMenuDown();
            result.left |= kb.GetMenuLeft();
            result.right |= kb.GetMenuRight();
            result.confirm |= kb.GetMenuConfirm();
            result.back |= kb.GetMenuBack();

            // Any gamepad
            foreach (var gp in gamepadProviders)
            {
                if (!gp.IsConnected) continue;
                result.up |= gp.GetMenuUp();
                result.down |= gp.GetMenuDown();
                result.left |= gp.GetMenuLeft();
                result.right |= gp.GetMenuRight();
                result.confirm |= gp.GetMenuConfirm();
                result.back |= gp.GetMenuBack();
            }

            return result;
        }

        /// <summary>
        /// Check if any player pressed pause.
        /// </summary>
        public bool GetPausePressed()
        {
            // Keyboard escape
            if (keyboardProviders[0].GetPause()) return true;

            // Any gamepad start button
            foreach (var gp in gamepadProviders)
            {
                if (gp.IsConnected && gp.GetPause()) return true;
            }

            return false;
        }

        /// <summary>
        /// Get control description for display in UI.
        /// </summary>
        public string GetControlDescription(int playerIndex)
        {
            if (playerIndex < 5)
                return KeyboardInputProvider.GetControlDescription(playerIndex);
            return $"Gamepad {playerIndex + 1} (connect controller)";
        }

        /// <summary>
        /// Get number of connected gamepads.
        /// </summary>
        public int ConnectedGamepadCount => Gamepad.all.Count;
    }

    /// <summary>Player input state for a single frame.</summary>
    public struct PlayerInput
    {
        public bool left;
        public bool right;
        public bool jumpPressed;
        public bool jumpHeld;
    }

    /// <summary>Menu navigation input for a single frame.</summary>
    public struct MenuInput
    {
        public bool up;
        public bool down;
        public bool left;
        public bool right;
        public bool confirm;
        public bool back;
    }
}
