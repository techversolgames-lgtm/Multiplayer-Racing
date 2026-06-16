#if PHOTON_UNITY_NETWORKING
using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using ALIyerEdon;

namespace ALIyerEdon.Multiplayer
{
    public class RacingPhotonManager : MonoBehaviourPunCallbacks, IOnEventCallback
    {
        public static RacingPhotonManager Instance { get; private set; }

        public event Action OnLobbyPlayersChanged;
        public RacingPhotonPrefabPool PrefabPool { get; private set; }

        enum PendingAction { None, CreateRoom, JoinRoom }

        PendingAction _pendingAction = PendingAction.None;
        string _joinRoomName = "";

        const byte StartRaceEventCode = 50;
        const byte RestartRaceEventCode = 51;
        const byte RestartPrepareEventCode = 52;
        const byte RestartGoEventCode = 53;
        const byte FinishRaceEventCode = 54;
        const byte RaceProgressEventCode = 55;
        const byte RaceStandingsEventCode = 56;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            PrefabPool = new RacingPhotonPrefabPool();
            PhotonNetwork.PrefabPool = PrefabPool;
            PhotonNetwork.AutomaticallySyncScene = true;
            PhotonNetwork.GameVersion = "1.0";
        }

        void OnEnable()
        {
            PhotonNetwork.AddCallbackTarget(this);
        }

        void OnDisable()
        {
            PhotonNetwork.RemoveCallbackTarget(this);
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public static RacingPhotonManager EnsureInstance()
        {
            if (Instance != null)
                return Instance;

            var existing = FindObjectOfType<RacingPhotonManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("RacingPhotonManager");
            return go.AddComponent<RacingPhotonManager>();
        }

        public void StartHostGame()
        {
            MultiplayerSession.IsHost = true;
            if (string.IsNullOrEmpty(MultiplayerSession.RoomCode))
                MultiplayerSession.RoomCode = UnityEngine.Random.Range(100000, 999999).ToString();

            _joinRoomName = MultiplayerSession.RoomCode;
            _pendingAction = PendingAction.CreateRoom;
            ConnectToPhoton();
        }

        public void StartClientGame(string roomCode)
        {
            MultiplayerSession.IsHost = false;
            MultiplayerSession.RoomCode = roomCode;
            _joinRoomName = roomCode;
            _pendingAction = PendingAction.JoinRoom;
            ConnectToPhoton();
        }

        void ConnectToPhoton()
        {
            PhotonNetwork.NickName = MultiplayerSession.LocalPlayerName;

            if (PhotonNetwork.IsConnectedAndReady)
            {
                ExecutePendingAction();
                return;
            }

            if (!PhotonNetwork.ConnectUsingSettings())
                Debug.LogError("Photon ConnectUsingSettings returned false. Check Photon App Id in PhotonServerSettings.");
        }

        void ExecutePendingAction()
        {
            switch (_pendingAction)
            {
                case PendingAction.CreateRoom:
                    CreatePhotonRoom();
                    break;
                case PendingAction.JoinRoom:
                    JoinPhotonRoom();
                    break;
            }

            _pendingAction = PendingAction.None;
        }

        void CreatePhotonRoom()
        {
            var options = new RoomOptions
            {
                MaxPlayers = (byte)MultiplayerSession.MaxPlayers,
                IsVisible = true,
                IsOpen = true,
                PublishUserId = true,
                CustomRoomProperties = new Hashtable
                {
                    { RoomPropTrack, MultiplayerSession.TrackSceneName }
                },
                CustomRoomPropertiesForLobby = new[] { RoomPropTrack }
            };

            if (!PhotonNetwork.CreateRoom(MultiplayerSession.RoomCode, options))
                Debug.LogError("Photon CreateRoom failed for " + MultiplayerSession.RoomCode);
        }

        void JoinPhotonRoom()
        {
            if (!PhotonNetwork.JoinRoom(_joinRoomName))
                Debug.LogError("Photon JoinRoom failed for " + _joinRoomName);
        }

        public static int GetPlayerSlot(Player player)
        {
            if (player == null || !PhotonNetwork.InRoom)
                return -1;

            var players = PhotonNetwork.PlayerList;
            System.Array.Sort(players, (a, b) => a.ActorNumber.CompareTo(b.ActorNumber));

            for (int i = 0; i < players.Length && i < MultiplayerSession.MaxPlayers; i++)
            {
                if (players[i].ActorNumber == player.ActorNumber)
                    return i;
            }

            return -1;
        }

        public static int GetLocalPlayerSlot()
        {
            return GetPlayerSlot(PhotonNetwork.LocalPlayer);
        }

        public bool IsInLobby => PhotonNetwork.IsConnectedAndReady && PhotonNetwork.InRoom;

        public void SetLocalReady(bool ready)
        {
            if (!IsInLobby || !CanSetLocalPlayerProperties())
                return;

            var props = new Hashtable
            {
                { PlayerPropReady, ready },
                { PlayerPropCarId, MultiplayerSession.LocalCarId }
            };
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        }

        public void LoadRaceScene()
        {
            if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom)
            {
                Debug.LogError("Only the master client can start the race.");
                return;
            }

            string sceneName = MultiplayerSession.TrackSceneName;
            if (string.IsNullOrEmpty(sceneName))
                sceneName = "Race_Track_1";

            var roomProps = new Hashtable { { RoomPropTrack, sceneName } };
            if (CanSetRoomProperties())
                PhotonNetwork.CurrentRoom.SetCustomProperties(roomProps);

            MultiplayerSession.UseMultiplayer = true;

            if (Instance != null)
            {
                Instance.PushLocalCarSelection();
                SyncLobbyPlayers();
            }

            PhotonNetwork.LoadLevel(sceneName);
        }

