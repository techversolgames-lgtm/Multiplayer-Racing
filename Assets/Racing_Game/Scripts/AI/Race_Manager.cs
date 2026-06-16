//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;
using ALIyerEdon;

namespace ALIyerEdon
{
    public class Race_Manager : MonoBehaviour
    {
        private class Racer_Position
        {
            public int ID;
            public string Name;
            public float Position;
        }

        [Header("Options ____________________________________________________" +
            "____________________________________________________")]
        [Space(5)]
        public int levelID = 0;
        public bool showLocalPosition = false;

        [Header("Race Start ____________________________________________________" +
            "____________________________________________________")]
        [Space(5)]
        public float timeScale = 1f;
        int counterNumbers = 3;
        public int totalLaps = 3;
        [HideInInspector] public GameObject startCounter;

        [Header("User Interface ____________________________________________________" +
            "____________________________________________________")]
        [Space(5)]
        public GameObject startUI;
        public GameObject raceUI;
        public GameObject raceFinishUI;
        public GameObject positionUI;
        public GameObject mobileControls;
        public KeyCode startKey = KeyCode.F;

        [Header("Player Info ____________________________________________________" +
            "____________________________________________________")]
        [Space(5)]
        public UnityEngine.UI.Text playerInfo;
        public UnityEngine.UI.Text lapInfo;
        public UnityEngine.UI.Text[] racerInfo;


        // Racers info class    
        List<Racer_Position> positions = new List<Racer_Position>();
        List<Racer_Position> sortedPositions = new List<Racer_Position>();

#if PHOTON_UNITY_NETWORKING
        const float StandingsBroadcastInterval = 0.2f;
        float _standingsBroadcastTimer;
        int[] _lastBroadcastOrder;
#endif

        [Header("Racing Elements ____________________________________________________" +
            "____________________________________________________")]
        [Space(5)]
        // Name of the each racer in order
        [HideInInspector] public string[] racerNames;

        // Player cars to spawn at the spawn points
        public GameObject[] playerPrefabs;
        GameObject playerPrefab;

        // Racer cars to spawn at the spawn points
        public GameObject[] racerPrefabs;

        // Spawn point for each racer in order
        public Transform[] spawnPositions;

        Car_Position[] carPositions;

        Car_Position playerPosition;

        [HideInInspector] public bool raceStarted;
        [HideInInspector] public bool skipAutoSpawn;
        [HideInInspector] public int activeRacerCount;
        bool raceFinished;

        bool dontGetKey = false;
        string playerName = "Player";
        bool canStart;

        IEnumerator Start()
        {
            AudioListener.volume = 1f;

            Time.timeScale = timeScale;

            if (PlayerPrefs.GetInt("Target FPS") > 25)
            {
                Application.targetFrameRate =
                    PlayerPrefs.GetInt("Target FPS");
            }

            if (startUI)
                startUI.SetActive(false);
            if (raceUI)
                raceUI.SetActive(false);
            if (mobileControls)
                mobileControls.SetActive(false);

            var startCounterComponent = FindStartCounter();
            if (startCounterComponent)
                startCounterComponent.timeScale = timeScale;

#if PHOTON_UNITY_NETWORKING
            if (!Multiplayer.MultiplayerSession.UseMultiplayer)
#endif
            // First racer is the player's prefab (solo only — breaks multiplayer AI grid if changed)
            racerPrefabs[0] = playerPrefabs[PlayerPrefs.GetInt("CarID")];

#if PHOTON_UNITY_NETWORKING
            if (Multiplayer.MultiplayerSession.UseMultiplayer)
            {
                skipAutoSpawn = true;
                yield return new WaitUntil(() =>
                {
                    var coordinator = FindObjectOfType<Multiplayer.PhotonRaceCoordinator>();
                    return coordinator != null && coordinator.spawnComplete;
                });
                yield break;
            }
#endif

            yield return StartCoroutine(SpawnRacersAndBegin());
        }

        public void BeginAfterMultiplayerSpawn()
        {
            StartCoroutine(SpawnRacersAndBegin(true));
        }

