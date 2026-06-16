using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ALIyerEdon
{
    public class RPM : MonoBehaviour
    {
        [Header("RPM Meter___________________________________________")]
        public Image rpmSlider;
        public Text speed;
        public Text gear;
        public float speedMultiplier = 1.7f;

        [Header("Display___________________________________________")]
        public UnityEngine.UI.Image radialImage;
        public RectTransform targetObject;
        public float minAngle = 30;
        public float maxAngle = 300;

        EasyCarController carController;
        RCCP_CarController rccCar;
        float rpm;

        void Update()
        {
            if (!EnsureCarBound())
                return;

            if (!radialImage || !rpmSlider || !speed || !gear || !targetObject)
                return;

            if (radialImage.type != Image.Type.Filled || radialImage.fillMethod != Image.FillMethod.Radial360)
                return;

            float targetRpm;
            float displaySpeed;
            int displayGear;

            if (rccCar)
            {
                float rpmRange = Mathf.Max(rccCar.maxEngineRPM - rccCar.minEngineRPM, 1f);
                targetRpm = Mathf.Clamp01((rccCar.engineRPM - rccCar.minEngineRPM) / rpmRange);
                displaySpeed = Mathf.Abs(rccCar.speed);
                displayGear = Mathf.Max(1, rccCar.currentGear + 1);
            }
            else
            {
                targetRpm = carController.Revs;
                displaySpeed = carController.currentSpeed * speedMultiplier;
                displayGear = 1 + carController.currentGear;
            }

            float angle = radialImage.fillAmount * 360f;
            angle = Mathf.Clamp(angle, minAngle, maxAngle);
            targetObject.localRotation = Quaternion.Euler(0f, 0f, -angle);

            rpm = Mathf.Lerp(rpm, targetRpm, Time.deltaTime * 5f);
            rpmSlider.fillAmount = Mathf.Clamp(rpm - 0.1f, 0.07f, 0.7f);
            speed.text = Mathf.RoundToInt(displaySpeed).ToString() + " km";
            gear.text = displayGear.ToString();
        }

        bool EnsureCarBound()
        {
            if (IsCarReferenceValid())
                return true;

            rccCar = null;
            carController = null;

            GameObject player = RCC_PlayerBridge.FindLocalPlayerObject();
            if (!player)
                return false;

            RCC_PlayerBridge bridge = player.GetComponent<RCC_PlayerBridge>();
            if (bridge && bridge.Car)
            {
                rccCar = bridge.Car;
                return true;
            }

            carController = player.GetComponent<EasyCarController>();
            return carController != null;
        }

        bool IsCarReferenceValid()
        {
            if (rccCar)
                return true;

            if (carController)
                return true;

            return false;
        }
    }
}