        public void LeaveRoom()
        {
            if (PhotonNetwork.InRoom)
                PhotonNetwork.LeaveRoom();
            else if (PhotonNetwork.IsConnected)
                PhotonNetwork.Disconnect();
            else
                MultiplayerSession.Players.Clear();
        }

        bool _syncingLobby;

        public void SyncLobbyPlayers()
        {
            if (_syncingLobby)
                return;

            _syncingLobby = true;
            try
            {
                MultiplayerSession.Players.Clear();

                if (!PhotonNetwork.InRoom)
                    return;

                var players = PhotonNetwork.PlayerList;
                Array.Sort(players, (a, b) => a.ActorNumber.CompareTo(b.ActorNumber));

                for (int i = 0; i < players.Length; i++)
                    MultiplayerSession.Players.Add(CreateLobbyPlayer(players[i]));

                OnLobbyPlayersChanged?.Invoke();
            }
            finally
            {
                _syncingLobby = false;
            }
        }

        public static int GetPlayerCarId(Player player)
        {
            return GetPlayerInt(player, PlayerPropCarId, 0);
        }

        static LobbyPlayerData CreateLobbyPlayer(Player player)
        {
            return new LobbyPlayerData
            {
                actorNumber = player.ActorNumber,
                playerName = string.IsNullOrEmpty(player.NickName) ? "Player " + player.ActorNumber : player.NickName,
                carId = GetPlayerCarId(player),
                ready = GetPlayerBool(player, PlayerPropReady, false)
            };
        }

        static void ApplyLocalJoinProperties()
        {
            if (!CanSetLocalPlayerProperties())
                return;

            var props = new Hashtable
            {
                { PlayerPropReady, false },
                { PlayerPropCarId, MultiplayerSession.LocalCarId }
            };
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        }

        static int GetPlayerInt(Player player, string key, int fallback)
        {
            if (player.CustomProperties != null && player.CustomProperties.TryGetValue(key, out object value) && value != null)
                return Convert.ToInt32(value);

            return fallback;
        }

        static bool GetPlayerBool(Player player, string key, bool fallback)
        {
            if (player.CustomProperties != null && player.CustomProperties.TryGetValue(key, out object value) && value != null)
                return Convert.ToBoolean(value);

            return fallback;
        }

