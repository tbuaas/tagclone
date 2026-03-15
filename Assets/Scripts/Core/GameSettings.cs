using System;

namespace TagGame.Core
{
    /// <summary>
    /// Runtime game settings that can be changed in menus.
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        public int numPlayers = 2;
        public int mapIndex = 0;
        public int timer = GameConstants.DEFAULT_TIMER;
        public bool buffsEnabled = true;
        public bool audioEnabled = true;

        public void SetNumPlayers(int count)
        {
            numPlayers = Math.Clamp(count, GameConstants.MIN_PLAYERS, GameConstants.MAX_PLAYERS);
        }

        public void SetMapIndex(int index)
        {
            mapIndex = Math.Clamp(index, 0, 2);
        }

        public void CycleTimer(int direction)
        {
            int currentIdx = Array.IndexOf(GameConstants.TIMER_OPTIONS, timer);
            if (currentIdx < 0) currentIdx = 1; // default to 120s
            currentIdx = ((currentIdx + direction) % GameConstants.TIMER_OPTIONS.Length + GameConstants.TIMER_OPTIONS.Length) % GameConstants.TIMER_OPTIONS.Length;
            timer = GameConstants.TIMER_OPTIONS[currentIdx];
        }
    }
}
