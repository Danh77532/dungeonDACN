using DungeonDACN.Inventory;
using DungeonDACN.UI;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerPotions : MonoBehaviour
{
    public const int Capacity = 3;
    public int Spent { get; private set; }
    public int Remaining => Capacity - Spent;
    public float HealPercent => Mathf.Clamp(30f +
        (GridInventoryManager.Instance ? GridInventoryManager.Instance.Stats.PotionHealPercent : 0f), 0f, 100f);

    Health health;
    PlayerMovement motor;

    void Awake()
    {
        health = GetComponent<Health>();
        motor = GetComponent<PlayerMovement>();
    }

    void Update()
    {
        if (DungeonDACN.Inventory.PlayerSkillSystem.Instance?.UsingManaFlask == true) return;
        if (GameSettings.WasPressedThisFrame(GameSettings.Potion)) TryDrink();
    }

    public bool TryDrink()
    {
        if (!health || !motor || !motor.isActiveAndEnabled || Remaining == 0 ||
            health.Current <= 0 || health.Current >= health.Max || Time.timeScale <= 0 ||
            PauseMenuUI.BlocksGameplay || GridInventoryUI.BlocksInput) return false;

        int amount = Mathf.RoundToInt(health.Max * HealPercent / 100f);
        if (amount <= 0) return false;
        Spent++;
        health.Heal(amount);
        return true;
    }

    internal void Restore(int spent) => Spent = Mathf.Clamp(spent, 0, Capacity);

    internal static void Refill(Health hero)
    {
        if (hero && hero.Current > 0 && hero.TryGetComponent(out PlayerPotions potions))
            potions.Restore(0);
    }
}
