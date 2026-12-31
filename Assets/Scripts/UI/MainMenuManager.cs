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

    internal static void Load(string scene)
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        SceneManager.LoadScene(scene);
    }

    internal static void ReturnToMenu()
    {
        if (!Application.CanStreamedLevelBeLoaded(Campaign))
        {
            Debug.LogError("Can them Level_01_GOTY vao Build Profiles.");
            return;
        }
        var net = DungeonDACN.Networking.P2PNetworkManager.Instance;
        if (net && net.IsOnline) net.Disconnect();
        DungeonRun.ResetCampaign();
        CheckpointShrine.ForgetSpawn();
        Load(Campaign);
        if (MainMenuUI.Instance) MainMenuUI.Instance.ShowMenu();
    }
}
