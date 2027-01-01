using DungeonDACN.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class MainMenuManager : MonoBehaviour
{
    internal const string Campaign = "Level_01_GOTY";
    internal const string Story = "StoryIntro";
    internal const string Tower = "TowerHardMode";

    [Header("Cho phep giang vien thu thap ngay")]
    public bool forceUnlockTowerForDemo = true;

    internal bool CanEnterTower => forceUnlockTowerForDemo || TowerAscentManager.IsUnlocked;

    internal const string FirstRoom = "FirstRoom";

    public void StartFirstRoom()
    {
        var menu = MainMenuUI.Instance;
        if (!menu) return;
        if (!Application.CanStreamedLevelBeLoaded(FirstRoom) ||
            !Application.CanStreamedLevelBeLoaded(RealmLayout.Scenes[0]))
        {
            menu.ShowStatus("Thiếu FirstRoom hoặc Map 01 trong Build Profiles.");
            return;
        }
        DungeonRun.ResetCampaign();
        CheckpointShrine.ForgetSpawn();
        DungeonDACN.UI.SaveSlotUI.ResetRunForNewGame();
        menu.HideMenuAndStartGame();
        Load(FirstRoom);
    }

    public void StartTowerHardMode()
    {
        var menu = MainMenuUI.Instance;
        if (!menu) return;
        if (!CanEnterTower)
        {
            menu.ShowStatus("Hạ Boss khu vực 5 để mở Tháp.");
            return;
        }
        if (!Application.CanStreamedLevelBeLoaded(Tower))
        {
            menu.ShowStatus("Thiếu TowerHardMode trong Build Profiles.");
            return;
        }
        TowerAscentManager.Carry(null);
        menu.HideMenuAndStartGame();
        Load(Tower);
    }

    internal static void Load(string scene, System.Action onMidFade = null)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneFader.LoadScene(scene, 0.35f, onMidFade);
    }

    internal static void ReturnToMenu()
    {
        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net && net.IsOnline) net.Disconnect();
        DungeonRun.ResetCampaign();
        CheckpointShrine.ForgetSpawn();

        string menuScene = DungeonDACN.UI.MainMenuUI.MenuSceneName;
        if (Application.CanStreamedLevelBeLoaded(menuScene))
        {
            Load(menuScene, () =>
            {
                if (MainMenuUI.Instance) MainMenuUI.Instance.ShowMenu();
            });
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(Campaign))
        {
            Debug.LogError("Can them MainMenu hoac Level_01_GOTY vao Build Profiles.");
            return;
        }
        Load(Campaign, () =>
        {
            if (MainMenuUI.Instance) MainMenuUI.Instance.ShowMenu();
        });
    }
}