        void InitializePositionLists(int count)
        {
            positions.Clear();
            sortedPositions.Clear();

            for (int i = 0; i < count; i++)
                positions.Add(new Racer_Position() { ID = i, Name = "", Position = 0f });

            sortedPositions = new List<Racer_Position>(positions);
        }

        void RegisterRacerPosition(Car_Position racerPosition, int slot)
        {
            if (slot < 0 || slot >= positions.Count)
                return;

            carPositions[slot] = racerPosition;
            racerNames[slot] = racerPosition.RacerName;
            positions[slot].Name = racerPosition.RacerName;
            positions[slot].ID = slot;
        }

        int GetGridSize(bool multiplayerGrid)
        {
#if PHOTON_UNITY_NETWORKING
            if (multiplayerGrid && Multiplayer.MultiplayerSession.UseMultiplayer &&
                Photon.Pun.PhotonNetwork.InRoom)
            {
                // Full grid includes AI fill slots after human players (see PhotonRaceCoordinator.SpawnAICars).
                return Mathf.Max(GetMaxGridSlots(), 1);
            }
#endif
            return racerPrefabs != null ? racerPrefabs.Length : 0;
        }

        int GetMaxGridSlots()
        {
            int slots = Multiplayer.MultiplayerSession.MaxPlayers;

            if (spawnPositions != null)
                slots = Mathf.Min(slots, spawnPositions.Length);

            if (racerPrefabs != null)
                slots = Mathf.Min(slots, racerPrefabs.Length);

            return slots;
        }

        void RefreshActiveRacerCount()
        {
            activeRacerCount = 0;

            for (int i = 0; i < positions.Count; i++)
            {
                if (IsActiveRacerSlot(i))
                    activeRacerCount++;
            }
        }

        bool IsActiveRacerSlot(int slot)
        {
            if (slot < 0 || slot >= positions.Count)
                return false;

            if (carPositions != null && slot < carPositions.Length && carPositions[slot] != null)
                return true;

            return !string.IsNullOrEmpty(positions[slot].Name);
        }

        public static void StopAllTracking()
        {
            foreach (Car_Position cp in FindObjectsOfType<Car_Position>())
            {
                if (cp)
                    cp.StopTracking();
            }
        }

        public void RegisterMultiplayerRacer(Car_Position racerPosition)
        {
            if (racerPosition == null || carPositions == null)
                return;

            RegisterRacerPosition(racerPosition, racerPosition.RacerID);
            RefreshActiveRacerCount();
        }

        IEnumerator SpawnRacersAndBegin(bool multiplayerGrid = false)
        {
            int racerCount = GetGridSize(multiplayerGrid);
            carPositions = new Car_Position[racerCount];
            racerNames = new string[racerCount];
            InitializePositionLists(racerCount);

            if (!multiplayerGrid)
            {
                for (int i = 0; i < racerCount; i++)
                    carPositions[i] = null;
            }
            else
            {
                foreach (Car_Position cp in FindObjectsOfType<Car_Position>())
                {
                    if (cp.RacerID < 0 || cp.RacerID >= racerCount)
                        continue;

                    RegisterRacerPosition(cp, cp.RacerID);
                }

                RefreshActiveRacerCount();
            }

            if (!multiplayerGrid)
            {
                // Instantiate racers and prefabs
                for (int i = 0; i < racerCount; i++)
                {
                    GameObject racer = Instantiate(racerPrefabs[i], spawnPositions[i].position,
                         spawnPositions[i].rotation) as GameObject;

                    Car_Position racerPosition = racer.GetComponent<Car_Position>();
                    if (!racerPosition)
                    {
                        Debug.LogError("Racer prefab is missing Car_Position (add RCC_PlayerBridge to RCC cars): "
                            + racerPrefabs[i].name, racerPrefabs[i]);
                        continue;
                    }

                    // Show or hide car position on the top of the car
                    racerPosition.displayPosition = false;

                    Car_AI racerAI = racer.GetComponent<Car_AI>();
                    if (racerAI)
                        racerAI.raceStarted = false;

                    racerPosition.RacerID = i;

                    if (string.IsNullOrEmpty(racerPosition.RacerName))
                        racerPosition.RacerName = RCC_PlayerBridge.GetRacerNameFromPrefab(racerPrefabs[i]);

                    RegisterRacerPosition(racerPosition, i);
                }

                RefreshActiveRacerCount();
            }

            GameObject localPlayer = null;
            Car_Position localCarPosition = null;

            if (multiplayerGrid)
            {
                float timeout = 8f;
                while (timeout > 0f)
                {
                    localPlayer = GetPlayer();
                    if (localPlayer)
                    {
                        localCarPosition = GetCarPosition(localPlayer);
                        if (localCarPosition)
                            break;
                    }

                    timeout -= Time.deltaTime;
                    yield return null;
                }
            }
            else
            {
                localPlayer = GetPlayer();
                if (localPlayer)
                    localCarPosition = GetCarPosition(localPlayer);
            }

            if (!localPlayer || !localCarPosition)
            {
                Debug.LogError("Race_Manager: local player car not found or missing Car_Position.");
                yield break;
            }

            playerName = localCarPosition.RacerName;

            // Find car position component of the player car to update UI text info (position + lap)
            playerPosition = localCarPosition;

            EnsureStartCounterReady();
            if (!startCounter)
            {
                Debug.LogError("Race_Manager: Start_Counter not found in scene.");
                yield break;
            }

            SetPlayerPreRaceLock(true);

            var inputSystem = FindObjectOfType<InputSystem>();
            if (inputSystem)
                inputSystem.canControl = false;

            yield return new WaitForSeconds(3 * timeScale);

            HideRaceResultPanels();
            if (startUI)
                startUI.SetActive(true);
            canStart = true;

            Update_Positions_Display();
        }

