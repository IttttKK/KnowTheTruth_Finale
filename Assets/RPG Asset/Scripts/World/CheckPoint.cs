using UnityEngine;

// กด E ที่จุดเช็คพอยท์: บันทึกจุดเกิดใหม่ + เซฟเกมอัตโนมัติ
// เดินเข้าใกล้จะมีป้าย "[E] ..." ลอยขึ้นมา (InteractPromptUI บน Player)
public class CheckPoint : Identity, IInteractable, IInteractPrompt
{
    [SerializeField] private string promptText = "[E] Activate Checkpoint";

    private bool used;

    public string InteractPrompt => used ? null : promptText;

    public void Use(Player player)
    {
        if (used) return;
        used = true;

        GameManager.Instance?.SetCheckPoint(transform.position);
        bool saved = GameManager.Instance != null && GameManager.Instance.SaveGame();

        FloatingText.Spawn(player.transform.position + Vector3.up * 2.6f,
            saved ? "Checkpoint reached" : "Checkpoint", new Color(0.4f, 0.9f, 1f), 5f, 1.4f);

        Destroy(gameObject, 1f);
    }
}
