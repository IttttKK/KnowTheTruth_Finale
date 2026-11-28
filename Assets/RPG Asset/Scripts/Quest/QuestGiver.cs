using UnityEngine;

// NPC ให้ภารกิจ: วางบน NPC ที่มี Collider และอยู่บน interactableLayer ผู้เล่นกด E เพื่อคุย
// ขั้นตอน: รับภารกิจ → (ทำภารกิจ) → กลับมาคุยอีกครั้งเพื่อรับรางวัล
public class QuestGiver : Identity, IInteractable
{
    [SerializeField] private QuestSO quest;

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
                    $"<b>{quest.questTitle}</b>\n\nProgress: {current}/{quest.requiredAmount}\n\nCome back when you're done.",
                    ("OK", null));
                break;

            case QuestState.ReadyToTurnIn:
                DialogUI.Show(npcName,
                    $"{quest.completeText}\n\n{RewardText()}",
                    ("Claim reward", () => manager.TurnIn(quest)));
                break;

            default: // Completed
                DialogUI.Show(npcName, "Thank you again, adventurer.", ("OK", null));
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