        public void Update_Positions_Display()
        {
            Start_Finish_UI finishUi = FindObjectOfType<Start_Finish_UI>();
            if (!finishUi || finishUi.positions == null || finishUi.driversName == null)
                return;

            for (int a = 0; a < finishUi.positions.Length && a < sortedPositions.Count; a++)
            {
                if (a < finishUi.driversName.Length && finishUi.driversName[a])
                    finishUi.driversName[a].text = sortedPositions[a].Name;
            }

            for (int a = sortedPositions.Count; a < finishUi.driversName.Length; a++)
            {
                if (finishUi.driversName[a])
                    finishUi.driversName[a].text = "";
            }

            if (startUI)
            {
                Start_Finish_UI startFinish = startUI.GetComponent<Start_Finish_UI>();
                if (startFinish && startFinish.totalScores)
                {
                    startFinish.totalScores.text =
                        "Total Scores : " +
                        PlayerPrefs.GetInt("TotalScores").ToString();
                }
            }
        }
        public void StartRace_Button()
        {
            if (!dontGetKey)
            {
#if PHOTON_UNITY_NETWORKING
                if (Multiplayer.MultiplayerSession.UseMultiplayer)
                {
                    if (Photon.Pun.PhotonNetwork.IsMasterClient)
                        Multiplayer.RacingPhotonManager.Instance?.BroadcastStartRace();
                }
                else
#endif
                {
                    StartRace();
                    dontGetKey = true;
                }
            }
        }
        public void StartRace()
        {
            StartCoroutine(StartRaceDelay());
        }

        public void StartRaceFromNetwork()
        {
            if (dontGetKey)
                return;

            if (!canStart)
            {
                StartCoroutine(StartRaceFromNetworkWhenReady());
                return;
            }

            StartRace();
            dontGetKey = true;
        }

        public void FinishRaceFromNetwork()
        {
            if (raceFinished)
                return;

            Finish_Race();
        }

        public void PrepareForMultiplayerRestart()
        {
            raceFinished = false;
            raceStarted = false;
            dontGetKey = false;
            canStart = false;
            activeRacerCount = 0;

            StopAllCoroutines();
            Car_Position.StopAllTracking();
            HideRaceResultPanels();

            playerPosition = null;
            carPositions = null;
            positions.Clear();
            sortedPositions.Clear();

#if PHOTON_UNITY_NETWORKING
            _standingsBroadcastTimer = 0f;
            _lastBroadcastOrder = null;
#endif

            if (raceUI)
                raceUI.SetActive(false);
            if (startUI)
                startUI.SetActive(false);
            if (positionUI)
                positionUI.SetActive(false);
            if (mobileControls)
                mobileControls.SetActive(false);

            var pause = FindObjectOfType<Pause_Menu>();
            if (pause)
            {
                pause.raceIsStarted = false;
                if (pause.pauseMenu)
                    pause.pauseMenu.SetActive(false);
            }

            var inputSystem = FindObjectOfType<InputSystem>();
            if (inputSystem)
                inputSystem.canControl = false;

            EnsureStartCounterReady();
        }

