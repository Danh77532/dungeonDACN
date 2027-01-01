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
    protected Health Hero { get; private set; }
    Sprite panel;
    Sprite stone;
    protected static string Key => "[" + GameSettings.GetKeyDisplayName(GameSettings.GetKey(GameSettings.Interact)) + "]";
    protected abstract string Hint { get; }
    protected abstract void Use();

    protected virtual void Start()
    {
        MainMenuUI.ApplyMenuFont(title);
        MainMenuUI.ApplyMenuFont(prompt);
        if (prompt) prompt.gameObject.SetActive(false);
        ApplyHallArt();
    }

    // Chi thay hinh mau cua phong do cong cu dung. Dung lai tranh hoc vien cua RestHall.
    void ApplyHallArt()
    {
        var board = transform.Find("Bang ten");
        var sheet = Resources.Load<Texture2D>("AcademyHall");
        if (!board || !sheet || !board.TryGetComponent(out SpriteRenderer sign)) return;
        var portal = this as HubMapPortal;
        // Khung tranh goc 1672 x 941. Cat rieng quay, dai hoi phuc va hai loai cong.
        (int left, int right) = this is RestRoomShop ? (318, 725) :
            this is RestRoomShrine ? (936, 1340) :
            portal && portal.tower ? (1341, 1672) : (0, 325);
        float unit = sheet.width / 1672f;
        var rect = new Rect(left * unit, 0, (right - left) * unit, sheet.height);
        panel = Sprite.Create(sheet, rect, new Vector2(.5f, 246f / 941f), 100, 0, SpriteMeshType.FullRect);
        var mural = new GameObject("Tranh hoc vien").AddComponent<SpriteRenderer>();
        mural.transform.SetParent(transform, false);
        mural.sprite = panel;
        mural.transform.localScale = new Vector3(4.98f / panel.bounds.size.x, 10.9f / panel.bounds.size.y, 1);
        mural.sortingOrder = -4;
        if (this is RestRoomShrine)
        {
            // Lat lien mach ca san, khong lam toi gach ben duoi cong dang khoa.
            stone = Sprite.Create(sheet, new Rect(0, 0, sheet.width, sheet.height * 246f / 941f),
                new Vector2(.5f, 1), 100, 0, SpriteMeshType.FullRect);
            for (int i = -1; i <= 1; i++)
            {
                var floor = new GameObject("Nen da").AddComponent<SpriteRenderer>();
                floor.transform.SetParent(transform, false);
                floor.sprite = stone;
                floor.sortingOrder = -3;
                floor.transform.localPosition = new Vector3(18 * i, .01f);
                floor.transform.localScale = new Vector3(18.02f / stone.bounds.size.x, 2.9f / stone.bounds.size.y, 1);
            }
        }
        if (portal)
        {
            if (portal.surface) portal.surface.enabled = false;
            portal.surface = mural;
        }
        sign.sortingOrder = 1;
        sign.color = new Color(.075f, .05f, .12f, .97f);
        if (prompt) prompt.transform.localPosition = new Vector3(0, -.72f);
    }

    protected void OnDestroy()
    {
        if (panel) Destroy(panel);
        if (stone) Destroy(stone);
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
        if (prompt) prompt.gameObject.SetActive(false);
    }

    protected virtual void Update()
    {
        if (!Hero || Hero.Current <= 0)
        {
            if (prompt && prompt.gameObject.activeSelf) prompt.gameObject.SetActive(false);
            return;
        }
        if (Time.timeScale <= 0 || !HubProgressionManager.Instance || HubProgressionManager.Instance.Loading) return;
        if (PlayerInputReader.TryInteract()) Use();
        if (prompt)
        {
            if (!prompt.gameObject.activeSelf) prompt.gameObject.SetActive(true);
            prompt.text = Hint;
        }
    }
}

