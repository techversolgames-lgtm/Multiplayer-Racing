using ALIyerEdon;
using UnityEngine;
using UnityEngine.UI;

namespace ALIyerEdon.Multiplayer
{
    public class GarageOnlineButton : MonoBehaviour
    {
        [Tooltip("If false, use your own UI Button and call PlayOnline() from On Click().")]
        [SerializeField] bool createRuntimeButton = false;

        void Start()
        {
            if (createRuntimeButton)
                CreateRuntimeButton();
        }

        /// <summary>
        /// Wire this to your Button → On Click() in the Inspector.
        /// Opens track selection, then pick car and press Select Car to open the Lobby.
        /// </summary>
        public void PlayOnline()
        {
            MultiplayerSession.UseMultiplayer = true;

            var mainUtility = FindObjectOfType<MainUtility>();
            if (mainUtility)
                mainUtility.OpenSelectLevelPanel();
            else
                Debug.LogWarning("GarageOnlineButton: MainUtility not found — cannot open Select_Level panel.");
        }

        void CreateRuntimeButton()
        {
            var canvas = FindObjectOfType<Canvas>();
            if (!canvas)
                return;

            var btnGo = new GameObject("OnlineRaceButton");
            btnGo.transform.SetParent(canvas.transform, false);

            var rt = btnGo.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-20f, -20f);
            rt.sizeDelta = new Vector2(200f, 44f);

            var img = btnGo.AddComponent<Image>();
            img.color = new Color(0.1f, 0.55f, 0.2f, 0.95f);

            var btn = btnGo.AddComponent<Button>();
            btn.onClick.AddListener(PlayOnline);

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(btnGo.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = "Play Online";
            text.fontSize = 18;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
        }
    }
}
