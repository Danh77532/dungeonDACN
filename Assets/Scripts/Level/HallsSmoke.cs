#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using DungeonDACN.Inventory;
using DungeonDACN.UI;

public sealed class HallsSmoke : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Begin()
    {
        if(Application.isBatchMode && System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-hallsCheck"))
            DontDestroyOnLoad(new GameObject("Kiem tra").AddComponent<HallsSmoke>());
    }
    void Check(bool ok,string what)
    {
        if(!ok) throw new System.Exception("FAIL "+what);
        Debug.Log("PASS "+what);
    }
    IEnumerator Start()
    {
        var flow=Test();
        while(true)
        {
            try { if(!flow.MoveNext()) break; }
            catch(System.Exception ex){Debug.LogException(ex); UnityEditor.EditorApplication.Exit(1);yield break;}
            yield return flow.Current;
        }
        Debug.Log("HALLS OK");
        UnityEditor.EditorApplication.Exit(0);
    }
    IEnumerator Test()
    {
        yield return null;
        var settings=Instantiate(InputSystem.settings);
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        InputSystem.settings=settings;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        Check(MainMenuUI.Instance,"Menu");
        MainMenuUI.Instance.HideMenuAndStartGame();
        GameFeelManager.Instance.DoHitstop(.08f);
        GridInventoryUI.Instance.SetOpen(true);
        yield return new WaitForSecondsRealtime(.15f);
        Check(Time.timeScale==0,"Hitstop ket thuc khi tui dang mo");
        GridInventoryUI.Instance.SetOpen(false);
        Check(Time.timeScale==1,"Dong tui sau hitstop");
        for(int i=0;i<5;i++)
        {
            yield return null;
            yield return null;
            var map=DungeonRun.Current;
            Check(map && DungeonRun.Floor==i,"Tang "+i);
            Check(map.hero.GetComponent<PlayerSpriteAnimator>() && GridInventoryManager.Instance,"Phu thuy va tui");
            Check(map.Remaining==16 && !map.exit.gameObject.activeSelf,"Khoa cong");
            var ground=map.GetComponent<DungeonScenery>().ground;
            for(int x=0;x<160;x++)
            {
                var ray=Physics2D.Raycast(new Vector2(x+.5f,18),Vector2.down,28,1<<ground.gameObject.layer);
                if(!ray) throw new System.Exception("FAIL san "+x);
            }
            Check(ground.HasTile(new Vector3Int(4,-1,0)),"San 160 o");
            var bag=map.hero.GetComponent<PlayerInventory>();
            if(i>0) Check(bag.Coins>=i,"Vang");
            bag.AddCoins();
            foreach(var guard in map.guards)
                if(guard.gameObject.activeSelf) guard.TakeDamage(new DamageInfo{Source=map.hero.gameObject,Amount=9999});
            map.hero.transform.position = new Vector3(101, DungeonRun.Elevation(101)+1);
            for (int wave=1;wave<=3;wave++)
            {
                float until=Time.realtimeSinceStartup+6;
                while (map.arena.Phase!=wave*2 && Time.realtimeSinceStartup<until) yield return null;
                Check(map.arena.Phase==wave*2 && !map.lord.gameObject.activeSelf,"Dot "+wave);
                for (int slot=4+wave*3;slot<7+wave*3;slot++)
                    map.guards[slot].TakeDamage(new DamageInfo{Source=map.hero.gameObject,Amount=9999});
            }
            yield return null;
            Check(map.arena.Cleared,"Het dot");
            yield return null;
            yield return null;
            Check(map.lord && map.lord.gameObject.activeInHierarchy,"Boss");
            map.lord.GetComponent<Health>().TakeDamage(new DamageInfo{Source=map.hero.gameObject,Amount=9999});
            yield return null;
            Check(map.exit.gameObject.activeInHierarchy,"Cong");
            yield return new WaitForSecondsRealtime(.45f);
            map.hero.transform.position=map.exit.transform.position;
            map.Enter();
            yield return null;
            Check(RestHall.Active && Time.timeScale==0 && Resources.Load<Texture2D>("AcademyHall"),"Phong nghi "+i);
            if(i==0)
            {
                var ui=GridInventoryUI.Instance;
                var input=map.hero.GetComponent<PlayerInputReader>();
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.I));
                yield return null;
                Check(ui.IsOpen && !input.enabled && Time.timeScale==0,$"I mo tui trong phong (open={ui.IsOpen}, input={input.enabled}, scale={Time.timeScale}, pressed={keyboard.iKey.isPressed}, menu={MainMenuUI.Instance.IsOpen}, pause={GameManager.Instance.IsPausedOrEnded})");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(BagItemCatalog.All.Count==30 && BagItemCatalog.Get("knight_blade").DisplayName=="Kiếm Kỵ Sĩ","Tieng Viet");
                map.hall.Use(.9f);
                Check(RestHall.Active && DungeonRun.Floor==0,"Khoa cong khi dang xem tui");
                var inv=GridInventoryManager.Instance;
                var blade=inv.GetItemAt(0,0);
                inv.MoveToStash(blade);
                Check(inv.PlaceItem(blade,0,0,0),"Thao va gan lai trong phong");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));
                yield return null;
                Check(!ui.IsOpen && !input.enabled && RestHall.Active && Time.timeScale==0,"Esc dong tui giu phong");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.I));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(ui.IsOpen,"Mo lai tui");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.I));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(!ui.IsOpen && RestHall.Active && !input.enabled && Time.timeScale==0,"I dong tui giu phong");
                map.hall.Use(.1f);
                Check(!RestHall.Active && Time.timeScale>0,"Cong tim");
                map.Enter();
                int before=bag.Coins;
                map.hall.Use(.3f);
                Check(RestHall.Power==1 && bag.Coins==before-15,"Nang truong");
                int after=bag.Coins;
                bag.SpendCoins(after);
                map.hall.Use(.3f);
                Check(RestHall.Power==1 && bag.Coins==0,"Thieu vang");
                bag.AddCoins(after);
                var hp=map.hero.GetComponent<Health>();
                hp.TakeDamage(new DamageInfo{Amount=15});
                Check(hp.Current<hp.Max,"Mat mau truoc khi hoi");
                var grid=GridInventoryManager.Instance;
                grid.TryExpandNextSlot(true);
                var snapshot=grid.Capture();
                map.hall.Use(.66f);
                Check(hp.Current==hp.Max && CheckpointShrine.HasSavedGame(),"Suoi phep");
                map.hall.Use(.9f);
                yield return null;
                yield return null;
                Check(DungeonRun.Floor==1 && CheckpointShrine.HasSavedGame(),"Giu ban luu qua tang");
                RestHall.Power=0;
                grid.Restore(null);
                MainMenuUI.Instance.SendMessage("OnLoadClicked");
                yield return null;
                yield return null;
                map=DungeonRun.Current;
                Check(DungeonRun.Floor==0 && RestHall.Active && RestHall.Power==1 && grid.Capture()==snapshot,"Load trang bi");
                Check(map.hero.GetComponent<PlayerInventory>().Coins==after && !map.lord,"Load vang va Boss");
                map.hall.Use(.1f);
                yield return null;
                map.Enter();
                Check(RestHall.Active,"Vao lai sau Load");
            }
            map.hall.Use(.9f);
        }
        Check(GameManager.Instance.IsPausedOrEnded,"Ket thuc");
    }
}
#endif