        IEnumerator StartRaceFromNetworkWhenReady()
        {
            float timeout = 20f;
            while (timeout > 0f && !canStart)
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            if (dontGetKey || !canStart)
                yield break;

            StartRace();
            dontGetKey = true;
        }
        IEnumerator StartRaceDelay()
        {
            var inputSystem = FindObjectOfType<InputSystem>();
            if (inputSystem)
            {
                inputSystem.canControl = true;
                inputSystem.RefreshLocalPlayer();
            }

            if (startUI)
                startUI.SetActive(false);
            if (raceUI)
                raceUI.SetActive(true);

            var localInput = GetComponentInChildren<InputSystem>();
            if (localInput == null)
                localInput = FindObjectOfType<InputSystem>();

            if (mobileControls)
            {
                bool mobile = localInput && localInput.controlType == InputType.Mobile;
                mobileControls.SetActive(mobile);
            }

            // Enable or disable right side position ui
            if (PlayerPrefs.GetInt("ShowPositionUI") == 3)
                positionUI.SetActive(true);
            else
                positionUI.SetActive(false);

            if (mobileControls && localInput)
            {
                if (localInput.controlType == InputType.Mobile)
                    mobileControls.SetActive(true);
            }

            yield return new WaitForSeconds(1);

            var raceStartCounter = FindStartCounter();
            if (raceStartCounter)
                raceStartCounter.StartCounter();

            yield return new WaitForSeconds((counterNumbers) * timeScale);

            foreach (Car_AI carAI in FindObjectsOfType<Car_AI>())
            {
                if (!carAI.enabled)
                    continue;

                carAI.raceStarted = true;
                EasyCarController aiController = carAI.gameObject.GetComponent<EasyCarController>();
                if (aiController)
                    aiController.Clutch = false;
            }

            raceStarted = true;
            var pauseMenu = FindObjectOfType<Pause_Menu>();
            if (pauseMenu)
                pauseMenu.raceIsStarted = true;

            SetPlayerPreRaceLock(false);

            GameObject player = GetPlayer();
            if (player)
            {
                EasyCarAudio playerAudio = player.GetComponent<EasyCarAudio>();
                EasyCarController playerEasyCar = player.GetComponent<EasyCarController>();

                if (playerAudio)
                    playerAudio.stopRandom = true;

                if (playerEasyCar && playerEasyCar.throttleInput > 0.6f && playerAudio)
                    playerAudio.Play_StartSkid_Sound();
            }

            foreach (GameObject racerCars in GameObject.FindGameObjectsWithTag("Racer"))
            {
                EasyCarAudio racerAudio = racerCars.GetComponent<EasyCarAudio>();
                if (racerAudio)
                    racerAudio.Play_StartSkid_Sound();
            }

            // User can display the pause menu after race start

            Nitro_Feature playerNitro = player ? player.GetComponent<Nitro_Feature>() : null;
            if (playerNitro)
                playerNitro.raceIsStarted = true;

            RCC_PlayerBridge playerRCC = player ? player.GetComponent<RCC_PlayerBridge>() : null;
            if (playerRCC)
                playerRCC.SetRaceStarted(true);

            foreach (Racer_Nitro rn in GameObject.FindObjectsOfType<Racer_Nitro>())
                rn.raceIsStarted = true;

            EasyCarController easyPlayer = player ? player.GetComponent<EasyCarController>() : null;
            if (easyPlayer)
            {
                yield return new WaitForSeconds(easyPlayer.startDuration);
                easyPlayer.shaking = false;
            }
            else
                yield return new WaitForSeconds(1f);

            yield return new WaitForSeconds(1f);

            // Racers can check reverse mode after 2 seconds from the race start 
            foreach (Car_AI carAI in FindObjectsOfType<Car_AI>())
                 carAI.canReverseCheck = true;

#if PHOTON_UNITY_NETWORKING
            if (IsMultiplayerRace() && Photon.Pun.PhotonNetwork.IsMasterClient)
            {
                _lastBroadcastOrder = null;
                _standingsBroadcastTimer = StandingsBroadcastInterval;
                RebuildSortedPositions();
            }
#endif

         }
         void StopAllRaceCars()
         {
             foreach (RCC_PlayerBridge bridge in FindObjectsOfType<RCC_PlayerBridge>())
             {
                 bridge.SetCanControl(false);
                 bridge.SetRaceStarted(false);
             }

             foreach (Car_AI carAI in FindObjectsOfType<Car_AI>())
             {
                 carAI.raceStarted = false;
#if PHOTON_UNITY_NETWORKING
                 if (carAI.GetComponentInParent<Photon.Pun.PhotonView>() == null)
#endif
                     carAI.enabled = false;
             }

             foreach (EasyCarController easyCar in FindObjectsOfType<EasyCarController>())
                 easyCar.Clutch = true;
         }

