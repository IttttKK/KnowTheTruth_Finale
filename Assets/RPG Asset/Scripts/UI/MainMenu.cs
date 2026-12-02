using TMPro;
using UnityEngine;
using UnityEngine.UI;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

// เมนูหลัก: วางสคริปต์นี้บน GameObject ในซีน MainMenu (ต้องเพิ่มซีนใน Build Settings, MainMenu = index 0)
//
// จัดวาง UI เอง (แนะนำ):
//   1) คลิกขวาที่หัวคอมโพเนนต์ MainMenu ใน Inspector > "Create Editable UI" → ได้ Canvas + ปุ่มครบชุดในซีน
//      (หรือสร้าง Canvas / Button เองทั้งหมดก็ได้)
//   2) ย้าย/ย่อขยาย/เปลี่ยนสี/ใส่รูปพื้นหลัง/ฟอนต์ ได้อิสระใน Editor
//   3) ลากปุ่มใส่ช่อง Continue / New Game / Quit (และ Settings ถ้ามี) ในคอมโพเนนต์นี้
//      ไม่ต้องตั้ง OnClick ของปุ่มเอง สคริปต์ผูกให้ตอนเริ่มเกม (ถ้าตั้งเองด้วยจะทำงานซ้ำ 2 ครั้ง)
// ไม่ใส่ปุ่มเลยสักปุ่ม = สร้างเมนูด้วยโค้ดแบบเดิมให้อัตโนมัติ
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameTitle = "MY RPG";
    [SerializeField] private string gameSceneName = "Game";

    [Header("UI ที่จัดวางเอง (ปุ่มที่ไม่ใส่ = ไม่มีปุ่มนั้น)")]
    [SerializeField] private Button continueButton;
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button quitButton;
    [Tooltip("(ไม่บังคับ) ปุ่ม Settings: ถ้าใส่ Settings Window ด้วย = เปิดหน้าต่างที่ทำเอง, ไม่ใส่ = เปิดหน้าต่างปรับเสียงแบบโค้ด (SettingsPanel)")]
    [SerializeField] private Button settingsButton;
    [Tooltip("(ไม่บังคับ) หน้าต่าง Settings ที่ทำเอง (ใส่ VolumeSliders ไว้ในนั้นเพื่อปรับเสียง): ปุ่ม Settings จะสลับเปิด/ปิด GameObject นี้ ปุ่ม Close ให้ตั้ง OnClick → MainMenu.CloseSettings / กด Esc ก็ปิดได้")]
    [SerializeField] private GameObject settingsWindow;
    [Tooltip("(ไม่บังคับ) ข้อความชื่อเกม: ใส่แล้วจะถูกเปลี่ยนเป็น Game Title ด้านบน ไม่ใส่ = ใช้ข้อความที่พิมพ์ไว้ใน Editor")]
    [SerializeField] private TMP_Text titleText;

    [Header("ข้อความ")]
    [SerializeField] private string overwriteConfirmText = "Overwrite save? Click again";
    [Tooltip("ปิด = ซ่อนปุ่ม Continue เมื่อไม่มีเซฟ, เปิด = แสดงแต่กดไม่ได้")]
    [SerializeField] private bool showContinueWhenNoSave = true;

    private bool confirmNewGame;
    private string newGameOriginalLabel;

    private bool HasManualUI => continueButton != null || newGameButton != null || quitButton != null || settingsButton != null;

    private void Start()
    {
        Time.timeScale = 1f;

        if (!HasManualUI)
        {
            BuildDefaultUI();
            return;
        }

        RuntimeUI.EnsureEventSystem(); // กันลืมใส่ EventSystem ในซีน (ไม่มีแล้วกดปุ่มไม่ได้)
        if (titleText != null) titleText.text = gameTitle;

        Hook(continueButton, OnContinue);
        Hook(newGameButton, OnNewGame);
        Hook(quitButton, GameMenu.QuitGame);
        Hook(settingsButton, ToggleSettings);

        if (continueButton != null)
        {
            bool hasSave = SaveSystem.HasSave;
            continueButton.interactable = hasSave;
            if (!hasSave && !showContinueWhenNoSave) continueButton.gameObject.SetActive(false);
        }

        if (newGameButton != null)
        {
            TMP_Text label = newGameButton.GetComponentInChildren<TMP_Text>(true);
            newGameOriginalLabel = label != null ? label.text : "New Game";
        }

        if (settingsWindow != null) settingsWindow.SetActive(false);
    }

    private static void Hook(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button == null) return;
        button.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick));
        button.onClick.AddListener(action);
    }

    // ---------- ปุ่ม ----------

    private void OnContinue()
    {
        SaveData data = SaveSystem.Load();
        string scene = (data != null && !string.IsNullOrEmpty(data.sceneName)) ? data.sceneName : gameSceneName;

        SaveSystem.PendingLoad = true;
        GameMenu.LoadScene(scene);
    }

    private void OnNewGame()
    {
        // มีเซฟอยู่แล้ว: กดครั้งแรกเพื่อยืนยันก่อนทับ
        if (SaveSystem.HasSave && !confirmNewGame)
        {
            confirmNewGame = true;
            if (newGameButton != null) RuntimeUI.SetButtonLabel(newGameButton, overwriteConfirmText);
            return;
        }

        SaveSystem.Delete();
        SaveSystem.PendingLoad = false;
        LockedDoor.ClearUnlocked();
        WarpPillar.ClearActivated();
        ItemPickup.ClearCollected();
        GameMenu.LoadScene(gameSceneName);
    }

    private void ToggleSettings()
    {
        if (settingsWindow == null)
        {
            SettingsPanel.Show(); // ไม่ได้ทำหน้าต่างเอง → ใช้หน้าต่างปรับเสียงแบบโค้ด
            return;
        }
        settingsWindow.SetActive(!settingsWindow.activeSelf);
        CancelNewGameConfirm();
    }

    private void Update()
    {
        if (settingsWindow != null && settingsWindow.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseSettings();
    }

    // ใช้กับปุ่ม Close ในหน้าต่าง Settings (ตั้ง OnClick เองใน Inspector)
    public void CloseSettings()
    {
        if (settingsWindow != null) settingsWindow.SetActive(false);
    }

    private void CancelNewGameConfirm()
    {
        if (!confirmNewGame || newGameButton == null) return;
        confirmNewGame = false;
        RuntimeUI.SetButtonLabel(newGameButton, newGameOriginalLabel);
    }

    // ---------- เมนูแบบโค้ด (ใช้เมื่อไม่ได้ใส่ปุ่มเอง) ----------

    private void BuildDefaultUI()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
        RectTransform background = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Background", new Color(0.05f, 0.07f, 0.12f, 1f));
        RectTransform panel = RuntimeUI.CreatePanel(background, "Panel", new Vector2(520f, 640f), new Color(0f, 0f, 0f, 0f));
        RuntimeUI.AddVerticalLayout(panel, 18f, 20f);

        RuntimeUI.CreateText(panel, gameTitle, 84, TextAlignmentOptions.Center, RuntimeUI.Gold, 150f);

        continueButton = RuntimeUI.CreateButton(panel, "Continue", OnContinue, 64f, 30f);
        continueButton.interactable = SaveSystem.HasSave;

        newGameButton = RuntimeUI.CreateButton(panel, "New Game", OnNewGame, 64f, 30f);
        newGameOriginalLabel = "New Game";
        settingsButton = RuntimeUI.CreateButton(panel, "Settings", SettingsPanel.Show, 64f, 30f);
        quitButton = RuntimeUI.CreateButton(panel, "Quit", GameMenu.QuitGame, 64f, 30f);
    }

