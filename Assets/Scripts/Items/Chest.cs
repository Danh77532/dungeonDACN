using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Collider2D))]
public class Chest : MonoBehaviour, IDamageable
{
    [Header("Hien thi Ruong")]
    [SerializeField] SpriteRenderer spriteRenderer;
    [SerializeField] Sprite openedSprite;
    [SerializeField] Color openedTint = new Color(0.65f, 0.65f, 0.65f, 1f);
    [SerializeField] GameObject promptUI;

    [Header("Tuong tac")]
    [SerializeField] bool allowMeleeOpen = true;
    [SerializeField] LayerMask playerLayer;

    LootDrop _lootDrop;
    bool _playerInRange;
    bool _isOpen;
    Health cursedHero;

    internal void Curse(Health hero)
    {
        cursedHero=hero;
        if(spriteRenderer) spriteRenderer.color=new Color(.84f,.28f,1);
        allowMeleeOpen=false;
    }

    void Reset()
    {
        var col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;

        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) playerLayer = 1 << pLayer;
    }

    void Awake()
    {
        _lootDrop = GetComponent<LootDrop>();
        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        if (promptUI != null)
            promptUI.SetActive(false);

        if (playerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) playerLayer = 1 << pLayer;
        }
    }

    void Update()
    {
        if (_isOpen || !_playerInRange) return;

        if (PlayerInputReader.TryInteract())
            OpenChest();
    }

    public void TakeDamage(DamageInfo info)
    {
        if (!allowMeleeOpen || _isOpen) return;
        OpenChest();
    }

    public void OpenChest()
    {
        if (_isOpen) return;
        _isOpen = true;

        if (promptUI != null)
            promptUI.SetActive(false);

        if (spriteRenderer != null)
        {
            if (openedSprite != null)
                spriteRenderer.sprite = openedSprite;
            else
                spriteRenderer.color = openedTint;
        }

        if (_lootDrop != null)
            _lootDrop.DropLoot();
        if(cursedHero)
        {
            int loss=Mathf.Min(cursedHero.Current-1,Mathf.CeilToInt(cursedHero.Max*.1f));
            if(loss>0) cursedHero.TakeDamage(new DamageInfo{Source=gameObject,Amount=loss});
            DungeonDACN.Inventory.BagItemDrop.Spawn(DungeonDACN.Inventory.BagItemCatalog.GetRandom(),
                transform.position+Vector3.up*.4f);
        }

        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.DoCameraShake(0.14f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_isOpen || !IsPlayer(other)) return;
        _playerInRange = true;
        if(cursedHero) DungeonDACN.UI.GameplayNotice.Show("Rương nguyền · Mất 10% HP tối đa, thêm 1 món");
        if (promptUI != null) promptUI.SetActive(true);
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other)) return;
        _playerInRange = false;
        if (promptUI != null) promptUI.SetActive(false);
    }

    bool IsPlayer(Collider2D other)
    {
        if (other == null || other.GetComponentInParent<DungeonDACN.Networking.RemotePlayerAvatar>()) return false;
        return playerLayer.value == 0 || (playerLayer.value & (1 << other.gameObject.layer)) != 0;
    }

}
