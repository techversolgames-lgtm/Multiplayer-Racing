using System.Collections.Generic;
using UnityEngine;

namespace ALIyerEdon.Multiplayer
{
    public static class MultiplayerSession
    {
        public const int MaxPlayers = 5;

        public static bool UseMultiplayer { get; set; }
        public static bool IsHost { get; set; }
        public static string RoomCode { get; set; } = "";
        public static string TrackSceneName { get; set; } = "Race_Track_1";
        public static int LocalCarId { get; set; }
        public static string LocalPlayerName { get; set; } = "Player";

        public static readonly List<LobbyPlayerData> Players = new List<LobbyPlayerData>();

        public static void Reset()
        {
            UseMultiplayer = false;
            IsHost = false;
            RoomCode = "";
            TrackSceneName = "Race_Track_1";
            Players.Clear();
        }

        public static void PrepareFromGarage()
        {
            // PlayerPrefs is shared between exe and editor on the same PC — keep per-client car in memory.
            if (!UseMultiplayer)
                LocalCarId = PlayerPrefs.GetInt("CarID");

            LocalPlayerName = PlayerPrefs.GetString("PlayerName", "Player " + Random.Range(100, 999));
            TrackSceneName = GetTrackName(PlayerPrefs.GetInt("LevelID"));
        }

        static string GetTrackName(int levelId)
        {
            switch (levelId)
            {
                case 1: return "Race_Track_2";
                case 2: return "Race_Track_3";
                default: return "Race_Track_1";
            }
        }
    }

    [System.Serializable]
    public struct LobbyPlayerData
    {
        public int actorNumber;
        public string playerName;
        public int carId;
        public bool ready;
    }
}
