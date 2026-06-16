using UnityEngine;

namespace ALIyerEdon.Multiplayer
{
    public class LobbyBootstrap : MonoBehaviour
    {
        void Awake()
        {
            if (FindObjectOfType<LobbyUI>() == null)
            {
                var go = new GameObject("LobbyUI");
                go.AddComponent<LobbyUI>();
            }
        }
    }
}
