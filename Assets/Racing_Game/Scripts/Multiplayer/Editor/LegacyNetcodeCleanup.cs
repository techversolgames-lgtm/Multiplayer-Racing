#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ALIyerEdon.Multiplayer.Editor
{
    public static class LegacyNetcodeCleanup
    {
        static readonly string[] DefaultCarPrefabGuids =
        {
            "c5d51d4b4a00ff3418e88313ca8a09a4", // M3_E46 Photon Resources
            "2b2e4a575ee782a48a1362dcc5ab2ad9", // M3_E36 Photon Resources
            "8cc00b10afd8d7848942e7d69eca351d", // M3_E46 Demo Content
            "1341fc3feda15b748937f0cef497981c", // M3_E36 Demo Content
        };

        static readonly string[] LegacyComponentTypeNames =
        {
            "Unity.Netcode.NetworkObject",
            "Unity.Netcode.Components.NetworkTransform",
            "ALIyerEdon.Multiplayer.NetworkCarDriver",
        };

        [MenuItem("Racing/Remove Legacy Netcode From Cars")]
        public static void CleanupFromMenu()
        {
            int updated = 0;
            for (int i = 0; i < DefaultCarPrefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(DefaultCarPrefabGuids[i]);
                if (string.IsNullOrEmpty(path))
                    continue;

                if (CleanupPrefab(path))
                    updated++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Legacy Netcode cleanup complete. Updated " + updated + " prefab(s).");
        }

        public static bool CleanupPrefab(string path)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            if (root == null)
                return false;

            try
            {
                bool changed = RemoveLegacyComponents(root);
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

        public static bool RemoveLegacyComponents(GameObject root)
        {
            bool changed = false;
            var components = root.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                Component component = components[i];
                if (component == null)
                    continue;

                string fullName = component.GetType().FullName;
                for (int j = 0; j < LegacyComponentTypeNames.Length; j++)
                {
                    if (fullName == LegacyComponentTypeNames[j])
                    {
                        UnityEngine.Object.DestroyImmediate(component);
                        changed = true;
                        break;
                    }
                }
            }

            return changed;
        }
    }
}
#endif
