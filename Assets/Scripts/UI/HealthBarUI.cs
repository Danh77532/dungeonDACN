using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class HealthBarUI : MonoBehaviour
{
    [SerializeField] Health targetHealth;
    [SerializeField] Image fillImage;
    [SerializeField] TMP_Text hpText; // Khong bat buoc, de trong cung chay binh thuong

    void OnEnable()
    {
        if (targetHealth != null)
            targetHealth.Changed += UpdateBar;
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
        if (fillImage != null)
            fillImage.fillAmount = max > 0 ? (float)current / max : 0f;

        if (hpText != null)
            hpText.text = $"{current} / {max}";
    }
}