         public void Finish_Race()
         {
             if (raceFinished)
                 return;

             raceFinished = true;
             StopAllRaceCars();

             GameObject player = GetPlayer();
             if (player)
             {
                 Car_AI playerAI = player.GetComponent<Car_AI>();
                 if (playerAI)
                     playerAI.enabled = true;

                 RCC_PlayerBridge playerRCC = player.GetComponent<RCC_PlayerBridge>();
                 if (playerRCC)
                     playerRCC.SetCanControl(false);
             }

             InputSystem input = FindObjectOfType<InputSystem>();
             if (input)
                 input.canControl = false;

             CameraSwitch cameraSwitch = FindObjectOfType<CameraSwitch>();
             if (cameraSwitch)
                 cameraSwitch.SelectCamera(0);

             if (raceFinishUI)
                 raceFinishUI.SetActive(true);

             Start_Finish_UI finishUi = FindObjectOfType<Start_Finish_UI>();
             if (finishUi)
             {
                 if (finishUi.finishRaceMenu)
                     finishUi.finishRaceMenu.SetActive(true);
                 if (finishUi.startButton)
                     finishUi.startButton.SetActive(false);
                 if (finishUi.raceUI)
                     finishUi.raceUI.SetActive(false);

                 if (sortedPositions.Count > 0 && sortedPositions[0].Name == playerName)
                     finishUi.Update_Award(0, levelID);
                 else if (sortedPositions.Count > 1 && sortedPositions[1].Name == playerName)
                     finishUi.Update_Award(1, levelID);
                 else if (sortedPositions.Count > 2 && sortedPositions[2].Name == playerName)
                     finishUi.Update_Award(2, levelID);
                 else
                     finishUi.Update_Award(3, levelID);
             }

             if (mobileControls)
                 mobileControls.SetActive(false);

             Update_Positions_Display();

             if (startUI)
             {
                 Start_Finish_UI startFinish = startUI.GetComponent<Start_Finish_UI>();
                 if (startFinish && startFinish.totalScores)
                 {
                     startFinish.totalScores.text =
                         "Total Scores : " +
                         PlayerPrefs.GetInt("TotalScores").ToString();
                 }
             }
         }


