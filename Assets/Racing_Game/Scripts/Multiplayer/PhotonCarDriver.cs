#if PHOTON_UNITY_NETWORKING
using System.Collections;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using ALIyerEdon;

namespace ALIyerEdon.Multiplayer
{
    [DefaultExecutionOrder(-40)]
    public class PhotonCarDriver : MonoBehaviourPunCallbacks, IPunOwnershipCallbacks
    {
        bool _identityApplied;
        // Shared "race driving enabled" flag so ownership callbacks don't depend on Pause_Menu timing.
        static bool s_canDrive = false;

        void OnEnable()
        {
            StartCoroutine(ApplyWhenReady());
        }

        IEnumerator ApplyWhenReady()
        {
            float timeout = 5f;
            while (timeout > 0f && (!photonView || photonView.Owner == null))
            {
                timeout -= Time.deltaTime;
                yield return null;
            }

            ApplyNetworkIdentity();
            ApplyOwnership();
        }

        public void OnOwnershipTransfered(PhotonView targetView, Player previousOwner)
        {
            if (targetView == photonView)
            {
                ApplyNetworkIdentity();
                ApplyOwnership();
            }
        }

        public void OnOwnershipRequest(PhotonView targetView, Player requestingPlayer) { }

        public void OnOwnershipTransferFailed(PhotonView targetView, Player senderOfFailedRequest) { }

        void ApplyNetworkIdentity()
        {
            if (_identityApplied || !photonView || photonView.Owner == null)
                return;

            int slot = RacingPhotonManager.GetPlayerSlot(photonView.Owner);
            if (slot < 0)
                return;

            var pos = GetComponent<Car_Position>();
            if (!pos)
                pos = GetComponentInChildren<Car_Position>();

            if (!pos)
                return;

            pos.RacerID = slot;
            pos.RacerName = string.IsNullOrEmpty(photonView.Owner.NickName)
                ? "Player " + photonView.Owner.ActorNumber
                : photonView.Owner.NickName;
            pos.displayPosition = false;

            var raceManager = FindObjectOfType<Race_Manager>();
            if (raceManager)
                raceManager.RegisterMultiplayerRacer(pos);

            _identityApplied = true;
        }

        void ApplyOwnership()
        {
            if (!photonView)
                return;

            var bridge = GetComponent<RCC_PlayerBridge>();
            var car = GetComponent<RCCP_CarController>();
            var input = GetComponentInChildren<RCCP_Input>();
            bool allowDrive = photonView.IsMine && s_canDrive;

            if (photonView.IsMine)
            {
                gameObject.tag = "Player";

                if (bridge)
                    bridge.PrepareForRaceControl(allowDrive);

                if (car)
                {
                    car.externalControl = false;
                    car.SetEngine(true);
                    car.SetCanControl(allowDrive);
                }

                if (input)
                {
                    input.overridePlayerInputs = false;
                    input.overrideExternalInputs = false;
                }
            }
            else
            {
                gameObject.tag = "Racer";

                if (bridge)
                    bridge.SetCanControl(false);

                if (car)
                {
                    car.externalControl = true;
                    car.SetCanControl(false);
                }

                if (input)
                {
                    input.overridePlayerInputs = true;
                    input.overrideExternalInputs = true;
                }

                var ai = GetComponent<Car_AI>();
                if (ai)
                    ai.enabled = false;

                ReassertLocalPlayerVehicle();
            }
        }

        static void ReassertLocalPlayerVehicle()
        {
            bool allowDrive = s_canDrive;
            var views = Object.FindObjectsOfType<PhotonView>();
            for (int i = 0; i < views.Length; i++)
            {
                if (!views[i].IsMine)
                    continue;

                var bridge = views[i].GetComponent<RCC_PlayerBridge>();
                if (bridge)
                    bridge.PrepareForRaceControl(allowDrive);

                var car = views[i].GetComponent<RCCP_CarController>();
                if (car)
                {
                    car.externalControl = false;
                    car.SetEngine(true);
                    car.SetCanControl(allowDrive);
                }

                break;
            }
        }

        public static void RefreshLocalPlayerForRace(bool canDrive)
        {
            s_canDrive = canDrive;
            var views = Object.FindObjectsOfType<PhotonView>();
            for (int i = 0; i < views.Length; i++)
            {
                if (!views[i].IsMine)
                    continue;

                var bridge = views[i].GetComponent<RCC_PlayerBridge>();
                if (bridge)
                {
                    bridge.PrepareForRaceControl(canDrive);
                    break;
                }
            }
        }
    }
}
#endif
