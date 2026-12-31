using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;

[InitializeOnLoad]
public static class GOTYRouteTest
{
    const string Path = "Assets/Scenes/Level_01_GOTY.unity";
    const string Flag = "DungeonDACN.RouteTest";
    static readonly List<string> report = new();
    static Keyboard keyboard;
    static Rigidbody2D body;
    static Health hp;
    static PlayerMovement movement;
    static bool Waiting;
    static bool second;

    static GOTYRouteTest()
    {
        if (Application.isBatchMode) EditorApplication.update += WaitForEditor;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Flag, false))
            {
                SessionState.SetBool(Flag, false);
                if (SceneManager.GetActiveScene().path != Path) return;
                if (Application.isBatchMode)
                {
                    // Chi thay ban sao trong bo nho cua tien trinh kiem thu.
                    var options = Object.Instantiate(InputSystem.settings);
                    options.hideFlags = HideFlags.HideAndDontSave;
                    options.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    options.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings = options;
                }
                report.Clear();
                Waiting = second = false;
                SceneManager.sceneLoaded += Loaded;
                Application.logMessageReceived += Log;
                Run(false);
            }
            if (state == PlayModeStateChange.ExitingPlayMode)
            {
                SceneManager.sceneLoaded -= Loaded;
                Application.logMessageReceived -= Log;
                Cleanup();
            }
        };
    }

    static void Log(string text, string trace, LogType type)
    {
        if (type != LogType.Exception && type != LogType.Error) return;
        string msg = text.Split('\n')[0];
        if (!report.Contains(msg)) report.Add(msg);
    }

    static void Loaded(Scene scene, LoadSceneMode mode)
    {
        if (!Waiting || scene.path != Path) return;
        Waiting = false;
        Run(true);
    }

    static void Run(bool retry)
    {
        movement = Object.FindAnyObjectByType<PlayerMovement>();
        body = movement.GetComponent<Rigidbody2D>();
        hp = movement.GetComponent<Health>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        movement.StartCoroutine(!retry ? Ruins() : second ? Climb() : Tower());
    }

    static void Cleanup()
    {
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        keyboard = null;
    }

    static void Keys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        if (Application.isBatchMode && !keys.Contains(Key.E)) InputSystem.Update();
    }
    static WaitForSecondsRealtime Wait(float t) => new WaitForSecondsRealtime(t);
    static void At(float x, float y)
    {
        Keys();
        body.transform.SetParent(null, true);
        body.transform.position = new Vector3(x, y, 0);
        body.position = new Vector2(x, y);
        body.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }

    static void Test(string name, bool ok)
    {
        if (Application.isBatchMode) Debug.Log("GOTY " + name + " " + ok);
        report.Add((ok ? "OK   " : "LOI  ") + name + "   " + body.position.ToString("F1"));
    }

    static bool Saved(float x) => CheckpointShrine.TryGetRespawnPoint(
        SceneManager.GetActiveScene().buildIndex, out var pos) && Mathf.Abs(pos.x - x) < 0.1f;

    static IEnumerator Jump(float x, float y, float target)
    {
        At(x, y + 1);
        yield return Wait(0.22f);
        Keys(Key.Space);
        yield return Wait(0.58f);
        Keys();
        yield return Wait(0.35f);
        Test("Nhay " + y + " -> " + target, Mathf.Abs(body.position.y - target - 0.9f) < 0.25f);
    }

    static IEnumerator Ruins()
    {
        yield return Wait(0.6f);
        var guards = Object.FindObjectsByType<NightGuard>(FindObjectsInactive.Include);
        Test("Tam linh, ba doi truong", guards.Length == 8 && guards.Count(g => g.Captain) == 3);
        Test("Giap va vu khi", guards.Where(g => g.isActiveAndEnabled).All(g => g.GetComponent<NightArmor>() && g.GetComponent<Health>().Max <= 65));
        Test("Xuat phat, den", movement.IsGrounded && Object.FindObjectsByType<Light2D>(FindObjectsInactive.Exclude)
            .Count(l => l.enabled && l.lightType == Light2D.LightType.Global) == 1);
        Keys(Key.D);
        yield return Wait(0.45f);
        Keys();
        yield return Wait(0.25f);
        Test("Be 1", Saved(6));
        yield return Jump(8, 0, 3);
        yield return Jump(14, 3, 6);
        yield return Jump(23, 6, 9);
        var lookout = guards.FirstOrDefault(g => g.Archer && g.transform.position.x < 38 && g.transform.position.y > 8);
        if (lookout)
        {
            var enemyHp = lookout.GetComponent<Health>();
            At(lookout.transform.position.x-1.12f,10);
            yield return Wait(.23f);
            bool swung = false;
            void CheckSwing() => swung = true;
            var sword = body.GetComponent<MeleeAttack>();
            sword.OnAttack += CheckSwing;
            var point = body.transform.Find("AttackPoint");
            Vector2 distance = lookout.transform.position-point.position;
            bool inRange = Physics2D.OverlapCircleAll(point.position,.7f,128).Any(c=>c.GetComponentInParent<Health>()==enemyHp);
            Keys(Key.J);
            yield return Wait(.15f);
            Keys();
            sword.OnAttack -= CheckSwing;
            Test("Phim J gay sat thuong "+swung+" "+inRange+" "+distance+" "+enemyHp.Current+"/"+enemyHp.Max, enemyHp.Current < enemyHp.Max);
            if (!Application.isBatchMode && (!swung || enemyHp.Current == enemyHp.Max))
                EditorUtility.DisplayDialog("Kiem tra don danh",report.Last()+" J="+keyboard.jKey.isPressed+" active="+sword.isActiveAndEnabled,"Dong");
            int beforeHit = hp.Current;
            yield return Wait(1.65f);
            Test("Cung thu phan cong gan", lookout.Slashes > 0 && hp.Current < beforeHit);
        }
        else Test("Cung thu tren cao",false);
        var captain = guards.FirstOrDefault(g => g.Captain && g.transform.position.x < 38);
        var combo = body.GetComponent<MeleeAttack>();
        var fx = body.GetComponent<HeroBlade>();
        Test("Thanh mau linh va doi truong", guards.Where(g=>g.isActiveAndEnabled).All(g=>g.GetComponent<GuardHealthStrip>() && g.GetComponent<Rigidbody2D>().freezeRotation));
        Test("Thanh mau Player", Object.FindObjectsByType<VitalGauge>(FindObjectsInactive.Exclude)
            .Any(g=>Mathf.Abs(g.Fraction-hp.Current/(float)hp.Max)<.001f));
        Test("Trang bi kiem va giap", fx && body.transform.Find("Giap vai sao bang"));
        if (captain && fx)
        {
            var target = captain.GetComponent<Health>();
            hp.SetInvincible(2.5f);
            int step = 0;
            foreach (int amount in new[]{10,13,20})
            {
                At(captain.transform.position.x - 1.45f,1);
                yield return Wait(.06f);
                int before = target.Current;
                Keys(Key.J);
                yield return Wait(.11f);
                Keys();
                step++;
                Test("Combo " + step + " HP " + target.Current, combo.ComboStep == step && before-target.Current == amount && fx.ArcVisible);
                yield return Wait(.15f);
            }
        }
        else Test("Doi truong phe tich",false);
        At(14,1);
        yield return Wait(1.92f);
        Test("Het chuoi chem", combo.ComboStep == 0 && fx && !fx.ArcVisible && !hp.IsInvincible);
        Keys(Key.J);
        yield return Wait(.12f);
        Keys();
        yield return Wait(.06f);
        Test("Khoi dong lai don mot", combo.ComboStep == 1);
        Keys(GameSettings.GetKey(GameSettings.Dash));
        yield return Wait(.09f);
        Keys();
        int preDash = hp.Current;
        hp.TakeDamage(new DamageInfo { Amount=7 });
        Test("Dash huy combo va ne don", movement.IsDashing && fx && fx.DashVisible && combo.ComboStep==0 && hp.Current==preDash);
        yield return Wait(.41f);
        Test("Ket thuc Dash", !movement.IsDashing && body.position.x>16 && !hp.IsInvincible && fx && !fx.DashVisible &&
            Mathf.Approximately(body.GetComponent<SpriteRenderer>().color.a,1));
        At(21, 1);
        yield return Wait(0.25f);
        Keys(Key.S, Key.Space);
        yield return Wait(0.15f);
        Keys();
        yield return Wait(0.7f);
        Test("Tut san vao ham", body.position.y < -3);
        At(34.65f, -9);
        yield return Wait(0.25f);
        Keys(Key.E);
        yield return Wait(0.2f);
        Test("Chua gat can", body.position.x < 36);
        At(31, -9);
        yield return Wait(0.3f);
        Keys(Key.E);
        yield return Wait(0.15f);
        Keys();
        Test("Can gat mo cong", !GameObject.Find("ShortcutGate"));
        At(34.65f, -9);
        yield return Wait(0.28f);
        Keys(Key.E);
        yield return Wait(0.4f);
        Test("Duong tat toi thap", Mathf.Abs(body.position.x-81)<0.4f && movement.IsGrounded);
        yield return Jump(40, -8, -5);
        Test("Mieng ham thong", !Physics2D.OverlapBox(new Vector2(41, 0.5f), new Vector2(3, 2), 0, LayerMask.GetMask("Enemy")));
        yield return Wait(0.15f);
        Keys(Key.Space);
        yield return Wait(0.6f);
        Keys();
        yield return Wait(0.38f);
        Test("Len san duoi", Mathf.Abs(body.position.y + 1.1f) < 0.25f && body.position.x > 39);
        Keys(Key.Space);
        yield return Wait(0.62f);
        Keys();
        yield return Wait(0.44f);
        Test("Ra mep vuc", Mathf.Abs(body.position.y - 0.9f) < 0.25f && body.position.x > 39);
        yield return Jump(11, -10, -8);
        yield return Jump(11, -8, -5);
        yield return Jump(11, -5, -2);
        yield return Jump(11, -2, 0);
        At(37.8f, 1);
        yield return Wait(0.32f);
        Test("Be truoc vuc", Saved(37.8f));
        foreach (float bank in new[]{44.2f,55.5f,60.3f,71.6f})
        {
            var surface = Physics2D.Raycast(new Vector2(bank,1),Vector2.down,3,LayerMask.GetMask("Ground"));
            if (Application.isBatchMode) Debug.Log("Nen " + bank + " " + surface.collider + " " + surface.point);
            At(bank, 1);
            yield return Wait(0.26f);
            Test("Bo rong " + bank, movement.IsGrounded);
        }
        foreach (var platform in Object.FindObjectsByType<MovingPlatform>(FindObjectsInactive.Exclude))
        {
            float x = platform.transform.position.x;
            At(x, 1);
            hp.SetInvincible(9f);
            yield return Wait(1.45f);
            Test(platform.name, body.transform.IsChildOf(platform.transform) && Mathf.Abs(body.position.x - x) > 0.2f);
            float edge = platform.name.EndsWith("West") ? 55 : 71;
            float timeout = Time.realtimeSinceStartup + 8f;
            while (body.position.x < edge - 3.6f && Time.realtimeSinceStartup < timeout)
                yield return null;
            Keys(Key.D, Key.Space);
            yield return Wait(0.58f);
            Keys();
            yield return Wait(0.57f);
            Test("Cap ben " + platform.name, body.position.x > edge && movement.IsGrounded);
        }
        At(4, 1);
        float limit = Time.realtimeSinceStartup + 10f;
        while (hp.IsInvincible && Time.realtimeSinceStartup < limit) yield return null;
        foreach (var trap in Object.FindObjectsByType<PendulumTrap>(FindObjectsInactive.Exclude))
        {
            At(4, 1);
            yield return Wait(1.3f);
            var head = trap.GetComponentInChildren<CircleCollider2D>();
            int before = hp.Current;
            At(head.transform.position.x - 0.32f, head.transform.position.y);
            Test("Dung vi tri " + trap.name, !hp.IsInvincible && head.enabled);
            yield return Wait(0.18f);
            Test(trap.name, hp.Current < before);
            At(4, 1);
        }
        yield return Wait(1.2f);
        int health = hp.Current;
        At(50.5f, -10.5f);
        yield return Wait(0.46f);
        Test("Gai", hp.Current < health && hp.Current > 0 && body.linearVelocity.y > 0);
        At(47, -14.5f);
        yield return Wait(0.35f);
        Test("Vuc chet", GameManager.Instance.IsPausedOrEnded);
        Cleanup();
        Waiting = true;
        GameManager.Instance.RestartGame();
    }

    static IEnumerator Tower()
    {
        yield return Wait(0.65f);
        Test("Hoi sinh truoc vuc", Mathf.Abs(body.position.x - 37.8f) < 0.2f);
        At(99, 1);
        yield return Wait(0.25f);
        Test("Be 2", Saved(99) && hp.Current == hp.Max);
        hp.TakeDamage(new DamageInfo { Amount = 9999 });
        yield return Wait(0.2f);
        Test("Chet o thap", GameManager.Instance.IsPausedOrEnded);
        Cleanup();
        Waiting = second = true;
        GameManager.Instance.RestartGame();
    }

    static IEnumerator Climb()
    {
        yield return Wait(0.5f);
        Test("Hoi sinh be 2", Mathf.Abs(body.position.x - 99) < 0.2f && hp.Current == hp.Max);
        hp.SetInvincible(9f);
        At(108, 1);
        Keys(Key.D);
        yield return Wait(0.65f);
        Keys();
        Test("Khoa khi thieu chia", body.position.x < 110 && GameObject.Find("LockedGate"));
        yield return Jump(82, 0, 3);
        yield return Jump(85, 3, 6);
        var enemies = Object.FindObjectsByType<Health>(FindObjectsInactive.Exclude)
            .Where(h => h != hp && h.transform.position.x > 78 && h.transform.position.x < 112).ToArray();
        Test("Quai tren tang giua", enemies.Length == 3 && enemies.All(h => h.transform.position.y > 6));
        At(94,7);
        yield return Wait(1.85f);
        var guards = enemies.Select(h => h.GetComponent<NightGuard>()).Where(g => g).ToArray();
        Test("Doi truong ban ba mui", guards.Any(g => g.Captain && g.Archer && g.Shots >= 3));
        Test("Giu tang dau truong", guards.Length == 3 && guards.All(g => g.transform.position.y > 6));
        Test("Linh chem gan", guards.Any(g => g.Slashes > 0));
        yield return Jump(103, 6, 9);
        yield return Jump(102, 9, 12);
        yield return Jump(94, 12, 15);
        Keys(Key.D, Key.Space);
        yield return Wait(0.49f);
        Keys();
        yield return Wait(0.6f);
        var inv = body.GetComponent<PlayerInventory>();
        Test("Lay chia khoa", inv.Keys > 0);
        if (inv.Keys == 0) { At(98, 17); yield return Wait(0.45f); }
        At(108, 1);
        Keys(Key.D);
        yield return Wait(0.95f);
        Keys();
        Test("Qua cong va tru chia", !GameObject.Find("LockedGate") && inv.Keys == 0 && body.position.x > 112);
        var boss = Object.FindAnyObjectByType<BossAI>();
        var portal = Object.FindAnyObjectByType<LevelPortal>(FindObjectsInactive.Include);
        Test("Cong cuoi dong", !portal.gameObject.activeSelf);
        while (hp.IsInvincible) yield return null;
        hp.Heal(hp.Max);
        bool struck = false;
        void Track(DamageInfo hit) { if (boss && hit.Source == boss.gameObject) struck = true; }
        hp.Damaged += Track;
        var bossBody = boss.GetComponent<Rigidbody2D>();
        bossBody.rotation = 90;
        yield return Wait(.18f);
        Test("Boss tu dung day", bossBody.freezeRotation && Mathf.Abs(Mathf.DeltaAngle(bossBody.rotation,0))<.1f);
        Test("Kich thuoc Boss", boss.transform.Find("Visual").GetComponent<SpriteRenderer>().bounds.size.y>3.65f);
        At(131, 1);
        yield return Wait(.38f);
        var armor = boss.GetComponent<NightArmor>();
        Test("Bao don luoi hai", armor && armor.Warning && boss.transform.Find("Luoi hai"));
        yield return Wait(1f);
        Test("Lao toi va quet", boss.Lunges > 0 && boss.Sweeps > 0 && boss.transform.position.x < 135);
        Test("Boss khong ban dan", !Object.FindObjectsByType<Projectile>(FindObjectsInactive.Exclude).Any(p => p.transform.position.x > 115));
        Test("Luoi hai trung nguoi", struck && hp.Current < hp.Max);
        hp.Damaged -= Track;
        Test("Thanh mau Boss", GameObject.Find("BossHealthBar") != null);
        var health = boss.GetComponent<Health>();
        health.TakeDamage(new DamageInfo { Amount = health.Max / 2, Source = body.gameObject });
        yield return Wait(1.2f);
        Test("Boss pha 2", health.Current == health.Max / 2 && boss.GetComponentsInChildren<Light2D>().Any(l => l.enabled) && boss.GetComponentsInChildren<ParticleSystem>().Any(p => p.isPlaying));
        yield return Wait(2.1f);
        Test("Chem boi pha hai", boss.Sweeps >= 3);
        var gauge = boss ? GameObject.Find("BossHealthBar")?.GetComponentInChildren<VitalGauge>() : null;
        Test("Mau boss con mot nua",gauge && Mathf.Abs(gauge.Fraction-.5f)<.01f);
        hp.Heal(hp.Max);
        float deadline = Time.realtimeSinceStartup+9;
        while (boss.Slams == 0 && Time.realtimeSinceStartup < deadline) yield return null;
        Test("Xoay luoi hai",boss.Spins>0);
        Test("Bo xuong va giu thang bang",boss.Slams>0 && Mathf.Abs(bossBody.rotation)<.1f);
        health.TakeDamage(new DamageInfo { Amount = health.Max, Source = body.gameObject });
        yield return Wait(0.45f);
        Test("Ha Boss", !boss && portal.gameObject.activeInHierarchy);
        At(155, 1);
        yield return Wait(0.28f);
        Keys(Key.E);
        yield return Wait(0.25f);
        Test("Chien thang", GameManager.Instance.IsPausedOrEnded && GameObject.Find("VictoryPanel"));
        Cleanup();
        SceneManager.sceneLoaded -= Loaded;
        Application.logMessageReceived -= Log;
        Debug.Log(string.Join("\n", report));
        var failures = report.Where(line => !line.StartsWith("OK")).Distinct().ToArray();
        if (Application.isBatchMode)
        {
            Debug.Log("Tong ket GOTY " + report.Count + " / Loi " + failures.Length);
            EditorApplication.Exit(failures.Length == 0 ? 0 : 1);
            yield break;
        }
        EditorUtility.DisplayDialog("Ket qua thu 5 khu", "Dat: " + report.Count(line => line.StartsWith("OK"))
            + "  Loi: " + failures.Length + "\n" + string.Join("\n", failures.Take(9)), "Dong");
    }

    public static void RunBatch()
    {
        if (!Application.isBatchMode) return;
        SessionState.SetBool(Flag + ".Pending",true);
    }

    static double readyAt;
    static void WaitForEditor()
    {
        if (!SessionState.GetBool(Flag + ".Pending",false)) return;
        if (EditorApplication.isUpdating || EditorApplication.isCompiling || readyAt == 0)
        {
            readyAt = EditorApplication.timeSinceStartup + 12;
            return;
        }
        if (EditorApplication.timeSinceStartup < readyAt) return;
        SessionState.SetBool(Flag + ".Pending",false);
        EditorSceneManager.OpenScene(Path,OpenSceneMode.Single);
        Debug.Log("GOTY bat dau kiem thu");
        TestMap();
    }

    [MenuItem("Tools/DungeonDACN/Thu duong di 5 khu")]
    static void TestMap()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != Path || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode ||
            SceneManager.sceneCount != 1) return;
        SessionState.SetBool(Flag, true);
        EditorApplication.EnterPlaymode();
    }
}
