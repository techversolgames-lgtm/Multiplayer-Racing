//______________________________________________
// Bridges RCC player vehicles into the ALIyerEdon race system.
//______________________________________________

using UnityEngine;

namespace ALIyerEdon
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public class RCC_PlayerBridge : MonoBehaviour
    {
        [Tooltip("Displayed in race position UI")]
        public string racerName = "Player";

        RCCP_CarController _car;
        RCCP_Input _input;
        RCCP_Nos _nos;
        Transform _cameraLookTarget;
        bool _raceStarted;
        float _nosInput;

        public RCCP_CarController Car => _car;
        public bool HasNitro => _nos != null;
        public bool RaceStarted => _raceStarted;
        public float NitroAmountPercent => _nos ? _nos.amount * 100f : 0f;

        public void SetRaceStarted(bool started)
        {
            _raceStarted = started;
        }

        public void SetNosInput(float nos)
        {
            _nosInput = Mathf.Clamp01(nos);
        }

        public bool NitroAllowed()
        {
            return _raceStarted && _nos != null;
        }

        public float GetNosInputForFrame()
        {
            return _nosInput;
        }

        void CacheNitro()
        {
            if (_car && _car.OtherAddonsManager != null)
                _nos = _car.OtherAddonsManager.Nos;
        }

        void Awake()
        {
            _car = GetComponent<RCCP_CarController>();
            _input = GetComponentInChildren<RCCP_Input>();

            if (!_car)
            {
                Debug.LogError("RCC_PlayerBridge requires RCCP_CarController on the same object.", this);
                enabled = false;
                return;
            }

            SetupRaceComponents();
            SetupCameraTarget();
            SetupCheckpointCollider();
            InitializeCheckpoint();

#if PHOTON_UNITY_NETWORKING
            if (!Multiplayer.MultiplayerSession.UseMultiplayer && RCCP_SceneManager.Instance)
                RCCP_SceneManager.Instance.RegisterPlayer(_car, false, true);
#else
            if (RCCP_SceneManager.Instance)
                RCCP_SceneManager.Instance.RegisterPlayer(_car, false, true);
#endif
        }

        public void RegisterAsLocalPlayer()
        {
            RegisterAsLocalPlayer(false);
        }

        public void RegisterAsLocalPlayer(bool isControllable)
        {
            if (!IsLocalMultiplayerVehicle())
                return;

            if (RCCP_SceneManager.Instance && _car)
                RCCP_SceneManager.Instance.RegisterPlayer(_car, isControllable, true);
        }

        public void PrepareForRaceControl(bool canDrive)
        {
            if (!_car)
                return;

            RegisterAsLocalPlayer(canDrive);
        }

        bool IsLocalMultiplayerVehicle()
        {
#if PHOTON_UNITY_NETWORKING
            if (!Multiplayer.MultiplayerSession.UseMultiplayer)
                return true;

            var view = GetComponent<Photon.Pun.PhotonView>();
            return view != null && view.IsMine;
#else
            return true;
#endif
        }

        void SetupCheckpointCollider()
        {
            if (GetComponent<Collider>())
                return;

            BoxCollider bodyCollider = gameObject.AddComponent<BoxCollider>();
            bodyCollider.isTrigger = false;
            bodyCollider.center = new Vector3(0f, 0.55f, 0f);
            bodyCollider.size = new Vector3(1.8f, 1.1f, 4.4f);
        }

        void InitializeCheckpoint()
        {
            var carPosition = GetComponent<Car_Position>();
            if (!carPosition || carPosition.nextCheckpoint)
                return;

            var checkpointManager = FindObjectOfType<Checkpoint_Manager>();
            if (checkpointManager && checkpointManager.checkpoints.Count > 0)
                carPosition.nextCheckpoint = checkpointManager.checkpoints[0];
        }

        void Start()
        {
            InitializeCheckpoint();
            CacheNitro();
        }

        void SetupRaceComponents()
        {
            var carPosition = GetComponent<Car_Position>();
            if (!carPosition)
                carPosition = gameObject.AddComponent<Car_Position>();

            if (string.IsNullOrEmpty(carPosition.RacerName))
                carPosition.RacerName = racerName;

            var carAI = GetComponent<Car_AI>();
            if (!carAI)
            {
                carAI = gameObject.AddComponent<Car_AI>();
                carAI.enabled = false;
            }
        }

        void SetupCameraTarget()
        {
            var carAI = GetComponent<Car_AI>();
            if (carAI && carAI.rayPosition)
            {
                _cameraLookTarget = carAI.rayPosition;
                return;
            }

            var rayObject = new GameObject("RayPosition");
            rayObject.transform.SetParent(transform, false);
            rayObject.transform.localPosition = new Vector3(0f, 0.5f, 2f);

            if (carAI)
                carAI.rayPosition = rayObject.transform;

            _cameraLookTarget = rayObject.transform;
        }

        public Transform GetCameraLookTarget()
        {
            if (_cameraLookTarget)
                return _cameraLookTarget;

            var carAI = GetComponent<Car_AI>();
            if (carAI && carAI.rayPosition)
                return carAI.rayPosition;

            return transform;
        }

        public void ApplyInputs(float motor, float steer, bool handBrake)
        {
            if (!_input)
                return;

            var inputs = new RCCP_Inputs();

            if (motor >= 0f)
            {
                inputs.throttleInput = motor;
                inputs.brakeInput = 0f;
            }
            else
            {
                inputs.throttleInput = 0f;
                inputs.brakeInput = -motor;
            }

            inputs.steerInput = steer;
            inputs.handbrakeInput = handBrake ? 1f : 0f;
            inputs.nosInput = _nosInput;

            _input.OverrideInputs(inputs);
        }

        public void SetCanControl(bool state)
        {
            if (_car)
                _car.SetCanControl(state);
        }

        public void SetEngine(bool state)
        {
            if (_car)
                _car.SetEngine(state);
        }

        public static RCC_PlayerBridge FindOnPlayer()
        {
            var player = FindLocalPlayerObject();
            return player ? player.GetComponent<RCC_PlayerBridge>() : null;
        }

        public static GameObject FindLocalPlayerObject()
        {
#if PHOTON_UNITY_NETWORKING
            if (Multiplayer.MultiplayerSession.UseMultiplayer)
            {
                var views = Object.FindObjectsOfType<Photon.Pun.PhotonView>();
                for (int i = 0; i < views.Length; i++)
                {
                    if (views[i].IsMine && views[i].GetComponent<RCC_PlayerBridge>())
                        return views[i].gameObject;
                }
            }
#endif
            return GameObject.FindGameObjectWithTag("Player");
        }

        public static string GetRacerNameFromPrefab(GameObject prefab)
        {
            if (!prefab)
                return "Player";

            var carPosition = prefab.GetComponent<Car_Position>();
            if (carPosition && !string.IsNullOrEmpty(carPosition.RacerName))
                return carPosition.RacerName;

            var bridge = prefab.GetComponent<RCC_PlayerBridge>();
            if (bridge && !string.IsNullOrEmpty(bridge.racerName))
                return bridge.racerName;

            return prefab.name;
        }
    }
}
