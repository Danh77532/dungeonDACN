using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StoryIntroController : MonoBehaviour
{
    const string SeenKey = "Academy.StoryIntro.Seen";

    [Header("Noi dung tung trang")]
    [SerializeField, TextArea(2, 4)] string[] storyLines = {
        "Sáng nay, khi cả lớp đang thử áo tốt nghiệp, tớ nhận được một phong thư niêm sáp đen.",
        "“Phù thủy tập sự, bài thi cuối của em nằm dưới lòng Học viện Pháp thuật.”",
        "Muốn mở cổng Tháp, tớ phải vượt qua năm khu hầm ngục và hạ gục những kẻ canh giữ.",
        "Trên đỉnh Tháp, một tấm chứng chỉ còn để trống tên đang chờ tớ."
    };
    [SerializeField] Sprite[] slideImages;
    [Header("Hien thi va bo qua")]
    [SerializeField] TMP_Text storyText;
    [SerializeField] CanvasGroup slideGroup;
    [SerializeField] Image slideImage;
    [SerializeField] AcademyArtwork artwork;
    [SerializeField] TMP_Text chapterTitle;
    [SerializeField] Button skipButton;
    [SerializeField, Min(1)] float typewriterSpeed = 32f;
    [SerializeField, Min(0)] float fadeSeconds = .3f;
    [Header("Chuyen canh")]
    [SerializeField] string nextSceneName = MainMenuManager.Campaign;
    [SerializeField] bool playOnlyOnce;

    int index, count;
    float shown;
    bool fadingOut, leaving;

    void Start()
    {
        if (skipButton) skipButton.onClick.AddListener(Skip);
        if (!storyText) storyText = GetComponentInChildren<TMP_Text>(true);
        DungeonDACN.UI.MainMenuUI.ApplyMenuFont(storyText);
        if (!slideGroup) slideGroup = GetComponent<CanvasGroup>();
        if (!storyText || storyLines == null || storyLines.Length == 0 ||
            (playOnlyOnce && PlayerPrefs.GetInt(SeenKey) == 1))
        {
            Finish();
            return;
        }
        DisplayLine();
    }

    void OnDestroy()
    {
        if (skipButton) skipButton.onClick.RemoveListener(Skip);
    }

    void DisplayLine()
    {
        while (index < storyLines.Length && string.IsNullOrWhiteSpace(storyLines[index])) index++;
        if (index >= storyLines.Length) { Finish(); return; }
        fadingOut = false;
        shown = 0;
        if (slideGroup) slideGroup.alpha = fadeSeconds > 0 ? 0 : 1;
        if (slideImage)
        {
            slideImage.sprite = slideImages != null && index < slideImages.Length ? slideImages[index] : null;
            slideImage.enabled = slideImage.sprite != null;
        }
        if (artwork) artwork.SetPage(index);
        if (chapterTitle)
        {
            string[] chapters = { "Lá thư niêm kín", "Lời triệu tập", "Năm phong ấn", "Đỉnh Tháp" };
            chapterTitle.text = index < chapters.Length ? chapters[index] : "Kỳ thi cuối";
        }
        storyText.text = storyLines[index];
        storyText.maxVisibleCharacters = 0;
        storyText.ForceMeshUpdate();
        count = storyText.textInfo.characterCount;
    }

    void Update()
    {
        if (leaving || !storyText || storyLines == null) return;
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) { Skip(); return; }
        bool advance = (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) ||
                       (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame);
        float dt = Time.unscaledDeltaTime;
        if (advance && !fadingOut)
        {
            if (shown < count)
            {
                shown = count;
                if (slideGroup) slideGroup.alpha = 1;
            }
            else fadingOut = true;
        }

        if (slideGroup)
            slideGroup.alpha = Mathf.MoveTowards(slideGroup.alpha, fadingOut ? 0 : 1,
                fadeSeconds > 0 ? dt / fadeSeconds : 1);
        if (fadingOut)
        {
            if (slideGroup && slideGroup.alpha > 0) return;
            index++;
            DisplayLine();
            return;
        }
        shown = Mathf.Min(count, shown + dt * Mathf.Max(1f, typewriterSpeed));
        storyText.maxVisibleCharacters = Mathf.FloorToInt(shown);
    }

    public void Skip() => Finish();

    void Finish()
    {
        if (leaving) return;
        leaving = true;
        if (string.IsNullOrWhiteSpace(nextSceneName) || nextSceneName == gameObject.scene.name ||
            !Application.CanStreamedLevelBeLoaded(nextSceneName))
        {
            Debug.LogError("Kiem tra canh tiep theo trong Build Profiles: " + nextSceneName, this);
            MainMenuManager.ReturnToMenu();
            return;
        }
        if (playOnlyOnce && PlayerPrefs.GetInt(SeenKey) != 1)
        {
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
        }
        MainMenuManager.Load(nextSceneName);
    }
}
