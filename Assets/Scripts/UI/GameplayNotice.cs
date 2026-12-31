using UnityEngine;
using UnityEngine.UI;
using DungeonDACN.Inventory;

namespace DungeonDACN.UI
{
    // Separate rows prevent a healing proc from replacing a pickup on the same frame.
    public sealed class GameplayNotice : MonoBehaviour
    {
        static GameplayNotice active;
        readonly Text[] rows = new Text[2];
        readonly float[] end = new float[2];

        internal static void Show(string text, bool heal = false)
        {
            if (!active || GridInventoryUI.Instance?.IsOpen == true || PauseMenuUI.BlocksGameplay || RestHall.Active) return;
            int i = heal ? 1 : 0;
            active.rows[i].text = text;
            active.end[i] = Time.unscaledTime + (heal ? 1.35f : 2f);
        }

        void Awake()
        {
            active = this;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280,720);
            scaler.matchWidthOrHeight = .5f;
            for (int i=0;i<2;i++)
            {
                var panel = new GameObject(i==0?"Pickup":"Healing",typeof(RectTransform),typeof(Image));
                panel.transform.SetParent(transform,false);
                var bg = panel.GetComponent<Image>();
                bg.color = new Color32(22,15,36,218);
                bg.raycastTarget = false;
                var box = bg.rectTransform;
                box.anchorMin = box.anchorMax = new Vector2(.5f,.21f);
                box.sizeDelta = new Vector2(i==0?284:112,25);
                var label = new GameObject("Message",typeof(RectTransform),typeof(Text)).GetComponent<Text>();
                label.transform.SetParent(box,false);
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                label.raycastTarget = false;
                label.alignment = TextAnchor.MiddleCenter;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = 14;
                label.color = i==0 ? new Color32(255,219,148,255) : new Color32(130,255,190,255);
                label.rectTransform.sizeDelta = box.sizeDelta - new Vector2(10,0);
                rows[i]=label;
                panel.SetActive(false);
            }
        }

        void LateUpdate()
        {
            bool hide = GridInventoryUI.BlocksInput || PauseMenuUI.BlocksGameplay || RestHall.Active;
            float y=0;
            for (int i=0;i<2;i++)
            {
                if(hide) end[i]=0;
                var panel = (RectTransform)rows[i].transform.parent;
                bool visible = Time.unscaledTime < end[i];
                if(panel.gameObject.activeSelf!=visible) panel.gameObject.SetActive(visible);
                if(!visible) continue;
                panel.anchoredPosition = new Vector2(0,y);
                y+=29;
            }
        }
    }
}