#if UNITY_EDITOR
    // คลิกขวาที่คอมโพเนนต์ > Create Editable UI : สร้างเมนูเป็น GameObject จริงในซีน แล้วผูกช่องให้ครบ จากนั้นจัดวางเองได้เลย
    private static Slider CreateVolumeRow(Transform parent, string label, float value, out TMP_Text valueText)
    {
        RectTransform row = RuntimeUI.CreateRect(parent, label + "Row", Vector2.zero, Vector2.one);
        RuntimeUI.AddHorizontalLayout(row, 16f, 0f);
        RuntimeUI.AddLayoutElement(row.gameObject, 56f);

        TMP_Text nameText = RuntimeUI.CreateText(row, label, 28, TextAlignmentOptions.Left);
        nameText.name = label + "Label";
        RuntimeUI.AddLayoutElement(nameText.gameObject).preferredWidth = 160f;

        Slider slider = RuntimeUI.CreateSlider(row, 40f, value, null);
        slider.name = label + "Slider";
        slider.GetComponent<LayoutElement>().flexibleWidth = 20f;

        valueText = RuntimeUI.CreateText(row, Mathf.RoundToInt(value * 100f) + "%", 28, TextAlignmentOptions.Right);
        valueText.name = label + "Value";
        RuntimeUI.AddLayoutElement(valueText.gameObject).preferredWidth = 90f;
        return slider;
    }

    [ContextMenu("Create Editable UI")]
    private void CreateEditableUI()
    {
        if (HasManualUI &&
            !EditorUtility.DisplayDialog("Main Menu", "มีปุ่มผูกไว้แล้ว ต้องการสร้างชุดใหม่ทับการผูกเดิมหรือไม่?\n(UI เดิมในซีนจะไม่ถูกลบ)", "สร้างใหม่", "ยกเลิก"))
            return;

        Canvas canvas = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
        Undo.RegisterCreatedObjectUndo(canvas.gameObject, "Create Main Menu UI");

        RectTransform background = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Background", new Color(0.05f, 0.07f, 0.12f, 1f));

        // ชื่อเกม: ชิดบน
        TextMeshProUGUI title = RuntimeUI.CreateText(background, gameTitle, 96, TextAlignmentOptions.Center, new Color(1f, 0.84f, 0.3f));
        title.name = "Title";
        RectTransform titleRect = title.rectTransform;
        titleRect.anchorMin = new Vector2(0.5f, 1f);
        titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 1f);
        titleRect.sizeDelta = new Vector2(1200f, 180f);
        titleRect.anchoredPosition = new Vector2(0f, -140f);

        // กลุ่มปุ่ม: กลางจอค่อนล่าง (มี Vertical Layout จัดเรียงให้ อยากวางอิสระก็ลบ Layout ทิ้งได้)
        RectTransform buttons = RuntimeUI.CreateRect(background, "Buttons", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        buttons.pivot = new Vector2(0.5f, 1f);
        buttons.sizeDelta = new Vector2(440f, 380f);
        buttons.anchoredPosition = new Vector2(0f, -20f);
        RuntimeUI.AddVerticalLayout(buttons, 18f, 0f);

        Button cont = RuntimeUI.CreateButton(buttons, "Continue", null, 64f, 30f); cont.name = "ContinueButton";
        Button newGame = RuntimeUI.CreateButton(buttons, "New Game", null, 64f, 30f); newGame.name = "NewGameButton";
        Button settings = RuntimeUI.CreateButton(buttons, "Settings", null, 64f, 30f); settings.name = "SettingsButton";
        Button quit = RuntimeUI.CreateButton(buttons, "Quit", null, 64f, 30f); quit.name = "QuitButton";

        // หน้าต่าง Settings ตัวอย่าง (ว่าง ใส่ของเองได้) + ปุ่ม Close ที่ผูก CloseSettings ไว้แล้ว
        RectTransform window = RuntimeUI.CreatePanel(background, "SettingsWindow", new Vector2(720f, 520f), new Color(0.09f, 0.11f, 0.16f, 0.97f));
        TextMeshProUGUI windowTitle = RuntimeUI.CreateText(window, "Settings", 44, TextAlignmentOptions.Center);
        RectTransform wt = windowTitle.rectTransform;
        wt.anchorMin = new Vector2(0f, 1f); wt.anchorMax = new Vector2(1f, 1f); wt.pivot = new Vector2(0.5f, 1f);
        wt.sizeDelta = new Vector2(0f, 80f); wt.anchoredPosition = new Vector2(0f, -10f);

        // แถวปรับเสียง: ชื่อ | Slider | %  (จัดตำแหน่งเองได้ทุกชิ้น)
        RectTransform rows = RuntimeUI.CreateRect(window, "VolumeRows", new Vector2(0f, 0f), new Vector2(1f, 1f));
        rows.offsetMin = new Vector2(40f, 160f);
        rows.offsetMax = new Vector2(-40f, -100f);
        RuntimeUI.AddVerticalLayout(rows, 14f, 0f);
        Slider master = CreateVolumeRow(rows, "Master", VolumeSettings.MasterVolume, out TMP_Text masterText);
        Slider music = CreateVolumeRow(rows, "Music", VolumeSettings.MusicVolume, out TMP_Text musicText);
        Slider sfx = CreateVolumeRow(rows, "Sound FX", VolumeSettings.SfxVolume, out TMP_Text sfxText);

        Button reset = RuntimeUI.CreateButton(window, "Reset to Default", null, 50f, 24f); reset.name = "ResetButton";
        RectTransform resetRect = (RectTransform)reset.transform;
        resetRect.anchorMin = new Vector2(0.5f, 0f); resetRect.anchorMax = new Vector2(0.5f, 0f); resetRect.pivot = new Vector2(0.5f, 0f);
        resetRect.sizeDelta = new Vector2(300f, 50f); resetRect.anchoredPosition = new Vector2(0f, 92f);

        VolumeSliders volume = window.gameObject.AddComponent<VolumeSliders>();
        volume.EditorAssign(master, music, sfx, masterText, musicText, sfxText, reset);

        Button close = RuntimeUI.CreateButton(window, "Close", null, 56f, 26f); close.name = "CloseButton";
        RectTransform closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = new Vector2(0.5f, 0f); closeRect.anchorMax = new Vector2(0.5f, 0f); closeRect.pivot = new Vector2(0.5f, 0f);
        closeRect.sizeDelta = new Vector2(220f, 56f); closeRect.anchoredPosition = new Vector2(0f, 24f);
        UnityEditor.Events.UnityEventTools.AddPersistentListener(close.onClick, CloseSettings);
        window.gameObject.SetActive(false);

        Undo.RecordObject(this, "Assign Main Menu UI");
        continueButton = cont;
        newGameButton = newGame;
        settingsButton = settings;
        quitButton = quit;
        settingsWindow = window.gameObject;
        titleText = title;
        EditorUtility.SetDirty(this);
        EditorSceneManager.MarkSceneDirty(gameObject.scene);

        Selection.activeGameObject = background.gameObject;
        Debug.Log("MainMenu: created editable UI under 'MainMenuCanvas'. Move/restyle it freely, then save the scene.");
    }
#endif
}
