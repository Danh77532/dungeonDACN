using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class ShortcutLever : MonoBehaviour, IDamageable
{
    [Header("Cong sat duong tat")]
    public GameObject gate;
    public Transform handle;
    readonly HashSet<Collider2D> contacts = new();
    PlayerInputReader input;
    bool opened;

    void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (opened || other == null) return;
        var reader = other.GetComponentInParent<PlayerInputReader>();
        if (reader == null || (input != null && input != reader)) return;
        contacts.Add(other);
        if (input != null) return;
        input = reader;
        input.InteractPressed += Open;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (contacts.Remove(other) && contacts.Count == 0) Unbind();
    }

    void OnDisable() => Unbind();

    void Unbind()
    {
        if (input != null) input.InteractPressed -= Open;
        input = null;
        contacts.Clear();
    }

    public void TakeDamage(DamageInfo info)
    {
        if (info.Amount > 0 && info.Source != null &&
            info.Source.GetComponentInParent<PlayerInputReader>() != null) Open();
    }

    void Open()
    {
        if (!isActiveAndEnabled || opened || gate == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPausedOrEnded) return;
        opened = true;
        Unbind();
        gate.SetActive(false);
        if (handle != null) handle.Rotate(0f, 0f, -60f);
        if (GameFeelManager.Instance != null) GameFeelManager.Instance.DoCameraShake(0.16f);
    }
}
