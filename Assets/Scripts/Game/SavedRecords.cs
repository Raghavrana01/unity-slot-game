using System.Globalization;
using SlotGame.Core;
using UnityEngine;

namespace SlotGame
{
    /// <summary>Keeps the records between visits. On the web they are stored in the player's own browser.</summary>
    public static class SavedRecords
    {
        private const string BiggestWinKey = "BiggestWin";
        private const string BestStreakKey = "BestStreak";
        private const string SpinsPlayedKey = "SpinsPlayed";

        public static PlayerRecords Load()
        {
            return new PlayerRecords(
                LoadLong(BiggestWinKey), PlayerPrefs.GetInt(BestStreakKey, 0), LoadLong(SpinsPlayedKey));
        }

        public static void Save(PlayerRecords records)
        {
            SaveLong(BiggestWinKey, records.BiggestWin);
            PlayerPrefs.SetInt(BestStreakKey, records.BestStreak);
            SaveLong(SpinsPlayedKey, records.SpinsPlayed);
            PlayerPrefs.Save();
        }

        // PlayerPrefs has no long, and an ALL IN win can be larger than an int.
        private static void SaveLong(string key, long value)
        {
            PlayerPrefs.SetString(key, value.ToString(CultureInfo.InvariantCulture));
        }

        private static long LoadLong(string key)
        {
            string saved = PlayerPrefs.GetString(key, "0");
            return long.TryParse(saved, NumberStyles.Integer, CultureInfo.InvariantCulture, out long value) ? value : 0;
        }
    }
}