#if UNITY_EDITOR
public static class WaveCheckBuild
{
    public static void Run()
    {
        var path = System.Environment.GetEnvironmentVariable("WAVE_TEST_EXE");
        if (string.IsNullOrEmpty(path)) throw new System.ArgumentException("Thieu WAVE_TEST_EXE");
        var report = UnityEditor.BuildPipeline.BuildPlayer(new UnityEditor.BuildPlayerOptions {
            scenes = System.Array.ConvertAll(System.Array.FindAll(UnityEditor.EditorBuildSettings.scenes,
                item => item.enabled), item => item.path),
            locationPathName = path,
            target = UnityEditor.BuildTarget.StandaloneWindows64,
            extraScriptingDefines = new[] { "WAVE_TEST" }
        });
        Debug.Log($"WAVE BUILD {report.summary.result} errors={report.summary.totalErrors}");
        UnityEditor.EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }
}
#elif WAVE_TEST
using System.Collections;
using System.Linq;
using DungeonDACN.Networking;
using DungeonDACN.UI;
using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Chi bien dich vao ban kiem thu rieng. Khong ghi de diem luu cua nguoi choi.
public sealed class HallsSmoke : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    static void Boot()
    {
        var probe = new GameObject("Kiem thu cac dot");
        DontDestroyOnLoad(probe);
        probe.AddComponent<HallsSmoke>();
    }

    float deadline;
    string role;

    void Check(bool ok, string name)
    {
        if (!ok) throw new System.Exception($"FAIL {role} {name}");
        Debug.Log($"PASS {role} {name}");
    }

    void Update()
    {
        if (deadline > 0 && Time.realtimeSinceStartup > deadline)
        {
            Debug.LogError($"TIMEOUT {role} floor={DungeonRun.Floor} phase={DungeonRun.Current?.arena?.Phase} remaining={DungeonRun.Current?.Remaining} net={P2PNetworkManager.Instance?.StatusMessage}");
            Application.Quit(2);
        }
    }

    IEnumerator Start()
    {
        var flow = System.Environment.GetCommandLineArgs().Contains("-academy") ? Academy() : Test();
        while (true)
        {
            try { if (!flow.MoveNext()) break; }
            catch (System.Exception e) { Debug.LogException(e); Application.Quit(1); yield break; }
            yield return flow.Current;
        }
        Debug.Log("ALL OK " + role);
        yield return new WaitForSecondsRealtime(2);
        Application.Quit(0);
    }

    IEnumerator Academy()
    {
        role="Academy";
        if (Application.productName!="AcademyTrialQA") throw new System.Exception("Sai ban thu");
        Application.runInBackground=true;
        Application.targetFrameRate=60;
        deadline=Time.realtimeSinceStartup+150;
        yield return new WaitForSecondsRealtime(1);
        var settings=Instantiate(InputSystem.settings);
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.updateMode=InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        InputSystem.settings=settings;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        var mouse=InputSystem.AddDevice<Mouse>();
        InputSystem.EnableDevice(mouse);
        var menu=MainMenuUI.Instance;
        var modes=menu.GetComponent<MainMenuManager>();
        var target=System.IO.Path.GetDirectoryName(Application.dataPath);
        void Shot(string name)
        {
            // Cua so thu chay an tren may dung ban. Ket xuat ca Canvas vao dich rieng.
            var cam=Camera.allCameras.First(c=>c.isActiveAndEnabled);
            bool temp=menu.IsOpen;
            if(temp)
            {
                // Khong dung camera nam trong Canvas ma ta sap doi he toa do.
                cam=new GameObject("Doc giao dien").AddComponent<Camera>();
                cam.enabled=false;
                cam.orthographic=true;
                cam.farClipPlane=6;
                cam.transform.position=new Vector3(0,0,-100);
            }
            var overlays=FindObjectsByType<Canvas>().Where(c=>c.isRootCanvas && c.enabled &&
                c.renderMode==RenderMode.ScreenSpaceOverlay).OrderBy(c=>c.sortingOrder).ToArray();
            var layers=overlays.Select(c=>c.sortingOrder).ToArray();
            var oldMask=cam.cullingMask;
            var oldTarget=cam.targetTexture;
            var oldActive=RenderTexture.active;
            var targetRT=RenderTexture.GetTemporary(Screen.width,Screen.height,24);
            var image=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            try
            {
                cam.cullingMask=-1;
                cam.targetTexture=targetRT;
                for (int k=0;k<overlays.Length;k++)
                {
                    var canvas=overlays[k];
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=cam;
                    canvas.planeDistance=3f-.1f*k;
                    canvas.sortingOrder=layers[k];
                }
                Canvas.ForceUpdateCanvases();
                cam.Render();
                RenderTexture.active=targetRT;
                image.ReadPixels(new Rect(0,0,image.width,image.height),0,0);
                image.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(target,name+".png"),image.EncodeToPNG());
            }
            finally
            {
                foreach (var canvas in overlays)
                {
                    canvas.worldCamera=null;
                    canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                }
                cam.targetTexture=oldTarget;
                cam.cullingMask=oldMask;
                RenderTexture.active=oldActive;
                RenderTexture.ReleaseTemporary(targetRT);
                Destroy(image);
                if(temp) Destroy(cam.gameObject);
            }
            Debug.Log("CAPTURE "+name);
        }
        void Press(string name)
        {
            var button=FindObjectsByType<UnityEngine.UI.Button>().First(b=>b.name==name);
            Check(button.IsInteractable(),name);
            button.onClick.Invoke();
        }
        string SceneName()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        void KeyDown(Key key)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        }
        void Up()=>InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        Check(menu && menu.IsOpen && modes && modes.forceUnlockTowerForDemo,"Startup");
        PlayerPrefs.DeleteKey("TowerUnlocked");
        modes.forceUnlockTowerForDemo=false;
        Press("Btn_Vượt Tháp");
        yield return null;
        Check(menu.IsOpen && DungeonRun.Current && !TowerAscentManager.IsUnlocked,"Lock");
        modes.forceUnlockTowerForDemo=true;
        Press("Btn_Play");
        yield return null; yield return null;
        Check(SceneName()=="StoryIntro" && !menu.IsOpen,"Story");
        for (int i=0;i<4;i++)
        {
            yield return new WaitForSecondsRealtime(.55f);
            KeyDown(Key.Space);
            yield return null; yield return null;
            Up();
            yield return null;
            var label=GameObject.Find("Loi ke").GetComponent<TMPro.TMP_Text>();
            Check(label.maxVisibleCharacters==label.textInfo.characterCount && !label.isTextOverflowing,"Reveal "+i);
            Shot("Story"+i);
            yield return new WaitForSecondsRealtime(.2f);
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
            yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return new WaitForSecondsRealtime(.55f);
        }
        Check(DungeonRun.Current && !menu.IsOpen && Time.timeScale==1,"Campaign");
        menu.ShowMenu();
        Press("Btn_Play");
        yield return null;yield return null;
        KeyDown(Key.Escape);
        yield return null;yield return null;
        Up();
        yield return new WaitForSecondsRealtime(.6f);
        Check(DungeonRun.Current && Time.timeScale==1,"Skip");
        menu.ShowMenu();
        Press("Btn_Play");
        yield return null; yield return null;
        Press("Bo qua");
        yield return null; yield return null;
        Check(DungeonRun.Current && Time.timeScale==1,"Skip button");
        menu.ShowMenu();
        yield return null; yield return null;
        Shot("Menu");
        yield return new WaitForSecondsRealtime(.4f);
        Press("Btn_Vượt Tháp");
        yield return null; yield return null;
        Check(SceneName()=="TowerHardMode" && !DungeonRun.Current && !TowerAscentManager.IsUnlocked,"Demo");
        var player=GameObject.Find("Player");
        var hp=player.GetComponent<Health>();
        var tower=FindAnyObjectByType<TowerAscentManager>();
        Check(player.GetComponent<HeroBlade>() && player.GetComponent<PlayerSpriteAnimator>() && tower,"Witch");
        yield return new WaitForSecondsRealtime(.7f);
        Shot("Banner");
        var clock=tower.elapsedTime;
        GameManager.Instance.TogglePause();
        yield return new WaitForSecondsRealtime(.3f);
        Check(Time.timeScale==0 && clock==tower.elapsedTime,"Pause clock");
        GameManager.Instance.ResumeGame();
        KeyDown(Key.I);
        yield return null; yield return null;
        Up();
        Check(GridInventoryUI.Instance.IsOpen,"Bag");
        yield return null;
        KeyDown(Key.I);
        yield return null;yield return null;
        Up();
        Check(!GridInventoryUI.Instance.IsOpen,"Bag closed");
        var runner=Climb(tower,keyboard,Shot);
        while(runner.MoveNext()) yield return runner.Current;
        var cert=FindAnyObjectByType<GraduationCertificateUI>();
        Check(cert && Time.timeScale==0 && GameObject.Find("Hang").GetComponent<TMPro.TMP_Text>().text==cert.Rank(tower.elapsedTime,tower.damageTakenCount),"Graduate");
        foreach(var label in cert.GetComponentsInChildren<TMPro.TMP_Text>())
            Check(!label.isTextOverflowing,"Text "+label.name);
        Shot("Diploma");
        yield return new WaitForSecondsRealtime(.6f);
        Check(cert.Rank(190,4)=="A" && cert.Rank(301,1)=="B","Ranks");
        Press("Thi lai");
        yield return null; yield return null;
        tower=FindAnyObjectByType<TowerAscentManager>();
        Check(tower && tower.currentFloor==1 && tower.enemiesDefeated==0 && Time.timeScale==1,"Replay");
        GameObject.Find("Player").GetComponent<Health>().TakeDamage(new DamageInfo{Amount=10000});
        yield return new WaitForSecondsRealtime(.5f);
        Check(GameManager.Instance.IsPausedOrEnded,"Defeat");
        GameManager.Instance.RestartGame();
        yield return null; yield return null;
        cert=FindAnyObjectByType<GraduationCertificateUI>(FindObjectsInactive.Include);
        cert.Show(220,15,6);
        Press("Ve menu");
        yield return null; yield return null;
        Check(menu.IsOpen && DungeonRun.Current && !FindAnyObjectByType<TowerAscentManager>(),"Return");
        modes.forceUnlockTowerForDemo=false;
        TowerAscentManager.UnlockTowerMode();
        Press("Btn_Vượt Tháp");
        yield return null; yield return null;
        Check(FindAnyObjectByType<TowerAscentManager>() && !menu.IsOpen,"Unlocked entry");
    }

    // Chi dieu khien bang phim ao khi leo. Khong dich chuyen hay sua van toc nhan vat.
    IEnumerator Climb(TowerAscentManager tower, Keyboard keyboard, System.Action<string> capture)
    {
        var steps=tower.course.steps;
        deadline=Time.realtimeSinceStartup+165;
        var rb=GameObject.Find("Player").GetComponent<Rigidbody2D>();
        keyboard.MakeCurrent();
        void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        Keys();
        yield return new WaitForSecondsRealtime(.35f);
        bool testedFall=false, testedFire=false;
        int prev=-1;
        int attempts=0;
        while(!tower.AtTop)
        {
            int i=steps.FindIndex(p=>p.y==tower.Landed);
            var a=steps[i];
            if(i==prev) attempts++; else attempts=0;
            prev=i;
            var b=steps[i+1];
            if(attempts==3) capture?.Invoke("Stuck"+a.y);
            Check(attempts<5,"Jump "+a.y+" x="+tower.X.ToString("F2")+" y="+tower.Feet.ToString("F2"));
            if(capture!=null && attempts==0 && a.y is 6 or 30 or 51 or 81 or 102 or 111)
                capture("Climb"+a.y);
            if(capture!=null && a.y==24 && !testedFall)
            {
                testedFall=true;
                int hits=tower.damageTakenCount;
                Keys(Key.A);
                while(tower.damageTakenCount==hits) yield return null;
                Keys();
                yield return new WaitForSecondsRealtime(.5f);
                Check(tower.Landed==24 && tower.OnPlatform && tower.currentFloor==2,"Checkpoint fall");
                continue;
            }
            if(capture!=null && a.y==102 && !testedFire)
            {
                testedFire=true;
                int hits=tower.damageTakenCount;
                while(tower.damageTakenCount==hits) yield return null;
                yield return new WaitForSecondsRealtime(.5f);
                Check(tower.Landed==96 && tower.currentFloor==5 && tower.OnPlatform,"Lava recovery");
                continue;
            }
            bool wall=a.kind==TowerCourse.Type.Wall;
            bool spirit=a.kind==TowerCourse.Type.Spirit;
            bool dash=a.kind==TowerCourse.Type.Dash;
            if(a.y==63 || a.y==51)
            {
                float jet=a.y==63?65:54;
                while(Mathf.Repeat(Time.timeSinceLevelLoad+jet,3.6f)>1.35f) yield return null;
            }
            float start=Time.time;
            bool released=false, used=false;
            while(Time.time-start<2.1f && tower.Landed==a.y && !tower.AtTop)
            {
                float dt=Time.time-start;
                float delta=b.x-tower.X;
                float dy=tower.Feet-a.y;
                if (wall && !used)
                {
                    if(dt>.32f) released=true;
                    if(released && Mathf.Abs(tower.X)>9.5f && dt>.37f) used=true;
                    else delta=Mathf.Sign(a.x)*12-tower.X;
                }
                Key dir=delta>0 ? Key.D : Key.A;
                if (dash && !used && dy>3.3f)
                {
                    Keys(dir,Key.LeftShift);
                    used=true;
                }
                else if (spirit && !used && dy>2.95f && Mathf.Abs(delta)<1.8f)
                {
                    Keys(Key.J,Key.S);
                    used=true;
                }
                else if (wall && released && !used) Keys(dir);
                else if (Mathf.Abs(delta)>.38f) Keys(Key.Space,dir);
                else Keys(Key.Space);
                yield return null;
                if(dt>.6f && Mathf.Abs(rb.linearVelocity.y)<.01f && tower.OnPlatform) break;
            }
            Keys();
            yield return new WaitForSecondsRealtime(tower.Landed<a.y?.48f:.13f);
        }
        Check(tower.currentFloor==5 && tower.Feet>=119.9f && tower.enemiesDefeated>=3,"Summit");
        capture?.Invoke("Summit");
        while (!FindAnyObjectByType<GraduationCertificateUI>()) yield return null;
    }

    IEnumerator Test()
    {
        var args = System.Environment.GetCommandLineArgs();
        bool guest = args.Contains("-waveGuest"), host = args.Contains("-waveHost");
        bool online = guest || host;
        role = guest ? "Guest" : host ? "Host" : "Solo";
        Application.runInBackground = true;
        Application.targetFrameRate = 60;
        deadline = Time.realtimeSinceStartup + 75;
        yield return new WaitForSecondsRealtime(1);
        var menu = MainMenuUI.Instance;
        var net = P2PNetworkManager.Instance;
        Check(menu && menu.IsOpen && DungeonRun.Current,"Menu");
        if (online)
        {
            menu.SendMessage("OnCoopClicked");
            yield return null;
            menu.SendMessage(host ? "OnHostCoopClicked" : "OnJoinCoopClicked");
            while (!net.Peers.Values.Any(p => p.Avatar)) yield return null;
            Check(net.IsOnline && net.IsHost == host && !menu.IsOpen, "UDP");
        }
        else menu.HideMenuAndStartGame();
        var testInput = Instantiate(InputSystem.settings);
        testInput.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        testInput.updateMode = InputSettings.UpdateMode.ProcessEventsInDynamicUpdate;
        InputSystem.settings = testInput;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.EnableDevice(keyboard);
        for (int i = 0; i < 5; i++)
        {
            deadline = Time.realtimeSinceStartup + 50;
            while (DungeonRun.Floor != i || !DungeonRun.Current || DungeonRun.Current.Loading) yield return null;
            yield return new WaitForSecondsRealtime(1);
            var map = DungeonRun.Current;
            var player = map.hero;
            var bag = player.GetComponent<PlayerInventory>();
            player.GetComponent<Health>().SetInvincible(60);
            Check(map.Remaining == 16 && map.guards.Count(g => g.gameObject.activeSelf) == 7 &&
                map.arena.Phase == 0 && !map.exit.gameObject.activeSelf && RestHall.Power == i, $"Floor {i+1} remaining={map.Remaining} phase={map.arena.Phase} power={RestHall.Power} x={player.transform.position.x}");
            if (online) Check(net.Peers.Values.Any(p => p.Avatar) && map.guards.All(g => g.GetComponent<NetworkEnemyTag>()), "Net IDs");
            Check(map.guards[0].Max == 40 + 4*i && map.guards[4].Max == 90 + 9*i, "Base HP");
            var front = map.transform.Find("Cua vao").gameObject;
            var back = map.transform.Find("Cua ra").gameObject;
            Check(!front.activeSelf && back.activeSelf && back.GetComponentInChildren<SpriteRenderer>(), "Gate sprite");
            void Kill(Health unit) => unit.TakeDamage(new DamageInfo {Source=player.gameObject,Amount=9999});
            if (guest) player.transform.position = new Vector3(8,2);
            if (host) while (!net.Peers.Values.Any(p => p.Avatar && Mathf.Abs(p.Avatar.transform.position.x - 8) < .2f)) yield return null;
            if (!guest)
            {
                for (int k = 0; k < 7; k++) Kill(map.guards[k]);
            }
            while (map.Remaining > 9) yield return null;
            int coins = bag.Coins;
            if (!guest || i == 1) player.transform.position = new Vector3(101, DungeonRun.Elevation(101)+1);
            for (int wave = 1; wave <= 3; wave++)
            {
                while (map.arena.Phase < wave*2) yield return null;
                if (guest && wave == 1 && i != 1)
                {
                    Check(!front.activeSelf, "Late entrance");
                    player.transform.position = new Vector3(101, DungeonRun.Elevation(101)+1);
                }
                yield return null;
                yield return null;
                int start = 7 + (wave-1)*3;
                var first = map.guards[start];
                Check(map.arena.Phase == 2*wave && front.activeSelf && back.activeSelf && !map.lord.gameObject.activeSelf &&
                    map.guards.Count(g => g && g.Current > 0 && g.gameObject.activeSelf) == 3, "Wave " + wave);
                Check(map.guards[start+1].GetComponent<EnemyStatsApplier>().IsElite == (wave==3) &&
                    map.guards[start+2].GetComponent<NightGuard>().Archer == (wave==2), "Lineup");
                if (wave == 1)
                {
                    if (!host)
                    {
                        player.transform.position = first.transform.position - Vector3.right*.75f;
                        yield return new WaitForFixedUpdate();
                        player.GetComponent<MeleeAttack>().SendMessage("Attack");
                    }
                    while (first && first.Current == first.Max) yield return null;
                    Check(!first || first.Current < first.Max, "Melee sync");
                }
                yield return new WaitForSecondsRealtime(.85f);
                if (!guest)
                    for (int k=start; k<start+3; k++)
                        if (map.guards[k] && map.guards[k].Current > 0) Kill(map.guards[k]);
            }
            while (!map.lord || !map.lord.gameObject.activeInHierarchy) yield return null;
            var hp = map.lord.GetComponent<Health>();
            Check(map.Remaining == 0 && map.arena.Cleared && !front.activeSelf && !back.activeSelf &&
                bag.Coins >= coins+10+i*2 && !map.exit.gameObject.activeSelf, "Arena reward");
            Check(hp.Max == 270+45*i && hp.GetComponent<EnemyStatsApplier>().profile.name == "Boss", "Boss " + hp.Max);
            if (!guest)
            {
                yield return new WaitForSecondsRealtime(.75f);
                hp.TakeDamage(new DamageInfo{Source=player.gameObject, Amount=20});
            }
            while (hp && hp.Current == hp.Max) yield return null;
            Check(hp && hp.Current == hp.Max-20,"Boss HP");
            if (!guest)
            {
                yield return new WaitForSecondsRealtime(.75f);
                Kill(hp);
            }
            while (!map.exit.gameObject.activeSelf) yield return null;
            int carry=bag.Coins;
            if (!guest)
            {
                yield return new WaitForSecondsRealtime(.55f);
                player.transform.position = map.exit.transform.position;
                if(i==4)
                {
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                    yield return null; yield return null;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                }
                else map.Enter();
            }
            if(i==4)
            {
                while(!TowerAscentManager.Active || TowerAscentManager.Active.course==null) yield return null;
                Check(GameObject.Find("Player").GetComponent<PlayerInventory>().Coins==carry,"Tower coins");
                break;
            }
            while (!RestHall.Active) yield return null;
            Check(Time.timeScale == 0, "Hall");
            yield return null;
            for (int k = 0; k < 2; k++)
            {
                keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.I));
                yield return null; yield return null;
                Check(GridInventoryUI.Instance.IsOpen == (k==0), $"Book {k} enabled={keyboard.enabled} pressed={keyboard.iKey.isPressed} current={Keyboard.current==keyboard} paused={GameManager.Instance.IsPausedOrEnded}");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
            }
            bag.AddCoins(100);
            map.hall.Use(.3f);
            Check(RestHall.Power == i+1, "Upgrade");
            if (guest) yield return new WaitForSecondsRealtime(.65f);
            map.hall.Use(.9f);
            if (i < 4) while (map) yield return null;
        }
        Check(RestHall.Power==4,"Kept upgrades");
        Check(!RestHall.Active && !FindAnyObjectByType<GraduationCertificateUI>() && !GameManager.Instance.IsPausedOrEnded,"Tower portal");
        var climb=Climb(TowerAscentManager.Active,keyboard,null);
        while(climb.MoveNext()) yield return climb.Current;
        Check(!online || net.IsOnline && net.Peers.Count>0,"Team victory");
        Check(TowerAscentManager.IsUnlocked,"Tower unlock");
    }
}
#endif
