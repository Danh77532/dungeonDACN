using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Persistent game settings (audio volumes and keyboard bindings) stored in PlayerPrefs.
/// </summary>
public static class GameSettings
{
    public const string MoveLeft = "MoveLeft";
    public const string MoveRight = "MoveRight";
    public const string Jump = "Jump";
    public const string Attack = "Attack";
    public const string Dash = "Dash";
    public const string Interact = "Interact";
    public const string Inventory = "Inventory";
    public const string Potion = "Potion";

    const string PrefMasterVolume = "Dungeon_MasterVolume";
    const string PrefMusicVolume = "Dungeon_MusicVolume";
    const string PrefKeyPrefix = "Dungeon_Key_";

    public static event Action SettingsChanged;

    static bool _initialized;

    public static readonly string[] ActionIds =
    {
        MoveLeft, MoveRight, Jump, Attack, Dash, Interact, Inventory, Potion
    };

    public static void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        ApplyAudio();
    }

    public static float MasterVolume
    {
        get
        {
            EnsureInitialized();
            return Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 1f));
        }
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMasterVolume, v);
            PlayerPrefs.Save();
            AudioListener.volume = v;
            SettingsChanged?.Invoke();
        }
    }

    public static float MusicVolume
    {
        get
        {
            EnsureInitialized();
            return Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolume, 0.6f));
        }
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(PrefMusicVolume, v);
            PlayerPrefs.Save();
            if (BackgroundMusicManager.Instance != null)
                BackgroundMusicManager.Instance.SetVolume(v);
            SettingsChanged?.Invoke();
        }
    }

    public static void ApplyAudio()
    {
        AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMasterVolume, 1f));
        if (BackgroundMusicManager.Instance != null)
            BackgroundMusicManager.Instance.SetVolume(Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMusicVolume, 0.6f)));
    }

    public static Key GetDefaultKey(string actionId) => actionId switch
    {
        MoveLeft => Key.A,
        MoveRight => Key.D,
        Jump => Key.Space,
        Attack => Key.J,
        Dash => Key.K,
        Interact => Key.E,
        Inventory => Key.I,
        Potion => Key.H,
        _ => Key.None
    };

    public static string GetActionLabel(string actionId) => actionId switch
    {
        MoveLeft => "Di chuyển trái",
        MoveRight => "Di chuyển phải",
        Jump => "Nhảy",
        Attack => "Tấn công",
        Dash => "Lướt (Dash)",
        Interact => "Tương tác / Nhặt đồ",
        Inventory => "Mở túi đồ",
        Potion => "Uống bình máu",
        _ => actionId
    };

    public static Key GetKey(string actionId)
    {
        string raw = PlayerPrefs.GetString(PrefKeyPrefix + actionId, string.Empty);
        if (!string.IsNullOrEmpty(raw) && Enum.TryParse(raw, out Key parsed) && parsed != Key.None)
            return parsed;
        return GetDefaultKey(actionId);
    }

    public static void SetKey(string actionId, Key key)
    {
        if (key == Key.None) return;
        PlayerPrefs.SetString(PrefKeyPrefix + actionId, key.ToString());
        PlayerPrefs.Save();
        SettingsChanged?.Invoke();
    }

    public static bool WasPressedThisFrame(string actionId)
    {
        var kb = Keyboard.current;
        if (kb == null) return false;
        var key = GetKey(actionId);
        return key != Key.None && kb[key].wasPressedThisFrame;
    }

    public static string GetBindingPath(string actionId)
    {
        var key = GetKey(actionId);
        var kb = Keyboard.current;
        if (kb != null && key != Key.None)
            return $"<Keyboard>/{kb[key].name}";
        return "<Keyboard>/" + key.ToString().ToLowerInvariant();
    }

    public static string GetKeyDisplayName(Key key) => key switch
    {
        Key.LeftShift => "Left Shift",
        Key.RightShift => "Right Shift",
        Key.LeftCtrl => "Left Ctrl",
        Key.RightCtrl => "Right Ctrl",
        Key.LeftAlt => "Left Alt",
        Key.RightAlt => "Right Alt",
        Key.LeftArrow => "←",
        Key.RightArrow => "→",
        Key.UpArrow => "↑",
        Key.DownArrow => "↓",
        Key.Space => "Space",
        _ => key.ToString()
    };

    public static void ResetDefaults()
    {
        PlayerPrefs.SetFloat(PrefMasterVolume, 1f);
        PlayerPrefs.SetFloat(PrefMusicVolume, 0.6f);
        foreach (var id in ActionIds)
            PlayerPrefs.DeleteKey(PrefKeyPrefix + id);
        PlayerPrefs.Save();
        ApplyAudio();
        SettingsChanged?.Invoke();
    }
}
