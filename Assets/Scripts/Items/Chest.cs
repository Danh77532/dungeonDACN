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

        if (IsInteractPressed())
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

        if (GameFeelManager.Instance != null)
            GameFeelManager.Instance.DoCameraShake(0.14f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (_isOpen || !IsPlayer(other)) return;
        _playerInRange = true;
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
        if (other == null) return false;
        return playerLayer.value == 0 || (playerLayer.value & (1 << other.gameObject.layer)) != 0;
    }

    static bool IsInteractPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.E);
#endif
    }
}
