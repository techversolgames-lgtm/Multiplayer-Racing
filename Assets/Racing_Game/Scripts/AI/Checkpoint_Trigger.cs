//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ALIyerEdon;

namespace ALIyerEdon
{
    public class Checkpoint_Trigger : MonoBehaviour
    {
        public string PlayerTag = "Player";
        public string RacerTag = "Racer";

        public int currentCheckpoint = 0;

        void OnTriggerEnter(Collider col)
        {
            if (!Race_ColliderHelper.IsPlayerOrRacer(col, PlayerTag, RacerTag))
                return;

            Car_Position carPosition = Race_ColliderHelper.GetCarPosition(col);
            if (!carPosition)
                return;

            carPosition.currentCheckpoint = currentCheckpoint;

                // Pass to the next checkpoint
                if (currentCheckpoint < GetComponentInParent<Checkpoint_Manager>().checkpoints.Count - 1)
                {
                    carPosition.nextCheckpoint =
                        GetComponentInParent<Checkpoint_Manager>().checkpoints[carPosition.currentCheckpoint + 1];
                }

                // Siwtch to the first checkpoint at the final checkpoint
                if (currentCheckpoint == GetComponentInParent<Checkpoint_Manager>().checkpoints.Count - 1)
                {
                    carPosition.nextCheckpoint =
                        GetComponentInParent<Checkpoint_Manager>().checkpoints[0];
                }

                // Only player can pass to the next lap on the center of the race track
                if (currentCheckpoint == GetComponentInParent<Checkpoint_Manager>().checkpoints.Count /2)
                {
                    carPosition.canPassLap = true;
                }

                // Pass to the next Lap
                if (currentCheckpoint == 0)
                {
                    if (carPosition.canPassLap == true)
                        carPosition.currentLap++;

                    if (Race_ColliderHelper.IsPlayer(col, PlayerTag))
                    {
                        Race_Manager raceManager = FindObjectOfType<Race_Manager>();
                        if (!raceManager)
                            return;

                        if (carPosition.currentLap > raceManager.totalLaps)
                        {
#if PHOTON_UNITY_NETWORKING
                            if (Multiplayer.MultiplayerSession.UseMultiplayer &&
                                Photon.Pun.PhotonNetwork.InRoom)
                            {
                                Multiplayer.RacingPhotonManager.Instance?.BroadcastFinishRace();
                            }
                            else
#endif
                            {
                                raceManager.Finish_Race();
                            }
                        }
                    }

                    // Can not pass the lap for multiple times at a same time
                    carPosition.canPassLap = false;
               
                }
        }
    }
}