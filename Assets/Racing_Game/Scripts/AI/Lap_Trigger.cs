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
    public class Lap_Trigger : MonoBehaviour
    {
        public string PlayerTag = "Player";
        public string RacerTag = "Racer";

        void OnTriggerExit(Collider col)
        {
            if (!Race_ColliderHelper.IsPlayerOrRacer(col, PlayerTag, RacerTag))
                return;

            Car_Position carPosition = Race_ColliderHelper.GetCarPosition(col);
            if (!carPosition)
                return;

            carPosition.currentLap = carPosition.currentLap + 1;
        }
    }
}