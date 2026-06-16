#if PHOTON_UNITY_NETWORKING
using System.Collections;
using ALIyerEdon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace ALIyerEdon.Multiplayer
{
    public class PhotonRaceCoordinator : MonoBehaviour
    {
        public Race_Manager raceManager;
        public bool spawnComplete;

        IEnumerator Start()
        {
            if (!MultiplayerSession.UseMultiplayer)
            {
                spawnComplete = true;
                yield break;
            }

            if (raceManager == null)
                raceManager = FindObjectOfType<Race_Manager>();

            if (raceManager == null)
                yield break;

            while (!PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.InRoom)
                yield return null;

            while (!PhotonNetwork.IsMessageQueueRunning)
                yield return null;

            yield return new WaitForSecondsRealtime(0.5f);

            DisableRccAutoPlayerRegistration();
            CleanupNetworkRaceCars();
            yield return null;

            if (RacingPhotonManager.Instance != null)
                RacingPhotonManager.Instance.PushLocalCarSelection();

            RegisterPrefabsForRace();

            float wait = 8f;
            while (wait > 0f && !AllPlayersHaveCarId())
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }

            // Stagger spawns so Photon instantiate events are not lost during scene reload.
            int actor = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
            yield return new WaitForSecondsRealtime(0.25f * actor);

            yield return StartCoroutine(SpawnLocalHumanCar());
            yield return StartCoroutine(WaitForAllHumanCars());
            yield return StartCoroutine(SpawnAICars());
            yield return StartCoroutine(WaitForLocalOwnedCar());

            spawnComplete = true;
            raceManager.BeginAfterMultiplayerSpawn();
        }

        public void RestartRace()
        {
            StopAllCoroutines();
            spawnComplete = false;
            StartCoroutine(RestartRoutine());
        }

        IEnumerator RestartRoutine()
        {
            if (!MultiplayerSession.UseMultiplayer || raceManager == null)
                yield break;

            while (!PhotonNetwork.IsConnectedAndReady || !PhotonNetwork.InRoom)
                yield return null;

            while (!PhotonNetwork.IsMessageQueueRunning)
                yield return null;

            raceManager.PrepareForMultiplayerRestart();

            DisableRccAutoPlayerRegistration();
            CleanupNetworkRaceCars();
            DestroyLocalAICars();
            yield return new WaitForSecondsRealtime(0.75f);

            while (!PhotonNetwork.IsMessageQueueRunning)
                yield return null;

            if (RacingPhotonManager.Instance != null)
                RacingPhotonManager.Instance.PushLocalCarSelection();

            RegisterPrefabsForRace();

            float wait = 8f;
            while (wait > 0f && !AllPlayersHaveCarId())
            {
                wait -= Time.unscaledDeltaTime;
                yield return null;
            }

            int actor = PhotonNetwork.LocalPlayer != null ? PhotonNetwork.LocalPlayer.ActorNumber : 1;
            yield return new WaitForSecondsRealtime(0.2f * actor);

            yield return StartCoroutine(SpawnLocalHumanCar());
            yield return StartCoroutine(WaitForAllHumanCars());
            yield return StartCoroutine(SpawnAICars());
            yield return StartCoroutine(WaitForLocalOwnedCar());

            spawnComplete = true;
            raceManager.BeginAfterMultiplayerSpawn();
        }

        static void DestroyLocalAICars()
        {
            Car_Position.StopAllTracking();

            var positions = FindObjectsOfType<Car_Position>();
            for (int i = 0; i < positions.Length; i++)
            {
                if (!positions[i] || positions[i].GetComponentInParent<PhotonView>() != null)
                    continue;

                Destroy(positions[i].gameObject);
            }
        }

        IEnumerator WaitForLocalOwnedCar()
        {
            float timeout = 20f;
            while (timeout > 0f && !HasValidLocalCar())
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!HasValidLocalCar())
            {
                Debug.LogWarning("PhotonRaceCoordinator: retrying local car spawn.");
                yield return StartCoroutine(SpawnLocalHumanCar());
                yield return new WaitForSecondsRealtime(0.5f);
            }

            if (!HasValidLocalCar())
                Debug.LogError("PhotonRaceCoordinator: timed out waiting for local networked car.");

            PhotonCarDriver.RefreshLocalPlayerForRace(false);
        }

        IEnumerator WaitForAllHumanCars()
        {
            int expected = PhotonNetwork.PlayerList.Length;
            float timeout = 25f;

            while (timeout > 0f)
            {
                if (CountNetworkHumanCars() >= expected)
                    yield break;

                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            Debug.LogWarning("PhotonRaceCoordinator: timed out waiting for all human cars (" +
                CountNetworkHumanCars() + "/" + expected + ").");
        }

        static int CountNetworkHumanCars()
        {
            int count = 0;
            var views = FindObjectsOfType<PhotonView>();
            for (int i = 0; i < views.Length; i++)
            {
                if (views[i].GetComponent<RCC_PlayerBridge>())
                    count++;
            }

            return count;
        }

        static bool HasValidLocalCar()
        {
            int slot = RacingPhotonManager.GetLocalPlayerSlot();
            if (slot < 0)
                return false;

            var views = FindObjectsOfType<PhotonView>();
            for (int i = 0; i < views.Length; i++)
            {
                if (!views[i].IsMine || !views[i].GetComponent<RCC_PlayerBridge>())
                    continue;

                var pos = views[i].GetComponent<Car_Position>();
                if (!pos)
                    pos = views[i].GetComponentInChildren<Car_Position>();

                if (pos && pos.RacerID == slot)
                    return true;
            }

            return false;
        }

        static void DisableRccAutoPlayerRegistration()
        {
            if (RCCP_SceneManager.Instance)
                RCCP_SceneManager.Instance.registerLastVehicleAsPlayer = false;
        }

        static void CleanupNetworkRaceCars()
        {
            RacingPhotonManager.CleanupLocalNetworkCars();
        }

        void RegisterPrefabsForRace()
        {
            var manager = RacingPhotonManager.EnsureInstance();
            if (manager == null || raceManager == null || raceManager.playerPrefabs == null)
                return;

            manager.PrefabPool.Clear();

            for (int i = 0; i < raceManager.playerPrefabs.Length; i++)
            {
                if (raceManager.playerPrefabs[i] != null)
                    manager.PrefabPool.Register(raceManager.playerPrefabs[i]);
            }
        }

        static bool AllPlayersHaveCarId()
        {
            var players = PhotonNetwork.PlayerList;
            for (int i = 0; i < players.Length; i++)
            {
                if (!players[i].CustomProperties.ContainsKey(RacingPhotonManager.PlayerPropCarId))
                    return false;
            }

            return players.Length > 0;
        }

        IEnumerator SpawnLocalHumanCar()
        {
            CleanupNetworkRaceCars();
            yield return null;

            if (HasValidLocalCar())
                yield break;

            int slot = RacingPhotonManager.GetLocalPlayerSlot();
            if (slot < 0)
            {
                Debug.LogError("PhotonRaceCoordinator: could not find local player slot.");
                yield break;
            }

            int carId = RacingPhotonManager.GetPlayerCarId(PhotonNetwork.LocalPlayer);
            if (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(RacingPhotonManager.PlayerPropCarId))
                carId = MultiplayerSession.LocalCarId;
            string name = string.IsNullOrEmpty(PhotonNetwork.NickName)
                ? "Player " + PhotonNetwork.LocalPlayer.ActorNumber
                : PhotonNetwork.NickName;

            SpawnHumanCar(slot, carId, name);
            yield return new WaitForSecondsRealtime(0.35f);
        }

        IEnumerator SpawnAICars()
        {
            int slot = Mathf.Min(PhotonNetwork.PlayerList.Length, MultiplayerSession.MaxPlayers);

            for (; slot < raceManager.racerPrefabs.Length && slot < MultiplayerSession.MaxPlayers; slot++)
            {
                SpawnAICar(slot);
                yield return null;
            }
        }

        void SpawnHumanCar(int slot, int carId, string displayName)
        {
            int index = Mathf.Clamp(carId, 0, raceManager.playerPrefabs.Length - 1);
            GameObject source = raceManager.playerPrefabs[index];
            if (source == null)
            {
                Debug.LogError("PhotonRaceCoordinator: missing player prefab at index " + index);
                return;
            }

            if (slot < 0 || slot >= raceManager.spawnPositions.Length)
            {
                Debug.LogError("PhotonRaceCoordinator: invalid spawn slot " + slot);
                return;
            }

            Transform spawn = raceManager.spawnPositions[slot];
            GameObject instance = PhotonNetwork.Instantiate(source.name, spawn.position, spawn.rotation);
            if (instance == null)
            {
                Debug.LogError("PhotonRaceCoordinator: failed to spawn " + source.name + " for " + displayName);
                return;
            }

            SetupSlot(instance, slot, displayName);
            StabilizeSpawnedCar(instance, spawn, true);
            PhotonCarDriver.RefreshLocalPlayerForRace(false);
            Debug.Log("Spawned local " + source.name + " slot " + slot + " carId " + carId);
        }

        void SpawnAICar(int slot)
        {
            if (slot < 0 || slot >= raceManager.spawnPositions.Length)
                return;

            GameObject source = raceManager.racerPrefabs[Mathf.Min(slot, raceManager.racerPrefabs.Length - 1)];
            Transform spawn = raceManager.spawnPositions[slot];
            GameObject racer = Instantiate(source, spawn.position, spawn.rotation);
            racer.tag = "Racer";
            SetupSlot(racer, slot, source.GetComponent<Car_Position>()?.RacerName ?? source.name);
            StabilizeSpawnedCar(racer, spawn, false);
        }

        static void StabilizeSpawnedCar(GameObject racer, Transform spawn, bool humanNetworkCar)
        {
            if (!racer || !spawn)
                return;

            racer.transform.SetPositionAndRotation(spawn.position, spawn.rotation);

            var rb = racer.GetComponent<Rigidbody>();
            if (rb)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.Sleep();
            }

            var car = racer.GetComponent<RCCP_CarController>();
            if (car)
            {
                RCCP.Transport(car, spawn.position, spawn.rotation);
                car.SetCanControl(false);
                if (humanNetworkCar)
                    car.SetEngine(true);
                else
                    car.SetEngine(false);
            }
        }

        void SetupSlot(GameObject racer, int slot, string displayName)
        {
            var pos = racer.GetComponent<Car_Position>();
            if (!pos)
                pos = racer.GetComponentInChildren<Car_Position>();

            if (pos)
            {
                pos.RacerID = slot;
                pos.RacerName = displayName;
                pos.displayPosition = false;
                pos.currentLap = 0;
                pos.currentCheckpoint = 0;
                pos.canPassLap = false;
                pos.currentPosition = slot;

                var checkpointManager = FindObjectOfType<Checkpoint_Manager>();
                if (checkpointManager && checkpointManager.checkpoints.Count > 0)
                    pos.nextCheckpoint = checkpointManager.checkpoints[0];

                pos.BeginTracking();

                if (raceManager)
                    raceManager.RegisterMultiplayerRacer(pos);
            }

            var ai = racer.GetComponent<Car_AI>();
            if (ai)
                ai.raceStarted = false;
        }
    }
}
#endif
