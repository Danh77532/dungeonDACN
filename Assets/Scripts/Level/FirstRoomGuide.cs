using TMPro;
using UnityEngine;

public sealed class FirstRoomGuide : MonoBehaviour
{
    public TMP_Text[] signs;

    void OnEnable()
    {
        GameSettings.SettingsChanged += Refresh;
        Refresh();
    }

    void OnDisable() => GameSettings.SettingsChanged -= Refresh;

    void Refresh()
    {
        string Key(string id) => GameSettings.GetKeyDisplayName(GameSettings.GetKey(id));
        signs[0].text = $"[{Key(GameSettings.MoveLeft)}]   [{Key(GameSettings.MoveRight)}]    Di chuyển";
        signs[1].text = $"[{Key(GameSettings.Jump)}]    Nhảy";
        signs[2].text = $"[{Key(GameSettings.Dash)}]    Lướt";
        signs[3].text = $"[{Key(GameSettings.Interact)}]    Vào cổng  →";
    }
}
