using TMPro;
using UnityEngine;

public class FloatingDamageText : MonoBehaviour
{
    [Header("So sat thuong")]
    [SerializeField] TMP_Text label;
    [SerializeField] Color normalColor = Color.white;
    [SerializeField] Color strongColor = new Color(1f, 0.68f, 0.12f);
    [SerializeField, Min(0.01f)] float duration = 0.75f;
    [SerializeField] float rise = 1.1f;

    Vector3 _origin;
    Color _color;
    float _elapsed;

    public void Show(int amount, bool strong)
    {
        if (label == null) label = GetComponentInChildren<TMP_Text>(true);
        if (label == null)
        {
            Destroy(gameObject);
            return;
        }

        _origin = transform.position;
        _elapsed = 0f;
        _color = strong ? strongColor : normalColor;
        label.color = _color;
        label.text = amount.ToString();
    }

    void Update()
    {
        _elapsed += Time.deltaTime;
        if (label == null || _elapsed >= duration)
        {
            Destroy(gameObject);
            return;
        }

        float t = _elapsed / duration;
        transform.position = _origin + Vector3.up * (rise * t * (2f - t));
        label.alpha = _color.a * (1f - Mathf.SmoothStep(0f, 1f, t));
    }
}
