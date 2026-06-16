//______________________________________________
// Resolves race car components from any child collider.
//______________________________________________

using UnityEngine;

namespace ALIyerEdon
{
    public static class Race_ColliderHelper
    {
        public static Car_Position GetCarPosition(Collider col)
        {
            return col ? col.GetComponentInParent<Car_Position>() : null;
        }

        public static bool IsPlayerOrRacer(Collider col, string playerTag, string racerTag)
        {
            Car_Position carPosition = GetCarPosition(col);
            if (!carPosition)
                return false;

            return carPosition.CompareTag(playerTag) || carPosition.CompareTag(racerTag);
        }

        public static bool IsPlayer(Collider col, string playerTag)
        {
            Car_Position carPosition = GetCarPosition(col);
            return carPosition && carPosition.CompareTag(playerTag);
        }
    }
}
