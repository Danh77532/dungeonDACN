using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class BossRoomTrigger : MonoBehaviour
{
    [Header("Tham chieu phong Boss")]
    [SerializeField] GameObject bossDoor;
    [SerializeField] GameObject bossObject;
    [SerializeField] LayerMask playerLayer;

    bool _triggered;

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Start()
    {
        if (bossDoor != null && !_triggered)
            bossDoor.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_triggered || other == null) return;
        if (playerLayer.value != 0 && (playerLayer.value & (1 << other.gameObject.layer)) == 0)
            return;

        LockRoom();
    }

    public void LockRoom()
    {
        _triggered = true;
        if (bossDoor != null)
            bossDoor.SetActive(true);
        if (bossObject != null && !bossObject.activeSelf)
            bossObject.SetActive(true);
    }

    // Noi vao su kien onBossDied tren Inspector cua BossAI
    public void UnlockRoom()
    {
        if (bossDoor != null)
            bossDoor.SetActive(false);
    }

    public void UnlockDoor() => UnlockRoom();
}
