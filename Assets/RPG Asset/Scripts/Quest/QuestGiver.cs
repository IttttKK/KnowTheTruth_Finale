using System.Collections;
using UnityEngine;

// NPC ให้ภารกิจ: วางบน NPC ที่มี Collider และอยู่บน interactableLayer ผู้เล่นกด E เพื่อคุย
// ขั้นตอน: รับภารกิจ → (ทำภารกิจ) → ภารกิจเปิด Auto Complete: ได้รางวัลทันทีที่ทำครบ / ปิด: กลับมาคุยอีกครั้งเพื่อรับรางวัล
public class QuestGiver : Identity, IInteractable, IInteractPrompt
{
    [SerializeField] private QuestSO quest;

    [Header("หายไปหลังรับเควสต์ (เฉพาะเควสต์ Auto Complete)")]
    [Tooltip("รับเควสต์แล้ว NPC หายไป (SetActive false) ใช้ได้เฉพาะเควสต์ที่ติ๊ก Auto Complete เท่านั้น\n(เควสต์แบบต้องกลับมาส่ง NPC ต้องอยู่ให้ผู้เล่นกลับมาคุย)")]
    [SerializeField] private bool disappearOnAccept = false;
    [Tooltip("(ไม่บังคับ) GameObject ที่จะปิด ไม่ใส่ = ปิด NPC นี้ทั้งก้อน")]
    [SerializeField] private GameObject disappearTarget;
    [Tooltip("รอกี่วินาทีหลังกด Accept ก่อนหายไป")]
    [SerializeField, Min(0f)] private float disappearDelay = 0.3f;
    [Tooltip("(ไม่บังคับ) Prefab เอฟเฟกต์ตอนหายไป ไม่ใส่ = วงแสงสีทองเล็กๆ")]
    [SerializeField] private GameObject disappearEffect;

    private bool hiding;

    // ใช้งานได้จริงเฉพาะเควสต์ Auto Complete
    private bool ShouldDisappear => disappearOnAccept && quest != null && quest.autoComplete;
    private GameObject DisappearObject => disappearTarget != null ? disappearTarget : gameObject;

    private void Start()
    {
        if (disappearOnAccept && quest != null && !quest.autoComplete)
        {
            Debug.LogWarning($"{name}: Disappear On Accept ใช้ได้เฉพาะเควสต์ Auto Complete — \"{quest.questTitle}\" ไม่ได้ติ๊ก Auto Complete เลยจะไม่หาย");
        }
        if (ShouldDisappear) StartCoroutine(WatchQuestManager());
    }

    // รอ QuestManager พร้อม แล้วฟัง event Changed (รับเควสต์ / โหลดเซฟ)
    private IEnumerator WatchQuestManager()
    {
        while (QuestManager.Instance == null) yield return null;
        QuestManager.Instance.Changed += OnQuestsChanged;
        CheckHidden(false); // โหลดเซฟที่รับเควสต์ไปแล้ว → ไม่ต้องโผล่
    }

    private void OnDestroy()
    {
        if (QuestManager.Instance != null) QuestManager.Instance.Changed -= OnQuestsChanged;
    }

    private void OnQuestsChanged()
    {
        CheckHidden(true);
    }

    private void CheckHidden(bool animate)
    {
        if (hiding || !ShouldDisappear || QuestManager.Instance == null) return;
        if (QuestManager.Instance.GetState(quest) == QuestState.NotAccepted) return;

        hiding = true;
        if (animate && isActiveAndEnabled) StartCoroutine(HideAfterDelay());
        else DisappearObject.SetActive(false);
    }

    private IEnumerator HideAfterDelay()
    {
        // ใช้เวลาจริง: ตอนหน้าต่างบทสนทนาเปิดอยู่ เกมอาจหยุดเวลาไว้
        if (disappearDelay > 0f) yield return new WaitForSecondsRealtime(disappearDelay);

        GameObject target = DisappearObject;
        if (disappearEffect != null)
        {
            Destroy(Instantiate(disappearEffect, target.transform.position, target.transform.rotation), 5f);
        }
        else
        {
            PlayerProjectile.SpawnBurst(target.transform.position, 1.5f, new Color(1f, 0.85f, 0.3f), 0.4f);
        }
        target.SetActive(false);
    }

    [Header("ป้าย Interact (เปลี่ยนตามสถานะภารกิจ)")]
    [SerializeField] private string newQuestPrompt = "[E] Talk <color=#FFD54A>(New Quest!)</color>";
    [SerializeField] private string inProgressPrompt = "[E] Talk";
    [SerializeField] private string turnInPrompt = "[E] Turn in <color=#7CFC7C>(Complete!)</color>";
    [SerializeField] private string completedPrompt = "[E] Talk";

    public string InteractPrompt
    {
        get
        {
            QuestManager manager = QuestManager.Instance;
            if (manager == null || quest == null) return inProgressPrompt;

            switch (manager.GetState(quest))
            {
                case QuestState.NotAccepted: return newQuestPrompt;
                case QuestState.InProgress: return inProgressPrompt;
                case QuestState.ReadyToTurnIn: return turnInPrompt;
                default: return completedPrompt;
            }
        }
    }

    public void Use(Player player)
    {
        QuestManager manager = QuestManager.Instance;
        if (manager == null || quest == null) return;

        string npcName = IdentityName;
        int current = manager.GetProgress(quest);

        switch (manager.GetState(quest))
        {
            case QuestState.NotAccepted:
                DialogUI.Show(npcName,
                    $"<b>{quest.questTitle}</b>\n\n{quest.description}\n\n{RewardText()}",
                    ("Accept", () => manager.Accept(quest)),
                    ("Later", null));
                break;

            case QuestState.InProgress:
                DialogUI.Show(npcName,
                    $"<b>{quest.questTitle}</b>\n\nProgress: {current}/{quest.requiredAmount}\n\n" +
                    (quest.autoComplete ? "Your reward will be given as soon as you finish." : "Come back when you're done."),
                    ("OK", null));
                break;

            case QuestState.ReadyToTurnIn:
                DialogUI.Show(npcName,
                    $"{quest.completeText}\n\n{RewardText()}",
                    ("Claim reward", () => manager.TurnIn(quest)));
                break;

            default: // Completed
                DialogUI.Show(npcName, quest.autoComplete ? quest.completeText : "Thank you again, adventurer.", ("OK", null));
                break;
        }
    }

    private string RewardText()
    {
        string text = $"<color=#FFD54A>Reward: {quest.rewardGold} Gold, {quest.rewardExp} EXP";
        if (quest.rewardItem != null) text += $", {quest.rewardItem.itemName}";
        return text + "</color>";
    }
}
