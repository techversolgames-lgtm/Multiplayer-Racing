#if PHOTON_UNITY_NETWORKING
using System.Collections.Generic;
using Photon.Pun;
#if !RCCP_PHOTON
using Photon.Pun.UtilityScripts;
#endif
using UnityEngine;

namespace ALIyerEdon.Multiplayer
{
    /// <summary>
    /// Lets Photon instantiate car prefabs that live outside Resources (Race_Manager arrays).
    /// </summary>
    public class RacingPhotonPrefabPool : IPunPrefabPool
    {
        readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();

        public void Register(GameObject prefab)
        {
            if (prefab == null)
                return;

            _prefabs[prefab.name] = prefab;
        }

        public void Clear()
        {
            _prefabs.Clear();
        }

        public GameObject Instantiate(string prefabId, Vector3 position, Quaternion rotation)
        {
            if (!_prefabs.TryGetValue(prefabId, out GameObject prefab))
                prefab = Resources.Load<GameObject>(prefabId);

            if (prefab == null)
            {
                Debug.LogError("Photon prefab not registered: " + prefabId);
                return null;
            }

            GameObject instance = Object.Instantiate(prefab, position, rotation);
            instance.SetActive(false);
            EnsureNetworkComponents(instance);
            return instance;
        }

        public void Destroy(GameObject gameObject)
        {
            Object.Destroy(gameObject);
        }

        public static void EnsureNetworkComponents(GameObject go)
        {
            if (!go)
                return;

            go.tag = "Untagged";

            var photonView = go.GetComponent<PhotonView>();
            if (!photonView)
            {
                photonView = go.AddComponent<PhotonView>();
                photonView.OwnershipTransfer = OwnershipOption.Takeover;
                photonView.Synchronization = ViewSynchronization.Unreliable;
            }

            if (!go.GetComponent<PhotonCarDriver>())
                go.AddComponent<PhotonCarDriver>();

            if (photonView.ObservedComponents == null || photonView.ObservedComponents.Count == 0)
            {
                var observed = new List<Component>();

#if RCCP_PHOTON
                var photonSync = go.GetComponent<RCCP_PhotonSync>();
                if (!photonSync)
                    photonSync = go.AddComponent<RCCP_PhotonSync>();
                if (photonSync)
                    observed.Add(photonSync);
#else
                var rbView = go.GetComponent<PhotonRigidbodyView>();
                if (!rbView)
                    rbView = go.AddComponent<PhotonRigidbodyView>();
                if (rbView)
                    observed.Add(rbView);
#endif

                photonView.ObservedComponents = observed;
            }
        }
    }
}
#endif
