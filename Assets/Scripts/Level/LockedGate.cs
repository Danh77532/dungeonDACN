using System.Collections;
using TMPro;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class LockedGate : MonoBehaviour
{
    [Header("Yeu cau chia khoa")]
    [SerializeField] int requiredKeys = 1;
    [SerializeField] LayerMask playerLayer;

    [Header("Thong bao tuy chon")]
    [SerializeField] TMP_Text statusText;
    [SerializeField] string lockedMessage = "Can Chia Khoa!";
    [SerializeField] float messageDuration = 1.5f;

    Coroutine _msgRoutine;
    bool _unlocked;

    void Reset()
    {
        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Awake()
    {
        if (statusText != null)
            statusText.gameObject.SetActive(false);

        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }
    }

    void OnCollisionEnter2D(Collision2D other) => TryUnlock(other.collider);
    void OnTriggerEnter2D(Collider2D other) => TryUnlock(other);

    void TryUnlock(Collider2D other)
    {
        if (_unlocked || other == null) return;
        if (playerLayer.value != 0 && (playerLayer.value & (1 << other.gameObject.layer)) == 0)
            return;

        var inv = other.GetComponentInParent<PlayerInventory>();
        if (inv != null && inv.UseKey(requiredKeys))
        {
            _unlocked = true;
            if (statusText != null)
                statusText.gameObject.SetActive(false);

            if (GameFeelManager.Instance != null)
                GameFeelManager.Instance.DoCameraShake(0.16f);

            gameObject.SetActive(false);
        }
        else if (statusText != null)
        {
            if (_msgRoutine != null) StopCoroutine(_msgRoutine);
            _msgRoutine = StartCoroutine(ShowMessageRoutine());
        }
    }

    IEnumerator ShowMessageRoutine()
    {
        statusText.text = lockedMessage;
        statusText.gameObject.SetActive(true);
        yield return new WaitForSeconds(messageDuration);
        statusText.gameObject.SetActive(false);
        _msgRoutine = null;
    }
}