[RequireComponent(typeof(BoxCollider2D))]
public sealed class HubMapPortal : HubStation
{
    [Header("Dich den")]
    [Range(1, 5)] public int mapIndex = 1;
    public bool tower;
    [Header("Trang thai cong")]
    public Light2D portalLight;
    public ParticleSystem portalVfx;
    public SpriteRenderer surface;
    public GameObject nextObjectiveHighlight;
    public TMP_Text subtitle;
    bool open;
    bool demo;
    Color lit;

    protected override void Start()
    {
        base.Start();
        MainMenuUI.ApplyMenuFont(subtitle);
        if (surface) lit = surface.color;
        ApplyAnimatedPortalSheet();
        Refresh();
    }

    void ApplyAnimatedPortalSheet()
    {
        if (GetComponentInChildren<DungeonDACN.Level.RestRoomSpriteAnimator>(true) != null) return;
        bool useGold = tower || gameObject.scene.name == "FirstRoom";
        string sheetPath = useGold ? "RestRoom/golden_cutout_sheet" : "RestRoom/congtim_sheet";

        float playerHeight = 1.75f;
        var player = GameObject.Find("Player");
        if (player != null && player.TryGetComponent(out CapsuleCollider2D pCol) && pCol.size.y > 0.2f)
            playerHeight = pCol.size.y * Mathf.Abs(player.transform.lossyScale.y);
        float desiredWorldHeight = Mathf.Clamp(playerHeight * 2.45f, 3.6f, 4.8f);

        float parentScaleY = Mathf.Max(0.1f, Mathf.Abs(transform.lossyScale.y));
        float localHeight = desiredWorldHeight / parentScaleY;

        var visualGo = new GameObject("AnimatedPortalSheet");
        visualGo.transform.SetParent(transform, false);
        visualGo.transform.localPosition = Vector3.zero;
        var sr = visualGo.AddComponent<SpriteRenderer>();
        sr.sortingOrder = surface != null ? surface.sortingOrder : 2;
        if (surface != null) surface.enabled = false;

        var anim = visualGo.AddComponent<DungeonDACN.Level.RestRoomSpriteAnimator>();
        anim.Configure(sheetPath, 7, 4, 28, 14f, localHeight, new Vector2(0.5f, 0.0f));
    }

    protected override void Update()
    {
        var hub = HubProgressionManager.Instance;
        if (hub && demo != hub.unlockAllForDemo) Refresh();
        base.Update();
    }

    public void Refresh()
    {
        var hub = HubProgressionManager.Instance;
        if (!hub) return;
        var map = hub.PortalTarget(mapIndex);
        bool next = !tower && mapIndex == hub.NextObjective;
        demo = hub.unlockAllForDemo;
        open = tower ? hub.TowerOpen : hub.IsMapUnlocked(mapIndex);
        if (title) title.text = tower ? "VƯỢT THÁP" :
            next && hub.Finished ? "LƯỢT MỚI" : $"{map.mapIndex:00}  {map.displayName}";
        if (subtitle) subtitle.text = tower ? "Thử thách tốt nghiệp" :
            next ? (hub.Finished ? "Xáo lại các màn" : $"Màn {hub.Step}/{hub.Total}  ·  Tiếp theo") : map.subtitle;
        if (portalLight) portalLight.enabled = open;
        if (surface) surface.color = open ? lit : new Color(.29f, .29f, .38f, lit.a);
        if (portalVfx)
        {
            if (open) portalVfx.Play();
            else portalVfx.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (nextObjectiveHighlight)
            nextObjectiveHighlight.SetActive(open && (tower ? hub.Finished : next));
    }

    protected override string Hint => !open
        ? (tower ? "Hoàn thành cả lượt để mở" : "Hãy đến cổng đang sáng")
        : tower ? $"{Key} Vượt Tháp" :
          mapIndex == HubProgressionManager.Instance.NextObjective && HubProgressionManager.Instance.Finished
          ? $"{Key} Bắt đầu lượt mới"
          : $"{Key} Vào {HubProgressionManager.Instance.PortalTarget(mapIndex).displayName}";

    protected override void Use()
    {
        var hub = HubProgressionManager.Instance;
        if (!hub || !open) return;
        if (tower) hub.EnterTower();
        else hub.EnterMap(mapIndex);
    }
}
