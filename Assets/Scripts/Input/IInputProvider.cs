namespace TagGame.Input
{
    /// <summary>
    /// Input abstraction for player controls. Following ARClone's IInputProvider pattern.
    /// Each player gets assigned one provider (keyboard or gamepad).
    /// </summary>
    public interface IInputProvider
    {
        bool IsConnected { get; }
        bool GetLeft();
        bool GetRight();
        /// <summary>True only on the frame the jump button transitions from up to down.</summary>
        bool GetJumpPressed();
        /// <summary>True every frame the jump button is held.</summary>
        bool GetJumpHeld();

        // Menu navigation
        bool GetMenuUp();
        bool GetMenuDown();
        bool GetMenuLeft();
        bool GetMenuRight();
        bool GetMenuConfirm();
        bool GetMenuBack();
        bool GetPause();
    }
}
