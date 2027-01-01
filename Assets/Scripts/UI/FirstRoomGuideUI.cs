using UnityEngine;
using UnityEngine.SceneManagement;

namespace DungeonDACN.UI
{
    /// <summary>
    /// Compact control hint banner displayed only in FirstRoom.
    /// </summary>
    public class FirstRoomGuideUI : MonoBehaviour
    {
        public static FirstRoomGuideUI Instance { get; private set; }
        GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("FirstRoomGuideUI");
            go.AddComponent<FirstRoomGuideUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void OnGUI()
        {
            // Guide strip disabled per user request.
        }
    }
}