         void Update()
         {
             //  Start race by keyboard shortcut
             if (!dontGetKey)
             {
                 if (canStart)
                 {
                     if (Input.GetKeyDown(startKey))
                     {
#if PHOTON_UNITY_NETWORKING
                         if (Multiplayer.MultiplayerSession.UseMultiplayer)
                         {
                             if (Photon.Pun.PhotonNetwork.IsMasterClient)
                                 Multiplayer.RacingPhotonManager.Instance?.BroadcastStartRace();
                         }
                         else
#endif
                         {
                             StartRace();
                             dontGetKey = true;
                         }
                     }
                 }
             }


             if (!playerPosition)
                 return;

             // Update ui info (player position + current lap   )
             if (playerInfo)
                 playerInfo.text = "Pos : " + (playerPosition.currentPosition + 1).ToString()
                 + " / " + Mathf.Max(activeRacerCount, 1).ToString();
             else
                 Debug.Log("Please add -Position Info- text object in the -Race Manager- component");

             if (playerPosition.currentLap > 0)
             {
                 if (lapInfo)
                     lapInfo.text = "Lap : " + playerPosition.currentLap.ToString()
                      + " / " + totalLaps.ToString();
                 else
                     Debug.Log("Please add -Lap Info- text object in the -Race Manager- component");
             }
             else
             {
                 if (lapInfo)
                     lapInfo.text = "Lap : 1" + " / " + totalLaps.ToString();
                 else
                     Debug.Log("Please add -Lap Info- text object in the -Race Manager- component");
             }
             //_________________________________

             // Positions info
             for (int pos = 0; pos < racerInfo.Length; pos++)
             {
                 try
                 {
                     if (racerInfo[pos] && pos < sortedPositions.Count)
                         racerInfo[pos].text = "   " + (pos + 1).ToString() + "   |   " + sortedPositions[pos].Name;
                     else if (racerInfo[pos])
                         racerInfo[pos].text = "";
                 }
                 catch { }
             }
         }

         // List and sort car positions based on the distance from the checkpoints
         public void Update_Position(int racerID, float progress)
         {
             if (racerID < 0 || racerID >= positions.Count)
                 return;

             if (!IsActiveRacerSlot(racerID))
                 return;

#if PHOTON_UNITY_NETWORKING
             if (IsMultiplayerRace())
             {
                 if (!Photon.Pun.PhotonNetwork.IsMasterClient)
                 {
                     if (IsLocalHumanSlot(racerID))
                         Multiplayer.RacingPhotonManager.Instance?.SendRaceProgress(racerID, progress);
                     return;
                 }

                 if (IsRemoteHumanSlotOnMaster(racerID))
                     return;
             }
#endif

             positions[racerID].Position = progress;
             RebuildSortedPositions();
         }

#if PHOTON_UNITY_NETWORKING
         public void OnRemoteRaceProgress(int slot, float progress)
         {
             if (!IsMultiplayerRace() || !Photon.Pun.PhotonNetwork.IsMasterClient)
                 return;

             if (slot < 0 || slot >= positions.Count || !IsHumanSlot(slot))
                 return;

             positions[slot].Position = progress;
             RebuildSortedPositions();
         }

         public void ApplyNetworkStandings(int[] orderedSlots)
         {
             if (!IsMultiplayerRace() || Photon.Pun.PhotonNetwork.IsMasterClient)
                 return;

             if (orderedSlots == null || orderedSlots.Length == 0)
                 return;

             sortedPositions.Clear();
             for (int i = 0; i < orderedSlots.Length; i++)
             {
                 int id = orderedSlots[i];
                 if (id < 0 || id >= positions.Count || !IsActiveRacerSlot(id))
                     continue;

                 sortedPositions.Add(positions[id]);
             }

             ApplySortedResults();
         }

         bool IsMultiplayerRace()
         {
             return Multiplayer.MultiplayerSession.UseMultiplayer && Photon.Pun.PhotonNetwork.InRoom;
         }

         int GetHumanPlayerCount()
         {
             return Photon.Pun.PhotonNetwork.PlayerList.Length;
         }

         bool IsHumanSlot(int slot)
         {
             return slot >= 0 && slot < GetHumanPlayerCount();
         }

         bool IsLocalHumanSlot(int slot)
         {
             return slot == Multiplayer.RacingPhotonManager.GetLocalPlayerSlot();
         }

         bool IsRemoteHumanSlotOnMaster(int slot)
         {
             return Photon.Pun.PhotonNetwork.IsMasterClient && IsHumanSlot(slot) && !IsLocalHumanSlot(slot);
         }
#endif

         void RebuildSortedPositions()
         {
             var activePositions = new List<Racer_Position>();
             for (int i = 0; i < positions.Count; i++)
             {
                 if (IsActiveRacerSlot(i))
                     activePositions.Add(positions[i]);
             }

             sortedPositions = activePositions.OrderBy(number => number.Position).ToList();
             sortedPositions.Reverse();
             ApplySortedResults();

#if PHOTON_UNITY_NETWORKING
             if (IsMultiplayerRace() && Photon.Pun.PhotonNetwork.IsMasterClient)
                 BroadcastStandingsIfDue();
#endif
         }

