using UnityEngine;
using UnityEngine.SceneManagement;

namespace ALIyerEdon.Multiplayer
{
    public class NetworkRaceSceneHook : MonoBehaviour
    {
        void Awake()
        {
            if (!MultiplayerSession.UseMultiplayer)
                return;

#if PHOTON_UNITY_NETWORKING
            if (!FindObjectOfType<PhotonRaceCoordinator>())
            {
                var go = new GameObject("PhotonRaceCoordinator");
                var coord = go.AddComponent<PhotonRaceCoordinator>();
                coord.raceManager = FindObjectOfType<Race_Manager>();
            }
#endif
        }
    }

    public static class MultiplayerSceneLoader
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            HandleSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            string sceneName = scene.name;

            if (sceneName == "Lobby" && Object.FindObjectOfType<LobbyUI>() == null)
            {
                var go = new GameObject("LobbyUI");
                go.AddComponent<LobbyUI>();
            }

            if (sceneName.StartsWith("Race_Track") && Object.FindObjectOfType<NetworkRaceSceneHook>() == null)
            {
                var hook = new GameObject("NetworkRaceSceneHook");
                hook.AddComponent<NetworkRaceSceneHook>();
            }

            if (sceneName.StartsWith("Race_Track") && RCCP_SceneManager.Instance)
                RCCP_SceneManager.Instance.registerLastVehicleAsPlayer = false;

            if (sceneName == "Garage" && Object.FindObjectOfType<GarageOnlineButton>() == null)
            {
                var go = new GameObject("GarageOnlineButton");
                go.AddComponent<GarageOnlineButton>();
            }
        }
    }
}
