using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class GraduationCertificateUI : MonoBehaviour
{
    [Header("Chung chi tot nghiep")]
    [SerializeField] string studentName = "Phu thuy tap su";
    [SerializeField] TMP_Text studentText;
    [SerializeField] TMP_Text timeText;
    [SerializeField] TMP_Text killsText;
    [SerializeField] TMP_Text rankText;
    [SerializeField] TMP_Text hitsText;

    [Header("Dieu kien xep hang theo giay va so lan trung don")]
    [SerializeField, Min(1)] float rankSSeconds = 180f;
    [SerializeField, Min(0)] int rankSHits = 3;
    [SerializeField, Min(1)] float rankASeconds = 300f;
    [SerializeField, Min(0)] int rankAHits = 8;

    [Header("Nut dieu huong")]
    [SerializeField] Button playAgainButton;
    [SerializeField] Button backToMenuButton;

    bool leaving;

    void OnEnable()
    {
        if (playAgainButton) playAgainButton.onClick.AddListener(PlayAgain);
        if (backToMenuButton) backToMenuButton.onClick.AddListener(BackToMenu);
    }

    void OnDisable()
    {
        if (playAgainButton) playAgainButton.onClick.RemoveListener(PlayAgain);
        if (backToMenuButton) backToMenuButton.onClick.RemoveListener(BackToMenu);
    }

    public void Hide() => gameObject.SetActive(false);

    internal string Rank(float seconds, int hits)
    {
        if (seconds <= rankSSeconds && hits <= rankSHits) return "S";
        return seconds <= rankASeconds && hits <= rankAHits ? "A" : "B";
    }

    public void Show(float seconds, int kills, int hits)
    {
        leaving = false;
        foreach (var label in new[] { studentText, timeText, killsText, rankText, hitsText })
            DungeonDACN.UI.MainMenuUI.ApplyMenuFont(label);
        int duration = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (studentText) studentText.text = studentName;
        if (timeText) timeText.text = $"Thời gian   <b>{duration / 60:00}:{duration % 60:00}</b>";
        if (killsText) killsText.text = $"Linh thú đã hạ   <b>{kills}</b>";
        if (hitsText) hitsText.text = $"Trúng đòn   <b>{hits} lần</b>";
        if (rankText) rankText.text = Rank(seconds, hits);
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void PlayAgain()
    {
        if (leaving) return;
        leaving = true;
        Time.timeScale = 1f;
        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net && net.IsOnline) net.Disconnect();
        if (GameManager.Instance) GameManager.Instance.RestartLevelFromNetwork();
        else MainMenuManager.Load(SceneManager.GetActiveScene().name);
    }

    public void BackToMenu()
    {
        if (leaving) return;
        Time.timeScale = 1f;
        leaving = Application.CanStreamedLevelBeLoaded(MainMenuManager.Campaign);
        MainMenuManager.ReturnToMenu();
    }
}
