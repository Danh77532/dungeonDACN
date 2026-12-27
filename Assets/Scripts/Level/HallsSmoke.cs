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
            Check(map.Remaining==9 && !map.exit.gameObject.activeSelf,"Khoa cong");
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
            foreach(var guard in map.guards) guard.TakeDamage(new DamageInfo{Source=map.hero.gameObject,Amount=9999});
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