         void ApplySortedResults()
         {
             if (!playerPosition)
                 return;

             for (int b = 0; b < sortedPositions.Count; b++)
             {
                 if (playerPosition.RacerID == sortedPositions[b].ID)
                 {
                     playerPosition.currentPosition = b;
                     break;
                 }
             }

             if (carPositions == null)
                 return;

             for (int a = 0; a < carPositions.Length; a++)
             {
                 if (carPositions[a] == null)
                     continue;

                 for (int c = 0; c < sortedPositions.Count; c++)
                 {
                     if (sortedPositions[c].ID == carPositions[a].RacerID)
                     {
                         carPositions[a].Update_Position(c);
                         break;
                     }
                 }
             }
         }

#if PHOTON_UNITY_NETWORKING
         void BroadcastStandingsIfDue()
         {
             _standingsBroadcastTimer += Time.deltaTime;
             if (_standingsBroadcastTimer < StandingsBroadcastInterval)
                 return;

             _standingsBroadcastTimer = 0f;

             int[] order = new int[sortedPositions.Count];
             for (int i = 0; i < sortedPositions.Count; i++)
                 order[i] = sortedPositions[i].ID;

             if (_lastBroadcastOrder != null && ArraysEqual(_lastBroadcastOrder, order))
                 return;

             _lastBroadcastOrder = (int[])order.Clone();
             Multiplayer.RacingPhotonManager.Instance?.BroadcastRaceStandings(order);
         }

         static bool ArraysEqual(int[] a, int[] b)
         {
             if (a == null || b == null || a.Length != b.Length)
                 return false;

             for (int i = 0; i < a.Length; i++)
             {
                 if (a[i] != b[i])
                     return false;
             }

             return true;
         }
#endif

        //_________________________________

        GameObject GetPlayer()
        {
            return RCC_PlayerBridge.FindLocalPlayerObject();
        }

        static Car_Position GetCarPosition(GameObject racer)
        {
            if (!racer)
                return null;

            var pos = racer.GetComponent<Car_Position>();
            if (pos)
                return pos;

            return racer.GetComponentInChildren<Car_Position>();
        }

        Start_Counter FindStartCounter()
        {
            Start_Counter counter = FindObjectOfType<Start_Counter>(true);
            if (counter)
                return counter;

            Start_Counter[] counters = Resources.FindObjectsOfTypeAll<Start_Counter>();
            for (int i = 0; i < counters.Length; i++)
            {
                if (counters[i] && counters[i].gameObject.scene.IsValid())
                    return counters[i];
            }

            return null;
        }

        void EnsureStartCounterReady()
        {
            Start_Counter counter = FindStartCounter();
            if (!counter)
                return;

            counter.gameObject.SetActive(true);
            counter.timeScale = timeScale;
            startCounter = counter.gameObject;
        }

        public void HideRaceResultPanels()
        {
            if (raceFinishUI)
                raceFinishUI.SetActive(false);

            Start_Finish_UI[] finishPanels = FindObjectsOfType<Start_Finish_UI>(true);
            for (int i = 0; i < finishPanels.Length; i++)
            {
                if (finishPanels[i])
                    finishPanels[i].ResetForNewRace();
            }
        }

        void SetPlayerPreRaceLock(bool locked)
        {
#if PHOTON_UNITY_NETWORKING
            if (IsMultiplayerRace())
            {
                Multiplayer.PhotonCarDriver.RefreshLocalPlayerForRace(!locked);
            }
#endif

            GameObject player = GetPlayer();
            if (!player)
                return;

            RCC_PlayerBridge playerRCC = player.GetComponent<RCC_PlayerBridge>();
            if (playerRCC)
            {
#if PHOTON_UNITY_NETWORKING
                if (IsMultiplayerRace())
                    return;
#endif
                playerRCC.SetEngine(true);
                playerRCC.SetCanControl(!locked);
                return;
            }

            EasyCarController easyCar = player.GetComponent<EasyCarController>();
            if (easyCar)
                easyCar.Clutch = locked;
        }

    }
}