        public const string PlayerPropReady = "ready";
        public const string PlayerPropCarId = "carId";
        public const string RoomPropTrack = "track";

        static bool CanSetLocalPlayerProperties()
        {
            return PhotonNetwork.IsConnectedAndReady
                && PhotonNetwork.InRoom
                && PhotonNetwork.NetworkClientState == ClientState.Joined
                && PhotonNetwork.LocalPlayer != null;
        }

        static bool CanSetRoomProperties()
        {
            return PhotonNetwork.IsConnectedAndReady
                && PhotonNetwork.InRoom
                && PhotonNetwork.NetworkClientState == ClientState.Joined
                && PhotonNetwork.CurrentRoom != null;
        }

        public override void OnConnectedToMaster()
        {
            ExecutePendingAction();
        }

        public override void OnJoinedRoom()
        {
            ApplyLocalJoinProperties();
            SyncLobbyPlayers();
        }

        public override void OnLeftRoom()
        {
            MultiplayerSession.Players.Clear();
            OnLobbyPlayersChanged?.Invoke();
        }

        public override void OnPlayerEnteredRoom(Player newPlayer)
        {
            SyncLobbyPlayers();
        }

        public override void OnPlayerLeftRoom(Player otherPlayer)
        {
            SyncLobbyPlayers();
        }

        public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
        {
            SyncLobbyPlayers();
        }

        public override void OnCreateRoomFailed(short returnCode, string message)
        {
            Debug.LogError("Create room failed (" + returnCode + "): " + message);
        }

        public override void OnJoinRoomFailed(short returnCode, string message)
        {
            Debug.LogError("Join room failed (" + returnCode + "): " + message);
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            MultiplayerSession.Players.Clear();
            OnLobbyPlayersChanged?.Invoke();
        }

        public void PushLocalCarSelection()
        {
            if (!CanSetLocalPlayerProperties())
                return;

            var props = new Hashtable
            {
                { PlayerPropCarId, MultiplayerSession.LocalCarId }
            };
            PhotonNetwork.LocalPlayer.SetCustomProperties(props);
        }

        public void BroadcastStartRace()
        {
            if (!PhotonNetwork.IsMasterClient)
                return;

            PhotonNetwork.RaiseEvent(
                StartRaceEventCode,
                null,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendReliable);
        }

        public void BroadcastFinishRace()
        {
            if (!PhotonNetwork.InRoom || !MultiplayerSession.UseMultiplayer)
                return;

            PhotonNetwork.RaiseEvent(
                FinishRaceEventCode,
                null,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendReliable);
        }

