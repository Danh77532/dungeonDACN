using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] Health targetHealth;
    [SerializeField] Image fillImage;
    [SerializeField] TMP_Text hpText; // Khong bat buoc, de trong cung chay binh thuong

    VitalGauge gauge;
    internal bool IsPlayerBar => targetHealth && targetHealth.GetComponent<PlayerMovement>();
    void Awake()
    {
        if (IsPlayerBar)
        {
            gameObject.SetActive(false);
            return;
        }
        if (!fillImage || (gameObject.scene.path != "Assets/Scenes/Level_01_GOTY.unity" &&
            gameObject.scene.name != MainMenuManager.Tower)) return;
        if (TryGetComponent<Image>(out var background)) background.enabled = false;
        fillImage.enabled = false;
        var go = new GameObject("Khung sinh luc",typeof(RectTransform),typeof(CanvasRenderer));
        var rect = (RectTransform)go.transform;
        rect.SetParent(transform,false);
        rect.SetAsFirstSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        gauge = go.AddComponent<VitalGauge>();
        if (hpText)
        {
            hpText.color = Color.white;
            hpText.outlineWidth = .22f;
            hpText.outlineColor = new Color32(36,10,31,255);
            hpText.raycastTarget = false;
        }
    }

    void OnEnable()
    {
        if (targetHealth != null)
        {
            targetHealth.Changed += UpdateBar;
            if (gauge) UpdateBar(targetHealth.Current,targetHealth.Max);
        }
    }

    void Start()
    {
        if (targetHealth != null)
            UpdateBar(targetHealth.Current, targetHealth.Max);
    }

    void OnDisable()
    {
        if (targetHealth != null)
            targetHealth.Changed -= UpdateBar;
    }

    public void SetTarget(Health newTarget)
    {
        if (targetHealth != null)
            targetHealth.Changed -= UpdateBar;

        targetHealth = newTarget;

        if (targetHealth != null)
        {
            targetHealth.Changed += UpdateBar;
            UpdateBar(targetHealth.Current, targetHealth.Max);
        }
    }

    void UpdateBar(int current, int max)
    {
        if (gauge) gauge.SetLife(current,max,targetHealth && targetHealth.GetComponent<BossAI>());
        if (fillImage != null)
            fillImage.fillAmount = max > 0 ? (float)current / max : 0f;

        if (hpText != null)
            hpText.text = $"{current} / {max}";
    }
}
