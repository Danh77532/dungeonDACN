using DungeonDACN.Inventory;
using DungeonDACN.Networking;
using TMPro;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TowerAscentManager : MonoBehaviour
{
    const string UnlockKey = "TowerUnlocked";
    public static bool IsUnlocked => PlayerPrefs.GetInt(UnlockKey, 0) == 1;
    public static void UnlockTowerMode()
    {
        if (IsUnlocked) return;
        PlayerPrefs.SetInt(UnlockKey, 1);
        PlayerPrefs.Save();
    }

    internal static TowerAscentManager Active { get; private set; }
    static int coins, keys;
    internal static void Carry(PlayerInventory bag)
    {
        coins = bag ? bag.Coins : 0;
        keys = bag ? bag.Keys : 0;
    }

    [Header("Leo thap tot nghiep")]
    [SerializeField] Health playerHealth;
    [SerializeField] TMP_Text floorBanner;
    [SerializeField] GameObject bannerFrame;
    [SerializeField] GraduationCertificateUI certificate;

    public int currentFloor { get; private set; } = 1;
    public float elapsedTime { get; private set; }
    public int enemiesDefeated { get; private set; }
    public int damageTakenCount { get; private set; }

    internal TowerCourse course;
    PlayerMovement motor;
    PlayerInputReader input;
    Rigidbody2D body;
    Collider2D capsule;
    CinemachineCamera rig;
    Camera view;
    TMP_Text meter, hint;
    Image fill;
    TowerCourse.Step checkpoint;
    float highest, cameraSpeed, wallKick, kickX, bounceUntil, attackUntil, bannerUntil, arrival;
    float chaseStart = -1, lava, lastWall;
    bool finished, atTop;
    internal bool AtTop => atTop;
    string lastTip;
    int lastHeight = -1;
    internal int Landed { get; private set; }
    internal float Feet => capsule.bounds.min.y;
    internal float X => capsule.bounds.center.x - TowerCourse.Center;
    internal bool OnPlatform => course != null && course.Support(X, Feet) != null;
    static readonly string[] Names = { "Chân tháp cổ", "Thư viện đổ nát", "Lò luyện ma thuật", "Tháp đồng hồ", "Thiên đỉnh học viện" };

    void Awake() => Active = this;

    void Start()
    {
        if (!playerHealth || !playerHealth.TryGetComponent(out motor) ||
            !playerHealth.TryGetComponent(out input) || !playerHealth.TryGetComponent(out body) ||
            !playerHealth.TryGetComponent(out capsule) || !certificate || !floorBanner || !bannerFrame)
        {
            Debug.LogError("Thieu thanh phan trong TowerHardMode.", this);
            enabled = false;
            return;
        }
        var scenery = FindAnyObjectByType<DungeonScenery>();
        if (scenery)
        {
            scenery.enabled = false;
            if (scenery.ground) scenery.ground.gameObject.SetActive(false);
            if (scenery.wood) scenery.wood.gameObject.SetActive(false);
        }
        view = Camera.main;
        rig = FindAnyObjectByType<CinemachineCamera>();
        course = new TowerCourse(transform);
        motor.climb = this;
        checkpoint = course.steps[0];
        if (playerHealth.TryGetComponent(out PlayerInventory bag))
        {
            bag.AddCoins(coins);
            bag.AddKey(keys);
        }
        if (GridInventoryManager.Instance) GridInventoryManager.Instance.RecalculateStats();
        certificate.Hide();
        playerHealth.Damaged += Hit;
        input.AttackPressed += CastDown;
        CreateHud();
        Respawn();
        Banner("I   ·   CHÂN THÁP CỔ");
    }

    void OnDestroy()
    {
        if (Active == this) Active = null;
        if (playerHealth) playerHealth.Damaged -= Hit;
        if (input) input.AttackPressed -= CastDown;
        course?.Dispose();
    }

    void Hit(DamageInfo info) { if (!finished && info.Amount > 0) damageTakenCount++; }

    internal bool WallJump(ref Vector2 v, bool pressed)
    {
        if (Mathf.Abs(X) < 9.38f || Time.time < wallKick) return false;
        float side = Mathf.Sign(X);
        if (input.Move * side > 0) v.y = Mathf.Max(-2.4f, v.y);
        if (!pressed || lastWall == side) return false;
        lastWall = side;
        kickX = -side * 8.6f;
        wallKick = Time.time + .19f;
        v.y = 16.3f;
        course.Burst(X, Feet + .7f);
        return true;
    }

    internal void GuideJump(ref Vector2 v)
    {
        if (Time.time < wallKick) v.x = kickX;
        if (Time.time < bounceUntil) v.y = Mathf.Max(v.y, 16f);
        v.y = Mathf.Max(v.y, -19f);
    }

    void CastDown()
    {
        if (finished || atTop || Time.timeScale == 0 || motor.IsDashing ||
            GridInventoryUI.BlocksInput || GameManager.Instance?.IsPausedOrEnded == true) return;
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        if (kb?.sKey.isPressed == true || kb?.downArrowKey.isPressed == true ||
            (pad != null && (pad.leftStick.y.ReadValue() < -.4f || pad.dpad.down.isPressed)))
            attackUntil = Time.time + .23f;
    }

    void Respawn()
    {
        motor.ResetAtLanding();
        body.linearVelocity = Vector2.zero;
        body.position = new Vector2(TowerCourse.Center + checkpoint.x, checkpoint.y + 1.09f);
        highest = Landed = checkpoint.y;
        chaseStart = -1;
        lava = 87;
        lastWall = 0;
        wallKick = bounceUntil = attackUntil = 0;
        course.ResetFrom(Landed);
        cameraSpeed = 0;
        SetCamera(checkpoint.y + 4.7f);
    }

    void Fall()
    {
        if (motor.IsDashing) return;
        int penalty = Mathf.CeilToInt(playerHealth.Max * .12f);
        if (playerHealth.Current <= penalty)
        {
            // Lam lai chang tu moc luu, khong de dong doi mac ket khi choi mang.
            damageTakenCount++;
            playerHealth.Heal(playerHealth.Max);
            elapsedTime += 10;
            Banner("HỒI SINH   ·   +10 GIÂY");
        }
        else
        {
            playerHealth.TakeDamage(new DamageInfo { Amount = penalty, Source = gameObject });
            Banner("TRỞ LẠI MỐC   ·   " + checkpoint.y + " m");
        }
        Respawn();
    }

    void FixedUpdate()
    {
        if (course == null || finished || atTop || !playerHealth || playerHealth.Current <= 0) return;
        if (chaseStart < 0 && Feet > 97.5f && checkpoint.y == 96) chaseStart = Time.time;
        if (chaseStart >= 0)
        {
            // Duoi theo tung bac da dap, chua vai giay de canh cu nhay tiep.
            lava = Mathf.Max(lava + 1.25f*Time.fixedDeltaTime, highest-4.1f);
        }
        course.Tick(Time.timeSinceLevelLoad, lava);
        if (Time.time < attackUntil && !motor.IsDashing && course.Bounce(X, Feet))
        {
            attackUntil = 0;
            enemiesDefeated++;
            bounceUntil = Time.time + .07f;
            body.linearVelocity = new Vector2(body.linearVelocity.x, 18f);
        }
        if (Feet < Mathf.Max(checkpoint.y - 2.8f, highest - 9) ||
            (chaseStart >= 0 && Feet <= lava) ||
            (!motor.IsDashing && !playerHealth.IsInvincible && course.Hazard(X, Feet)))
        {
            Fall();
            return;
        }
        var step = course.Support(X, Feet);
        if (step == null || Mathf.Abs(body.linearVelocity.y) > .35f) return;
        lastWall = 0;
        Landed = step.y;
        highest = Mathf.Max(highest, step.y);
        step.Touch();
        if (step.y == checkpoint.y + 24 && step.y < TowerCourse.Top)
        {
            checkpoint = step;
            currentFloor++;
            playerHealth.Heal(Mathf.RoundToInt(playerHealth.Max * .30f));
            PlayerPotions.Refill(playerHealth);
            Banner($"MỐC {step.y} m   ·   {Names[currentFloor-1]}");
            course.Burst(X, Feet + .7f);
        }
        if (step.y > checkpoint.y + 24)
        {
            Banner("CẦN CHẠM BỆ VÀNG   ·   " + (checkpoint.y + 24) + " m");
            Respawn();
            return;
        }
        if (step.y == TowerCourse.Top && checkpoint.y == 96)
        {
            atTop = true;
            arrival = Time.time;
            body.linearVelocity = Vector2.zero;
            body.constraints = RigidbodyConstraints2D.FreezeAll;
            input.enabled = false;
            motor.enabled = false;
            course.Burst(X, Feet + 1);
            Banner("ĐỈNH THÁP   ·   120 m");
        }
    }

    void Update()
    {
        if (course == null || finished || !playerHealth || playerHealth.Current <= 0 || Time.timeScale == 0) return;
        if (!atTop) elapsedTime += Time.deltaTime;
        if (Time.time > bannerUntil && bannerFrame.activeSelf) bannerFrame.SetActive(false);
        int h = Mathf.Clamp(Mathf.FloorToInt(Feet + .08f), 0, TowerCourse.Top);
        fill.fillAmount = h / (float)TowerCourse.Top;
        if (lastHeight != h) { lastHeight = h; meter.text = $"{Names[currentFloor-1]}   ·   {h} / 120 m"; }
        var net = P2PNetworkManager.Instance;
        string tip = !atTop ? course.Tip(Landed) : net && net.IsOnline && net.Peers.Count > 0
            ? "Đã đến đỉnh  ·  Đang chờ đồng đội" : "Hoàn thành kỳ thi  ·  Học viện Pháp thuật";
        if (tip != lastTip) hint.text = lastTip = tip;
        if (atTop && Time.time > arrival + 1.15f && TeamArrived()) Graduate();
    }

    bool TeamArrived()
    {
        var net = P2PNetworkManager.Instance;
        if (!net || !net.IsOnline) return true;
        if (net.IsClient) return net.Finished;
        foreach (var peer in net.Peers.Values)
            if (!peer.Avatar || !peer.Avatar.OnSummit) return false;
        net.BroadcastGameStateEvent(GameStateEventType.Victory);
        return true;
    }

    void Graduate()
    {
        finished = true;
        bannerFrame.transform.parent.gameObject.SetActive(false);
        GridInventoryUI.Instance?.SetOpen(false);
        if (GameManager.Instance) GameManager.Instance.FinishTower();
        certificate.Show(elapsedTime, enemiesDefeated, damageTakenCount);
    }

    void LateUpdate()
    {
        if (course == null || !capsule || Time.timeScale == 0) return;
        float target = Mathf.Clamp(Feet + 3.25f, 4.7f, TowerCourse.Top + 2.5f);
        float y = rig ? rig.transform.position.y : view ? view.transform.position.y : target;
        SetCamera(Mathf.SmoothDamp(y, target, ref cameraSpeed, .14f));
        course.Animate(Time.timeSinceLevelLoad, Feet);
    }

    void SetCamera(float y)
    {
        var pos = new Vector3(TowerCourse.Center, y, -10);
        float size = Mathf.Max(7.6f, 11f / Mathf.Max(.5f, view ? view.aspect : 1.77f));
        if (rig) { rig.Lens.OrthographicSize = size; rig.transform.position = pos; }
        else if (view) { view.orthographicSize = size; view.transform.position = pos; }
    }

    void Banner(string message)
    {
        bannerFrame.SetActive(true);
        floorBanner.text = message;
        bannerUntil = Time.time + 1.65f;
    }

    void CreateHud()
    {
        var root = bannerFrame.transform.parent;
        floorBanner.enableAutoSizing = true;
        floorBanner.fontSizeMin = 15;
        floorBanner.fontSizeMax = 24;
        TMP_Text Box(string title, Vector2 anchor, Vector2 offset, float width)
        {
            var card = Instantiate(bannerFrame, root);
            card.name = title;
            card.SetActive(true);
            var rect = (RectTransform)card.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(width, 46);
            rect.anchoredPosition = offset;
            var text = card.GetComponentInChildren<TMP_Text>();
            text.rectTransform.sizeDelta = new Vector2(width - 26, 34);
            text.fontSizeMin = 12;
            text.fontSizeMax = 18;
            text.characterSpacing = 0;
            text.text = "";
            return text;
        }
        meter = Box("Do cao", Vector2.one, new Vector2(-192,-208), 342);
        hint = Box("Chi dan", new Vector2(.5f,0), new Vector2(0,42), 572);
        fill = new GameObject("Tien do", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        fill.transform.SetParent(meter.transform.parent, false);
        fill.rectTransform.sizeDelta = new Vector2(306, 3);
        fill.rectTransform.anchoredPosition = new Vector2(0,-17);
        fill.color = new Color(1,.76f,.32f);
        fill.sprite = course.pixel;
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Horizontal;
        fill.raycastTarget = false;
    }
}
