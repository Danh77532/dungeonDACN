using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using DungeonDACN.UI;

// Dung chung dieu kien tuong tac, tranh mot lan bam E mo hai tram.
public abstract class HubStation : MonoBehaviour
{
    [Header("Bang ten va huong dan")]
    public TMP_Text title;
    public TMP_Text prompt;
    public TMP_Text subtitle;
    protected Health Hero { get; private set; }
    protected static string Key => "[" + GameSettings.GetKeyDisplayName(GameSettings.GetKey(GameSettings.Interact)) + "]";
    protected abstract string Hint { get; }
    protected abstract void Use();

    protected virtual void Start()
    {
        MainMenuUI.ApplyMenuFont(title);
        MainMenuUI.ApplyMenuFont(prompt);
        MainMenuUI.ApplyMenuFont(subtitle);
        if (prompt) prompt.gameObject.SetActive(false);
    }

    void OnTriggerEnter2D(Collider2D other) => OnTriggerStay2D(other);

    void OnTriggerStay2D(Collider2D other)
    {
        if (Hero || !other || other.isTrigger) return;
        var motor = other.GetComponentInParent<PlayerMovement>();
        if (motor && !motor.GetComponentInParent<DungeonDACN.Networking.RemotePlayerAvatar>() &&
            motor.TryGetComponent(out Health hp)) Hero = hp;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (Hero && other && !other.isTrigger && other.GetComponentInParent<Health>() == Hero)
            ClearHero();
    }

    protected void OnDisable() => ClearHero();

    void ClearHero()
    {
        Hero = null;
        if (subtitle) subtitle.gameObject.SetActive(true);
        if (prompt) prompt.gameObject.SetActive(false);
    }

    protected virtual void Update()
    {
        if (!Hero || Hero.Current <= 0)
        {
            if (prompt && prompt.gameObject.activeSelf) ClearHero();
            return;
        }
        if (Time.timeScale <= 0 || !HubProgressionManager.Instance || HubProgressionManager.Instance.Loading) return;
        if (PlayerInputReader.TryInteract()) Use();
        if (prompt)
        {
            if (!prompt.gameObject.activeSelf)
            {
                if (subtitle) subtitle.gameObject.SetActive(false);
                prompt.gameObject.SetActive(true);
            }
            prompt.text = Hint;
        }
    }
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class HubMapPortal : HubStation
{
    [Header("Cong tim don nguoi choi, cong vang dan den thu thach")]
    public bool entrance;
    public Light2D portalLight;
    [Header("Nam dau an tren tuong giua phong")]
    public SpriteRenderer[] seals;
    public TMP_Text progress;

    protected override void Start()
    {
        base.Start();
        var hub = HubProgressionManager.Instance;
        if (!hub) return;
        if (seals != null)
            for (int i = 0; i < seals.Length; i++)
                if (seals[i]) seals[i].enabled = hub.HasCleared(i + 1);
        if (progress)
        {
            MainMenuUI.ApplyMenuFont(progress);
            progress.text = hub.TowerOpen ? "ĐÃ MỞ CỔNG THÁP" : $"DẤU ẤN HỌC VIỆN   {hub.CompletedCount}/5";
        }
        if (title) title.text = entrance ? "CỔNG ĐẾN" : hub.TowerOpen ? "VƯỢT THÁP" : "CỔNG NGẪU NHIÊN";
        if (subtitle) subtitle.text = entrance
            ? (hub.TowerOpen ? "Chơi lại một bản đồ" : "Xưởng phép và đài lưu  →")
            : (hub.TowerOpen ? "Thử thách tốt nghiệp" : $"Đã vượt {hub.CompletedCount}/5  ·  Không lặp");
    }

    protected override string Hint
    {
        get
        {
            var hub = HubProgressionManager.Instance;
            if (!hub) return "";
            if (entrance) return hub.TowerOpen ? $"{Key} Chơi lại ngẫu nhiên" : $"Đã vượt {hub.CompletedCount}/5 bản đồ";
            return hub.TowerOpen ? $"{Key} Leo Tháp" : $"{Key} Đi tới một bản đồ mới";
        }
    }

    protected override void Use()
    {
        var hub = HubProgressionManager.Instance;
        if (!hub || (entrance && !hub.TowerOpen)) return;
        if (!entrance && hub.TowerOpen) hub.EnterTower();
        else hub.EnterRandomMap();
    }
}
