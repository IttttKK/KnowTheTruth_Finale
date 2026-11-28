using TMPro;
using UnityEngine;
using UnityEngine.UI;

// เมนูหลัก: วางสคริปต์นี้บน GameObject เปล่าในซีน "MainMenu" (ซีนแยกจากซีนเกม) แล้วสร้าง UI เองด้วยโค้ด
// ต้องเพิ่มทั้งสองซีนใน File > Build Settings (MainMenu = index 0)
public class MainMenu : MonoBehaviour
{
    [SerializeField] private string gameTitle = "MY RPG";
    [SerializeField] private string gameSceneName = "Game";

    private Button newGameButton;
    private bool confirmNewGame;

    private void Start()
    {
        Time.timeScale = 1f;

        Canvas canvas = RuntimeUI.CreateCanvas("MainMenuCanvas", 0);
        RectTransform background = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Background", new Color(0.05f, 0.07f, 0.12f, 1f));
        RectTransform panel = RuntimeUI.CreatePanel(background, "Panel", new Vector2(520f, 560f), new Color(0f, 0f, 0f, 0f));
        RuntimeUI.AddVerticalLayout(panel, 18f, 20f);

        RuntimeUI.CreateText(panel, gameTitle, 84, TextAlignmentOptions.Center, RuntimeUI.Gold, 150f);

        Button continueButton = RuntimeUI.CreateButton(panel, "Continue", OnContinue, 64f, 30f);
        continueButton.interactable = SaveSystem.HasSave;

        newGameButton = RuntimeUI.CreateButton(panel, "New Game", OnNewGame, 64f, 30f);
        RuntimeUI.CreateButton(panel, "Quit", GameMenu.QuitGame, 64f, 30f);
    }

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
            RuntimeUI.SetButtonLabel(newGameButton, "Overwrite save? Click again");
            return;
        }

        SaveSystem.Delete();
        SaveSystem.PendingLoad = false;
        GameMenu.LoadScene(gameSceneName);
    }
}
