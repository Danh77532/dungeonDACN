using System;
using TMPro;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Header("So luong hien tai")]
    [SerializeField] int keys;
    [SerializeField] int coins;

    [Header("UI hien thi (tuy chon)")]
    [SerializeField] TMP_Text keysText;
    [SerializeField] TMP_Text coinsText;

    public int Keys => keys;
    public int Coins => coins;

    public event Action<int, int> Changed;

    void Start() => RefreshUI();

    public void AddKey(int amount = 1)
    {
        if (amount <= 0) return;
        keys += amount;
        RefreshUI();
    }

    public bool UseKey(int amount = 1)
    {
        if (amount <= 0 || keys < amount) return false;
        keys -= amount;
        RefreshUI();
        return true;
    }

    public void AddCoins(int amount = 1)
    {
        if (amount <= 0) return;
        coins += amount;
        RefreshUI();
    }

    public bool SpendCoins(int amount)
    {
        if (amount <= 0 || coins < amount) return false;
        coins -= amount;
        RefreshUI();
        return true;
    }

    internal void RestoreWallet(int savedKeys, int savedCoins)
    {
        keys = Mathf.Max(0, savedKeys);
        coins = Mathf.Max(0, savedCoins);
        RefreshUI();
    }

    void RefreshUI()
    {
        if (keysText != null) keysText.text = $"Keys: {keys}";
        if (coinsText != null) coinsText.text = $"Coins: {coins}";
        Changed?.Invoke(keys, coins);
    }
}
