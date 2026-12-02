using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// เมนูพัก (กด Esc) + ปุ่มหลังจบเกม (ชนะ/แพ้) — สร้าง UI ด้วยโค้ด GameManager สร้างคอมโพเนนต์นี้ให้เอง
public class GameMenu : MonoBehaviour
{
    public static GameMenu Instance { get; private set; }

    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private GameObject pauseRoot;
    private GameObject endRoot;
    private GameObject endDim;
    private TMP_Text endTitle;
    private TMP_Text pauseMessage;
    private Button loadButton;
    private Button endLoadButton;
    private bool pauseOpen;

    private void Awake()
    {
        Instance = this;
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("GameMenuCanvas", 200);
        canvas.transform.SetParent(transform, false);

        // --- เมนูพัก ---
        pauseRoot = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Pause", RuntimeUI.DimColor).gameObject;
        RectTransform panel = RuntimeUI.CreateWindow(pauseRoot.transform, "Panel", new Vector2(480f, 690f));
        RuntimeUI.AddVerticalLayout(panel, 14f, 26f);

        RuntimeUI.CreateText(panel, "PAUSED", 52, TextAlignmentOptions.Center, RuntimeUI.Gold, 80f);
        RuntimeUI.CreateButton(panel, "Resume", ClosePause);
        RuntimeUI.CreateButton(panel, "Save Game", OnSaveClicked);
        loadButton = RuntimeUI.CreateButton(panel, "Load Last Save", OnLoadClicked);
        RuntimeUI.CreateButton(panel, "Settings", SettingsPanel.Show);
        RuntimeUI.CreateButton(panel, "Main Menu", GoToMainMenu);
        RuntimeUI.CreateButton(panel, "Quit", QuitGame);
        pauseMessage = RuntimeUI.CreateText(panel, "", 24, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.5f), 36f);
        pauseRoot.SetActive(false);

        // --- หน้าจบเกมสำรอง: ใช้เมื่อยังไม่ได้ใส่ Win/Lose Panel ใน UIManager ---
        endDim = RuntimeUI.CreateFullScreenPanel(canvas.transform, "EndDim", RuntimeUI.DimColor).gameObject;
        RectTransform titleRect = RuntimeUI.CreateRect(endDim.transform, "EndTitle", new Vector2(0f, 0.5f), new Vector2(1f, 0.75f));
        endTitle = RuntimeUI.CreateFilledText(titleRect, "", 110, TextAlignmentOptions.Center, RuntimeUI.Gold);
        endDim.SetActive(false);

        // --- ปุ่มหลังจบเกม (วางด้านล่างกลางจอ ไม่ทับข้อความ Win/Lose เดิม) ---
        RectTransform endPanel = RuntimeUI.CreateRect(canvas.transform, "EndButtons", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        endPanel.pivot = new Vector2(0.5f, 0f);
        endPanel.sizeDelta = new Vector2(1000f, 90f);
        endPanel.anchoredPosition = new Vector2(0f, 90f);
        RuntimeUI.AddHorizontalLayout(endPanel, 20f, 0f);
        RuntimeUI.CreateButton(endPanel, "Play Again", PlayAgain);
        endLoadButton = RuntimeUI.CreateButton(endPanel, "Continue from Save", OnLoadClicked);
        RuntimeUI.CreateButton(endPanel, "Main Menu", GoToMainMenu);
        endRoot = endPanel.gameObject;
        endRoot.SetActive(false);
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (SettingsPanel.IsOpen || SettingsPanel.LastCloseFrame == Time.frameCount) return; // Esc นี้ใช้ปิดหน้าตั้งค่าไปแล้ว

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.IsGameEnded) return;

        if (pauseOpen)
        {
            ClosePause();
        }
        else if (!gm.IsModalOpen && Time.frameCount != gm.LastModalCloseFrame)
        {
            OpenPause();
        }
    }

    private void OpenPause()
    {
        pauseOpen = true;
        pauseMessage.text = "";
        loadButton.interactable = SaveSystem.HasSave;
        pauseRoot.SetActive(true);
        GameManager.Instance?.OpenModal();
    }

    private void ClosePause()
    {
        if (!pauseOpen) return;
        pauseOpen = false;
        pauseRoot.SetActive(false);
        GameManager.Instance?.CloseModal();
    }

    // GameManager เรียกตอนชนะ/แพ้
    // - ยังไม่ใส่ Panel ใน UIManager → โชว์หน้าจอสำรอง (YOU WIN / GAME OVER) + ปุ่ม
    // - ใส่ Panel แล้วแต่ไม่มีปุ่มในนั้น → โชว์ Panel ของคุณ + ปุ่มที่สร้างให้ (ล่างกลางจอ)
    // - Panel มีปุ่มของคุณเองแล้ว → ไม่สร้างปุ่มซ้อน (ผูกปุ่มกับ EndPanelButtons)
    public void ShowEndScreen(bool won)
    {
        UIManager ui = UIManager.Instance;
        GameObject custom = ui != null ? (won ? ui.WinPanel : ui.LosePanel) : null;
        bool customHasButtons = custom != null && custom.GetComponentInChildren<Button>(true) != null;

        if (custom == null)
        {
            endTitle.text = won ? "YOU WIN!" : "GAME OVER";
            endTitle.color = won ? RuntimeUI.Gold : new Color(1f, 0.35f, 0.3f);
            endDim.SetActive(true);
        }

        endLoadButton.interactable = SaveSystem.HasSave;
        endRoot.SetActive(!customHasButtons);
    }

    private void OnSaveClicked()
    {
        bool saved = GameManager.Instance != null && GameManager.Instance.SaveGame();
        pauseMessage.text = saved ? "Game saved!" : "Can't save right now";
        loadButton.interactable = SaveSystem.HasSave;
    }

    private void OnLoadClicked()
    {
        ContinueFromSave();
    }

    // ปุ่มจบเกม (ใช้จาก EndPanelButtons ได้)
    public static void ContinueFromSave()
    {
        if (!SaveSystem.HasSave) return;
        SaveSystem.PendingLoad = true;
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void PlayAgain()
    {
        SaveSystem.PendingLoad = false;
        LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void GoToMainMenu()
    {
        SaveSystem.PendingLoad = false;
        LoadScene(Instance != null ? Instance.mainMenuSceneName : "MainMenu");
    }

    public static void LoadScene(string sceneName)
    {
        Time.timeScale = 1f; // กันค้างโหมดหยุดเวลาข้ามซีน
        SceneManager.LoadScene(sceneName);
    }

    public static void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