        public void SendRaceProgress(int slot, float progress)
        {
            if (!PhotonNetwork.InRoom || !MultiplayerSession.UseMultiplayer || PhotonNetwork.IsMasterClient)
                return;

            object[] data = { slot, progress };
            PhotonNetwork.RaiseEvent(
                RaceProgressEventCode,
                data,
                new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient },
                SendOptions.SendUnreliable);
        }

        public void BroadcastRaceStandings(int[] order)
        {
            if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom || !MultiplayerSession.UseMultiplayer)
                return;

            if (order == null || order.Length == 0)
                return;

            PhotonNetwork.RaiseEvent(
                RaceStandingsEventCode,
                order,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendUnreliable);
        }

        public static void CleanupLocalNetworkCars()
        {
            var views = UnityEngine.Object.FindObjectsOfType<PhotonView>();
            for (int i = 0; i < views.Length; i++)
            {
                if (!views[i].IsMine)
                    continue;

                if (views[i].GetComponent<RCC_PlayerBridge>())
                    PhotonNetwork.Destroy(views[i].gameObject);
            }
        }

        public static void PrepareSceneTransition()
        {
            AudioListener.volume = 1f;
            Time.timeScale = 1f;
            CloseRaceMenus();
        }

        public static void CloseRaceMenus()
        {
            var pause = UnityEngine.Object.FindObjectOfType<Pause_Menu>();
            if (pause && pause.pauseMenu)
                pause.pauseMenu.SetActive(false);

            var raceManager = UnityEngine.Object.FindObjectOfType<Race_Manager>();
            if (raceManager)
            {
                raceManager.HideRaceResultPanels();
                if (raceManager.startUI)
                    raceManager.startUI.SetActive(false);
            }
        }

        public void RestartRaceScene()
        {
            if (!PhotonNetwork.InRoom || !MultiplayerSession.UseMultiplayer)
                return;

            PrepareSceneTransition();

            if (PhotonNetwork.IsMasterClient)
            {
                MasterRestartRace();
                return;
            }

            PhotonNetwork.RaiseEvent(
                RestartRaceEventCode,
                null,
                new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient },
                SendOptions.SendReliable);
        }

        void MasterRestartRace()
        {
            if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom)
                return;

            StartCoroutine(MasterRestartRaceRoutine());
        }

        System.Collections.IEnumerator MasterRestartRaceRoutine()
        {
            PhotonNetwork.RaiseEvent(
                RestartPrepareEventCode,
                null,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendReliable);

            yield return new WaitForSecondsRealtime(0.75f);

            if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom)
                yield break;

            PhotonNetwork.RaiseEvent(
                RestartGoEventCode,
                null,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendReliable);
        }

        static void RunMultiplayerRestart()
        {
            var raceManager = UnityEngine.Object.FindObjectOfType<Race_Manager>();
            var coordinator = UnityEngine.Object.FindObjectOfType<PhotonRaceCoordinator>();
            if (!coordinator)
            {
                var go = new GameObject("PhotonRaceCoordinator");
                coordinator = go.AddComponent<PhotonRaceCoordinator>();
            }

            if (raceManager)
                coordinator.raceManager = raceManager;

            coordinator.RestartRace();
        }

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent.Code == RestartPrepareEventCode)
            {
                PrepareSceneTransition();
                CleanupLocalNetworkCars();
                DestroyLocalAICars();
                return;
            }

            if (photonEvent.Code == RestartGoEventCode)
            {
                RunMultiplayerRestart();
                return;
            }

            if (photonEvent.Code == RestartRaceEventCode)
            {
                if (PhotonNetwork.IsMasterClient)
                    MasterRestartRace();
                return;
            }

            if (photonEvent.Code == StartRaceEventCode)
            {
                var raceManager = FindObjectOfType<Race_Manager>();
                if (raceManager != null)
                    raceManager.StartRaceFromNetwork();
                return;
            }

            if (photonEvent.Code == FinishRaceEventCode)
            {
                var raceManager = FindObjectOfType<Race_Manager>();
                if (raceManager != null)
                    raceManager.FinishRaceFromNetwork();
                return;
            }

            if (photonEvent.Code == RaceProgressEventCode)
            {
                if (!PhotonNetwork.IsMasterClient)
                    return;

                if (!(photonEvent.CustomData is object[] data) || data.Length < 2)
                    return;

                int slot = System.Convert.ToInt32(data[0]);
                float progress = System.Convert.ToSingle(data[1]);
                FindObjectOfType<Race_Manager>()?.OnRemoteRaceProgress(slot, progress);
                return;
            }

            if (photonEvent.Code == RaceStandingsEventCode)
            {
                if (!(photonEvent.CustomData is int[] order))
                    return;

                FindObjectOfType<Race_Manager>()?.ApplyNetworkStandings(order);
            }
        }

        static void DestroyLocalAICars()
        {
            Car_Position.StopAllTracking();

            var positions = UnityEngine.Object.FindObjectsOfType<Car_Position>();
            for (int i = 0; i < positions.Length; i++)
            {
                if (!positions[i] || positions[i].GetComponentInParent<PhotonView>() != null)
                    continue;

                UnityEngine.Object.Destroy(positions[i].gameObject);
            }
        }
    }
}
#endif
