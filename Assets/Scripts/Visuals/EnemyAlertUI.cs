using TMPro;
using UnityEngine;

public class EnemyAlertUI : MonoBehaviour
{
    [Header("Hien thi dau ! va ? tren dau quai")]
    [SerializeField] TMP_Text alertText;
    [SerializeField] Vector3 headOffset = new Vector3(0f, 1.45f, 0f);
    [SerializeField] float showDuration = 0.8f;
    [SerializeField] Color alertColor = new Color(1f, 0.25f, 0.15f, 1f);
    [SerializeField] Color questionColor = new Color(1f, 0.88f, 0.25f, 1f);

    EnemyAI _meleeAI;
    RangedEnemyAI _rangedAI;
    EnemyState _lastState = EnemyState.Patrol;
    Transform _labelTransform;
    Vector3 _baseLabelScale = new Vector3(0.08f, 0.08f, 1f);
    float _hideTimer;
    float _popTimer;

    void Awake()
    {
        _meleeAI = GetComponent<EnemyAI>();
        _rangedAI = GetComponent<RangedEnemyAI>();

        if (alertText == null)
            CreateDefaultWorldText();
        else
        {
            _labelTransform = alertText.transform;
            _baseLabelScale = _labelTransform.localScale;
        }

        if (alertText != null)
            alertText.gameObject.SetActive(false);

        _lastState = ReadCurrentState();
    }

    void CreateDefaultWorldText()
    {
        var existing = transform.Find("AlertIcon_TMP");
        GameObject go = existing != null ? existing.gameObject : new GameObject("AlertIcon_TMP");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = headOffset;
        go.transform.localScale = _baseLabelScale;

        var tmp = go.GetComponent<TextMeshPro>();
        if (tmp == null) tmp = go.AddComponent<TextMeshPro>();
        tmp.text = "!";
        tmp.fontSize = 52f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = alertColor;
        tmp.sortingOrder = 15;

        var rt = go.GetComponent<RectTransform>();
        if (rt != null) rt.sizeDelta = new Vector2(12f, 12f);

        alertText = tmp;
        _labelTransform = go.transform;
    }

    void LateUpdate()
    {
        EnemyState current = ReadCurrentState();

        if (current == EnemyState.Dead)
        {
            if (alertText != null && alertText.gameObject.activeSelf)
                alertText.gameObject.SetActive(false);
            return;
        }

        // Phat hien Player: Patrol -> Chase / Attack => hien "!"
        if (_lastState == EnemyState.Patrol && (current == EnemyState.Chase || current == EnemyState.Attack))
        {
            ShowSymbol("!", alertColor);
        }
        // Mat dau Player: Chase / Attack -> Patrol => hien "?"
        else if ((_lastState == EnemyState.Chase || _lastState == EnemyState.Attack) && current == EnemyState.Patrol)
        {
            ShowSymbol("?", questionColor);
        }

        _lastState = current;

        if (alertText == null || !alertText.gameObject.activeSelf) return;

        _hideTimer -= Time.deltaTime;
        if (_hideTimer <= 0f)
        {
            alertText.gameObject.SetActive(false);
            return;
        }

        // Hieu ung nay nhe + chong lat nguoc chu khi quai quay trai (localScale.x < 0)
        _popTimer += Time.deltaTime * 10f;
        float pop = 1f + Mathf.Max(0f, 0.35f * Mathf.Sin(Mathf.Min(Mathf.PI, _popTimer)));
        float parentSignX = transform.lossyScale.x < 0f ? -1f : 1f;

        if (_labelTransform != null)
        {
            _labelTransform.localPosition = headOffset;
            _labelTransform.localScale = new Vector3(
                Mathf.Abs(_baseLabelScale.x) * pop * parentSignX,
                Mathf.Abs(_baseLabelScale.y) * pop,
                1f);
        }
    }

    public void ShowSymbol(string symbol, Color color)
    {
        if (alertText == null) return;
        alertText.text = symbol;
        alertText.color = color;
        alertText.gameObject.SetActive(true);
        _hideTimer = showDuration;
        _popTimer = 0f;
    }

    EnemyState ReadCurrentState()
    {
        if (_meleeAI != null) return _meleeAI.CurrentState;
        if (_rangedAI != null) return _rangedAI.CurrentState;
        return EnemyState.Patrol;
    }
}
