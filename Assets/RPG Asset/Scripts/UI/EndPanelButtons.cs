using UnityEngine;
using UnityEngine.UI;

// ใส่บน Win Panel / Lose Panel ที่ทำเองใน Canvas แล้วผูกปุ่ม:
//   Button > On Click() > ลาก Panel นี้ใส่ > เลือก EndPanelButtons > PlayAgain / ContinueFromSave / MainMenu / Quit
// ถ้าใน Panel มีปุ่มอย่างน้อย 1 ปุ่ม GameMenu จะไม่สร้างปุ่มสำรองซ้อนให้
public class EndPanelButtons : MonoBehaviour
{
    [Tooltip("(ไม่บังคับ) ปุ่ม Continue — ไม่มีเซฟ = กดไม่ได้")]
    [SerializeField] private Button continueButton;

    private void OnEnable()
    {
        if (continueButton != null) continueButton.interactable = SaveSystem.HasSave;
    }

    public void PlayAgain() => GameMenu.PlayAgain();
    public void ContinueFromSave() => GameMenu.ContinueFromSave();
    public void MainMenu() => GameMenu.GoToMainMenu();
    public void Quit() => GameMenu.QuitGame();
}
