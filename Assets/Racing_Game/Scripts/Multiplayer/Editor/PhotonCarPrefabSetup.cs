#if UNITY_EDITOR && PHOTON_UNITY_NETWORKING
using System.Collections.Generic;
using UnityEditor;
using Photon.Pun;
using UnityEngine;

namespace ALIyerEdon.Multiplayer.Editor
{
    public static class PhotonCarPrefabSetup
    {
        static readonly string[] DefaultCarPrefabGuids =
        {
            "c5d51d4b4a00ff3418e88313ca8a09a4", // M3_E46 (Photon Resources)
            "2b2e4a575ee782a48a1362dcc5ab2ad9", // M3_E36 (Photon Resources)
        };

        [MenuItem("Racing/Setup Photon Car Prefabs")]
        public static void SetupFromMenu()
        {
            SetupPrefabs(DefaultCarPrefabGuids, true);
        }

        static void SetupPrefabs(string[] guids, bool logResult)
        {
            int updated = 0;
            for (int i = 0; i < guids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (string.IsNullOrEmpty(path))
                    continue;

                if (SetupPrefab(path))
                    updated++;
            }

            AssetDatabase.SaveAssets();
            if (logResult)
                Debug.Log("Photon car prefab setup complete. Updated " + updated + " prefab(s).");
        }

        static bool SetupPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
                return false;

            try
            {
                bool changed = LegacyNetcodeCleanup.RemoveLegacyComponents(root);

                if (root.tag == "Player")
                {
                    root.tag = "Untagged";
                    changed = true;
                }

                var photonView = root.GetComponent<PhotonView>();
                if (!photonView)
                {
                    photonView = root.AddComponent<PhotonView>();
                    changed = true;
                }

                photonView.OwnershipTransfer = OwnershipOption.Takeover;
                photonView.Synchronization = ViewSynchronization.Unreliable;

                if (!root.GetComponent<PhotonCarDriver>())
                {
                    root.AddComponent<PhotonCarDriver>();
                    changed = true;
                }

                var observed = new List<Component>();

#if RCCP_PHOTON
                var photonSync = root.GetComponent<RCCP_PhotonSync>();
                if (!photonSync)
                {
                    photonSync = root.AddComponent<RCCP_PhotonSync>();
                    changed = true;
                }

                if (photonSync)
                    observed.Add(photonSync);
#else
                var rbView = root.GetComponent<PhotonRigidbodyView>();
                if (!rbView)
                {
                    rbView = root.AddComponent<PhotonRigidbodyView>();
                    changed = true;
                }

                if (rbView)
                    observed.Add(rbView);
#endif

                if (!ListsEqual(photonView.ObservedComponents, observed))
                {
                    photonView.ObservedComponents = observed;
                    changed = true;
                }

                if (!changed)
                    return false;

                PrefabUtility.SaveAsPrefabAsset(root, path);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static bool ListsEqual(List<Component> a, List<Component> b)
        {
            if (a == null && b == null)
                return true;
            if (a == null || b == null || a.Count != b.Count)
                return false;

            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i])
                    return false;
            }

            return true;
        }
    }
}
#endif
