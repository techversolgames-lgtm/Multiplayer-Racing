//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ALIyerEdon;

namespace ALIyerEdon
{
    public class Pause_Menu : MonoBehaviour
    {
        public GameObject pauseMenu;
        public Text Loading;

        public string GarageScene = "Garage";

        [HideInInspector] public bool raceIsStarted = false;

        public void Pause()
        {
            if (raceIsStarted)
            {
                AudioListener.volume = 0;
                Time.timeScale = 0;
                pauseMenu.SetActive(true);
            }
        }

        public void Resume()
        {
            AudioListener.volume = 1f;
            Time.timeScale = FindObjectOfType<Race_Manager>().timeScale;
            pauseMenu.SetActive(false);
        }

        public void Restart()
        {
            if (Loading)
            {
                Loading.gameObject.SetActive(true);
                Loading.text = "Loading...";
            }

            if (pauseMenu)
                pauseMenu.SetActive(false);

            AudioListener.volume = 1f;
            Time.timeScale = 1f;

            var raceManager = FindObjectOfType<Race_Manager>();
            if (raceManager)
                raceManager.HideRaceResultPanels();

#if PHOTON_UNITY_NETWORKING
            if (Multiplayer.MultiplayerSession.UseMultiplayer &&
                Photon.Pun.PhotonNetwork.InRoom)
            {
                var photon = Multiplayer.RacingPhotonManager.Instance
                    ?? Multiplayer.RacingPhotonManager.EnsureInstance();
                photon.RestartRaceScene();
                return;
            }
#endif

            RestoreTimeBeforeLoad();
            UnityEngine.SceneManagement.SceneManager.LoadScene(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }

        public void Exit()
        {
            if (Loading)
                Loading.text = "Loading...";

#if PHOTON_UNITY_NETWORKING
            if (Multiplayer.MultiplayerSession.UseMultiplayer &&
                Photon.Pun.PhotonNetwork.InRoom)
            {
                Multiplayer.RacingPhotonManager.PrepareSceneTransition();
                var photon = Multiplayer.RacingPhotonManager.Instance;
                if (photon != null)
                    photon.LeaveRoom();
                Multiplayer.MultiplayerSession.UseMultiplayer = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(GarageScene);
                return;
            }
#endif

            RestoreTimeBeforeLoad();
            UnityEngine.SceneManagement.SceneManager.LoadScene(GarageScene);
        }

        void RestoreTimeBeforeLoad()
        {
            AudioListener.volume = 1f;
            var raceManager = FindObjectOfType<Race_Manager>();
            Time.timeScale = raceManager ? raceManager.timeScale : 1f;
        }
    }
}
