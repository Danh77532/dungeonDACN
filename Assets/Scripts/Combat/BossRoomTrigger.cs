using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossRoomTrigger : MonoBehaviour
{
    [Header("Tham chieu")]
    [SerializeField] GameObject bossDoor;
    [SerializeField] LayerMask playerLayer;

    bool _locked;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    void Start()
    {
        // Mo cua luc moi vao man de Player di qua cong
        if (bossDoor != null && !_locked)
            bossDoor.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_locked || other == null) return;
        if ((playerLayer.value & (1 << other.gameObject.layer)) == 0) return;

        LockDoor();
    }

    public void LockDoor()
    {
        _locked = true;
        if (bossDoor != null)
            bossDoor.SetActive(true);
    }

    // Noi vao su kien onBossDied cua BossAI de mo lai cua khi ha Boss
    public void UnlockDoor()
    {
        if (bossDoor != null)
            bossDoor.SetActive(false);
    }
}
