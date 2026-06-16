#if !PHOTON_UNITY_NETWORKING
using UnityEngine;

namespace ALIyerEdon.Multiplayer
{
    public class LobbyUI : MonoBehaviour
    {
        void Start()
        {
            Debug.LogError(
                "Photon PUN2 is not installed. Import PUN2, set your App Id in PhotonServerSettings, then restart Unity. See Assets/Racing_Game/Scripts/Multiplayer/MULTIPLAYER_README.md");
        }
    }
}
#else
using System.Linq;
using System.Text;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ALIyerEdon.Multiplayer
{
    public class LobbyUI : MonoBehaviour
    {
        enum Panel { Main, Create, Join, Room }

        Panel _panel = Panel.Main;

        Text _titleText;
        Text _infoText;
        Text _playerListText;
        InputField _hostNameInput;
        InputField _joinNameInput;
        InputField _codeInput;
        Text _roomCodeText;
        Text _roomStatusText;
        Text _roomTrackText;
        GameObject _mainPanel;
        GameObject _createPanel;
        GameObject _joinPanel;
        GameObject _roomPanel;
        Button _readyButton;
        Button _startButton;

        void Start()
        {
            MultiplayerSession.PrepareFromGarage();
            BuildUI();
            ShowPanel(Panel.Main);

            var photon = RacingPhotonManager.EnsureInstance();
            photon.OnLobbyPlayersChanged += RefreshRoomUI;
        }

        void OnDestroy()
        {
            if (RacingPhotonManager.Instance != null)
                RacingPhotonManager.Instance.OnLobbyPlayersChanged -= RefreshRoomUI;
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("LobbyCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasGo.AddComponent<GraphicRaycaster>();

            var bgGo = new GameObject("Background");
            bgGo.transform.SetParent(canvasGo.transform, false);
            var bgRt = bgGo.AddComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;
            var bgImg = bgGo.AddComponent<Image>();
            bgImg.color = new Color(0.05f, 0.08f, 0.12f, 0.92f);

            if (!FindObjectOfType<UnityEngine.EventSystems.EventSystem>())
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<UnityEngine.EventSystems.EventSystem>();
                es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            _titleText = CreateText(canvasGo.transform, "Online Lobby", 36, new Vector2(0, 220));
            _infoText = CreateText(canvasGo.transform, "", 20, new Vector2(0, 170));
            _infoText.rectTransform.sizeDelta = new Vector2(1100, 80);
            _infoText.horizontalOverflow = HorizontalWrapMode.Wrap;

            _mainPanel = CreatePanel(canvasGo.transform);
            CreateButton(_mainPanel.transform, "Create Room", new Vector2(0, 40), OnCreateClicked);
            CreateButton(_mainPanel.transform, "Join Room", new Vector2(0, -40), OnJoinClicked);
            CreateButton(_mainPanel.transform, "Back to Garage", new Vector2(0, -120), () =>
            {
                MultiplayerSession.Reset();
                if (RacingPhotonManager.Instance != null)
                    RacingPhotonManager.Instance.LeaveRoom();
                SceneManager.LoadScene("Garage");
            });

            _createPanel = CreatePanel(canvasGo.transform);
            CreateLabel(_createPanel.transform, "User Name", new Vector2(0, 118));
            _hostNameInput = CreateInput(_createPanel.transform, "Enter your name", new Vector2(0, 80), MultiplayerSession.LocalPlayerName);
            CreateButton(_createPanel.transform, "Host Room", new Vector2(0, 0), HostRoom);
            CreateButton(_createPanel.transform, "Back", new Vector2(0, -80), () => ShowPanel(Panel.Main));

            _joinPanel = CreatePanel(canvasGo.transform);
            CreateLabel(_joinPanel.transform, "User Name", new Vector2(0, 118));
            _joinNameInput = CreateInput(_joinPanel.transform, "Enter your name", new Vector2(0, 80), MultiplayerSession.LocalPlayerName);
            CreateLabel(_joinPanel.transform, "Room Code", new Vector2(0, 38));
            _codeInput = CreateInput(_joinPanel.transform, "Enter room code", new Vector2(0, 0), "");
            CreateButton(_joinPanel.transform, "Join", new Vector2(0, -80), JoinRoom);
            CreateButton(_joinPanel.transform, "Back", new Vector2(0, -160), () => ShowPanel(Panel.Main));

            _roomPanel = CreatePanel(canvasGo.transform);
            _roomCodeText = CreateText(_roomPanel.transform, "", 18, new Vector2(0, 140));
            _roomCodeText.rectTransform.sizeDelta = new Vector2(520, 28);
            _roomStatusText = CreateText(_roomPanel.transform, "", 18, new Vector2(0, 105));
            _roomStatusText.rectTransform.sizeDelta = new Vector2(520, 28);
            _roomTrackText = CreateText(_roomPanel.transform, "", 16, new Vector2(0, 70));
            _roomTrackText.rectTransform.sizeDelta = new Vector2(520, 28);
            _playerListText = CreateText(_roomPanel.transform, "", 18, new Vector2(0, -15));
            _playerListText.alignment = TextAnchor.UpperCenter;
            _playerListText.rectTransform.sizeDelta = new Vector2(520, 110);
            _readyButton = CreateButton(_roomPanel.transform, "Ready", new Vector2(0, -90), ToggleReady);
            _startButton = CreateButton(_roomPanel.transform, "Start Race (Host)", new Vector2(0, -160), StartRace);
            CreateButton(_roomPanel.transform, "Leave", new Vector2(0, -230), LeaveRoom);
        }

        void ShowPanel(Panel panel)
        {
            _panel = panel;
            _mainPanel.SetActive(panel == Panel.Main);
            _createPanel.SetActive(panel == Panel.Create);
            _joinPanel.SetActive(panel == Panel.Join);
            _roomPanel.SetActive(panel == Panel.Room);

            if (panel == Panel.Room)
                _infoText.text = "";
        }

        void OnCreateClicked() => ShowPanel(Panel.Create);
        void OnJoinClicked() => ShowPanel(Panel.Join);

        void HostRoom()
        {
            MultiplayerSession.LocalPlayerName = GetInputText(_hostNameInput, "Player");
            MultiplayerSession.RoomCode = UnityEngine.Random.Range(100000, 999999).ToString();

            var photon = RacingPhotonManager.EnsureInstance();
            photon.OnLobbyPlayersChanged -= RefreshRoomUI;
            photon.OnLobbyPlayersChanged += RefreshRoomUI;
            photon.StartHostGame();

            _infoText.text = "Connecting to Photon...";
            UpdateRoomDetails();
            ShowPanel(Panel.Room);
            Invoke(nameof(RefreshRoomUI), 0.5f);
        }

        void JoinRoom()
        {
            string roomCode = GetInputText(_codeInput, "");
            if (string.IsNullOrEmpty(roomCode))
            {
                _infoText.text = "Enter the room code from the host.";
                return;
            }

            MultiplayerSession.LocalPlayerName = GetInputText(_joinNameInput, "Player");
            MultiplayerSession.RoomCode = roomCode;

            var photon = RacingPhotonManager.EnsureInstance();
            photon.OnLobbyPlayersChanged -= RefreshRoomUI;
            photon.OnLobbyPlayersChanged += RefreshRoomUI;
            photon.StartClientGame(roomCode);

            _infoText.text = "Connecting to Photon...";
            UpdateRoomDetails();
            ShowPanel(Panel.Room);
            Invoke(nameof(RefreshRoomUI), 0.5f);
        }

        void ToggleReady()
        {
            var photon = RacingPhotonManager.Instance;
            if (photon == null || !photon.IsInLobby)
                return;

            bool isReady = false;
            int localActor = PhotonNetwork.LocalPlayer.ActorNumber;
            for (int i = 0; i < MultiplayerSession.Players.Count; i++)
            {
                if (MultiplayerSession.Players[i].actorNumber == localActor)
                {
                    isReady = MultiplayerSession.Players[i].ready;
                    break;
                }
            }

            photon.SetLocalReady(!isReady);
        }

        void StartRace()
        {
            var photon = RacingPhotonManager.Instance;
            if (photon == null || !PhotonNetwork.IsMasterClient || !photon.IsInLobby)
                return;

            if (MultiplayerSession.Players.Count < 1)
                return;

            if (MultiplayerSession.Players.Any(p => !p.ready))
            {
                _infoText.text = "All players must be Ready.";
                return;
            }

            _infoText.text = "";
            photon.LoadRaceScene();
        }

        void LeaveRoom()
        {
            var photon = RacingPhotonManager.Instance;
            if (photon != null)
                photon.LeaveRoom();
            MultiplayerSession.Players.Clear();
            ShowPanel(Panel.Main);
            _infoText.text = "";
        }

        void RefreshRoomUI()
        {
            if (_playerListText == null)
                return;

            var sb = new StringBuilder();
            sb.AppendLine("Players (" + MultiplayerSession.Players.Count + "/" + MultiplayerSession.MaxPlayers + ")");
            foreach (var p in MultiplayerSession.Players)
                sb.AppendLine("- " + p.playerName + " | Car " + (p.carId + 1) + " | " + (p.ready ? "READY" : "Not Ready"));

            _playerListText.text = sb.ToString();
            UpdateRoomDetails();

            var photon = RacingPhotonManager.Instance;
            if (photon == null)
                return;

            bool isHost = PhotonNetwork.IsMasterClient;
            if (_startButton != null)
                _startButton.gameObject.SetActive(isHost);

            bool isReady = false;
            int localActor = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : -1;
            for (int i = 0; i < MultiplayerSession.Players.Count; i++)
            {
                if (MultiplayerSession.Players[i].actorNumber == localActor)
                {
                    isReady = MultiplayerSession.Players[i].ready;
                    break;
                }
            }

            if (_readyButton != null)
            {
                var readyLabel = _readyButton.GetComponentInChildren<Text>();
                if (readyLabel != null)
                    readyLabel.text = isReady ? "Unready" : "Ready";
            }

            if (photon.IsInLobby)
                _infoText.text = "";
            else if (PhotonNetwork.IsConnected)
                _infoText.text = "Waiting for room...";
        }

        void UpdateRoomDetails()
        {
            if (_roomCodeText)
            {
                _roomCodeText.text = string.IsNullOrEmpty(MultiplayerSession.RoomCode)
                    ? "Room Code: —"
                    : "Room Code: " + MultiplayerSession.RoomCode;
            }

            if (_roomStatusText)
            {
                if (PhotonNetwork.InRoom)
                    _roomStatusText.text = "Photon: In Room";
                else if (PhotonNetwork.IsConnected)
                    _roomStatusText.text = "Photon: Connected";
                else
                    _roomStatusText.text = "Photon: Connecting...";
            }

            if (_roomTrackText)
            {
                _roomTrackText.text = "Track: " + MultiplayerSession.TrackSceneName
                    + "  |  Car: " + (MultiplayerSession.LocalCarId + 1);
            }
        }

        static string GetInputText(InputField input, string fallback)
        {
            if (!input || string.IsNullOrWhiteSpace(input.text))
                return fallback;

            return input.text.Trim();
        }

        Text CreateLabel(Transform parent, string label, Vector2 pos)
        {
            var go = new GameObject("Label");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(420, 24);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = 16;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(0.85f, 0.9f, 1f, 1f);
            t.text = label;
            return t;
        }

        GameObject CreatePanel(Transform parent)
        {
            var go = new GameObject("Panel");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(600, 400);
            return go;
        }

        Text CreateText(Transform parent, string text, int size, Vector2 pos)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(700, 80);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.text = text;
            return t;
        }

        InputField CreateInput(Transform parent, string placeholder, Vector2 pos, string defaultValue)
        {
            var go = new GameObject("Input");
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(420, 40);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.14f, 0.16f, 0.2f, 0.95f);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(12, 0);
            textRt.offsetMax = new Vector2(-12, 0);
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.color = Color.white;
            text.supportRichText = false;
            text.alignment = TextAnchor.MiddleLeft;

            var placeholderGo = new GameObject("Placeholder");
            placeholderGo.transform.SetParent(go.transform, false);
            var placeholderRt = placeholderGo.AddComponent<RectTransform>();
            placeholderRt.anchorMin = Vector2.zero;
            placeholderRt.anchorMax = Vector2.one;
            placeholderRt.offsetMin = new Vector2(12, 0);
            placeholderRt.offsetMax = new Vector2(-12, 0);
            var placeholderText = placeholderGo.AddComponent<Text>();
            placeholderText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placeholderText.fontSize = 18;
            placeholderText.fontStyle = FontStyle.Italic;
            placeholderText.color = new Color(1f, 1f, 1f, 0.45f);
            placeholderText.text = placeholder;
            placeholderText.alignment = TextAnchor.MiddleLeft;

            var input = go.AddComponent<InputField>();
            input.textComponent = text;
            input.placeholder = placeholderText;
            input.text = defaultValue ?? "";
            return input;
        }

        Button CreateButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(label);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(280, 44);
            var img = go.AddComponent<Image>();
            img.color = new Color(0.15f, 0.45f, 0.85f, 1f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 20;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = label;
            return btn;
        }
    }
}
#endif
