using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public enum QuestState { NotAccepted, InProgress, ReadyToTurnIn, Completed }

public class QuestProgress
{
    public QuestSO quest;
    public int killCount;
    public bool turnedIn;
}

// ตัวจัดการภารกิจ + ข้อความสรุปภารกิจมุมจอ (GameManager สร้างให้เองอัตโนมัติ)
// ภารกิจเก็บของ: นับจากจำนวนในกระเป๋าจริง, ภารกิจฆ่าศัตรู: Enemy.Die เรียก ReportKill
public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Tooltip("ไม่ใส่ = สร้างข้อความภารกิจมุมจอให้เองด้วยโค้ด (ถ้าอยากวางเองใน Canvas ลากมาใส่ได้ ควรเปิด Rich Text ไว้)")]
    [SerializeField] private TMP_Text hudText;
    [SerializeField] private Vector2 hudOffset = new Vector2(24f, -230f); // ใช้เฉพาะตอนสร้างให้เอง

    private readonly List<QuestProgress> quests = new List<QuestProgress>();
    private Player player;
    private bool completing; // กันวนซ้ำ: ให้รางวัลแล้วกระเป๋าเปลี่ยน → เช็คซ้ำ

    public event System.Action Changed;

    private void Awake()
    {
        Instance = this;
        if (hudText == null) BuildHud();
    }

    private void BuildHud()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("QuestHudCanvas", 10);
        canvas.transform.SetParent(transform, false);

        hudText = RuntimeUI.CreateText(canvas.transform, "", 24, TextAlignmentOptions.TopLeft);
        RectTransform rt = hudText.rectTransform;
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = hudOffset;
        rt.sizeDelta = new Vector2(560f, 320f);
    }

    private void Start()
    {
        player = FindFirstObjectByType<Player>();
        if (player != null) player.Inventory.Changed += OnInventoryChanged;
        RefreshHud();
    }

    private void OnDestroy()
    {
        if (player != null) player.Inventory.Changed -= OnInventoryChanged;
        if (Instance == this) Instance = null;
    }

    private Player GetPlayer()
    {
        if (player == null) player = FindFirstObjectByType<Player>();
        return player;
    }

    private QuestProgress Find(QuestSO quest)
    {
        foreach (QuestProgress progress in quests)
        {
            if (progress.quest == quest) return progress;
        }
        return null;
    }

    // ---------- Queries ----------

    public int GetProgress(QuestSO quest)
    {
        QuestProgress progress = Find(quest);
        if (progress == null) return 0;

        if (quest.type == QuestType.CollectItem)
        {
            Player p = GetPlayer();
            int have = (p != null && quest.targetItem != null) ? p.Inventory.Count(quest.targetItem) : 0;
            return Mathf.Min(have, quest.requiredAmount);
        }
        return Mathf.Min(progress.killCount, quest.requiredAmount);
    }

    public QuestState GetState(QuestSO quest)
    {
        QuestProgress progress = Find(quest);
        if (progress == null) return QuestState.NotAccepted;
        if (progress.turnedIn) return QuestState.Completed;
        return GetProgress(quest) >= quest.requiredAmount ? QuestState.ReadyToTurnIn : QuestState.InProgress;
    }

    // ---------- Actions ----------

    public bool Accept(QuestSO quest)
    {
        if (quest == null || Find(quest) != null) return false;

        quests.Add(new QuestProgress { quest = quest });
        AudioManager.Play(Sfx.QuestAccepted);
        Popup("Quest accepted", new Color(1f, 0.9f, 0.4f));
        NotifyChanged();
        CheckAutoComplete(); // ภารกิจเก็บของที่มีของครบอยู่แล้ว: เสร็จทันที
        return true;
    }

    // Enemy.Die เรียกเมื่อผู้เล่นฆ่าศัตรู
    public void ReportKill(string enemyType)
    {
        if (string.IsNullOrEmpty(enemyType)) return;

        foreach (QuestProgress progress in quests)
        {
            QuestSO quest = progress.quest;
            if (progress.turnedIn || quest.type != QuestType.KillEnemies) continue;
            if (!string.Equals(quest.targetEnemyType, enemyType, System.StringComparison.OrdinalIgnoreCase)) continue;
            if (progress.killCount >= quest.requiredAmount) continue;

            progress.killCount++;
            if (progress.killCount >= quest.requiredAmount && !quest.autoComplete)
            {
                AudioManager.Play(Sfx.QuestComplete);
                Popup("Quest ready to turn in!", new Color(0.5f, 1f, 0.6f));
            }
        }
        NotifyChanged();
        CheckAutoComplete();
    }

    // กระเป๋าเปลี่ยน (เก็บของได้): อัปเดตมุมจอ + เช็คภารกิจเก็บของที่ครบแล้ว
    private void OnInventoryChanged()
    {
        RefreshHud();
        CheckAutoComplete();
    }

    // ภารกิจที่เปิด Auto Complete และทำครบแล้ว: ให้รางวัลทันที
    private void CheckAutoComplete()
    {
        if (completing) return;
        completing = true;
        try
        {
            foreach (QuestProgress progress in new List<QuestProgress>(quests))
            {
                if (progress.turnedIn || !progress.quest.autoComplete) continue;
                if (GetState(progress.quest) == QuestState.ReadyToTurnIn) Complete(progress.quest, true);
            }
        }
        finally
        {
            completing = false;
        }
    }

    // ส่งภารกิจที่ NPC (ภารกิจที่ปิด Auto Complete)
    public bool TurnIn(QuestSO quest)
    {
        return Complete(quest, false);
    }

    // dropIfFull = กระเป๋าเต็มแล้วทิ้งไอเทมรางวัลไว้ที่พื้น (ใช้กับ Auto Complete) / ไม่ทิ้ง = ไม่ให้ส่งจนกว่าจะมีที่ว่าง
    private bool Complete(QuestSO quest, bool dropIfFull)
    {
        if (GetState(quest) != QuestState.ReadyToTurnIn) return false;

        Player p = GetPlayer();
        if (p == null) return false;

        // ต้องมีที่ว่างรับของรางวัลก่อนจะหักของ ไม่งั้นของหาย
        bool roomForReward = quest.rewardItem == null || p.Inventory.CanAdd(quest.rewardItem);
        if (!roomForReward && !dropIfFull)
        {
            Popup("Inventory full", new Color(1f, 0.5f, 0.4f));
            return false;
        }

        Find(quest).turnedIn = true; // ตั้งก่อนแตะกระเป๋า กันถูกส่งซ้ำตอนกระเป๋าเปลี่ยน

        if (quest.type == QuestType.CollectItem && quest.targetItem != null)
        {
            p.Inventory.Remove(quest.targetItem, quest.requiredAmount);
        }

        if (quest.rewardGold > 0) GameManager.Instance?.AddGold(quest.rewardGold);
        if (quest.rewardExp > 0) GameManager.Instance?.GainExperience(quest.rewardExp);
        if (quest.rewardItem != null && !p.Inventory.Add(quest.rewardItem, 1, true))
        {
            Vector3 forward = p.transform.forward;
            forward.y = 0f;
            WorldItemDrop.Spawn(quest.rewardItem, 1, p.transform.position + forward.normalized * 1.2f, 0f);
        }

        AudioManager.Play(Sfx.QuestComplete);
        Popup($"Quest complete: {quest.questTitle}", new Color(1f, 0.9f, 0.4f));
        PopupLater(RewardSummary(quest, roomForReward), new Color(0.6f, 1f, 0.6f));
        NotifyChanged();
        return true;
    }

    private static string RewardSummary(QuestSO quest, bool itemInBag)
    {
        List<string> parts = new List<string>();
        if (quest.rewardGold > 0) parts.Add($"+{quest.rewardGold} Gold");
        if (quest.rewardExp > 0) parts.Add($"+{quest.rewardExp} EXP");
        if (quest.rewardItem != null) parts.Add(itemInBag ? $"+{quest.rewardItem.itemName}" : $"{quest.rewardItem.itemName} (dropped - bag full)");
        return string.Join("   ", parts);
    }

    // ข้อความรางวัลขึ้นต่อจากข้อความ Quest complete (ไม่ทับกัน)
    private void PopupLater(string text, Color color)
    {
        if (string.IsNullOrEmpty(text)) return;
        StartCoroutine(PopupRoutine(text, color));
    }

    private System.Collections.IEnumerator PopupRoutine(string text, Color color)
    {
        yield return new WaitForSeconds(0.45f);
        Player p = GetPlayer();
        if (p != null) FloatingText.Spawn(p.transform.position + Vector3.up * 2.6f, text, color, 4.5f, 1.8f);
    }

    private void Popup(string text, Color color)
    {
        Player p = GetPlayer();
        if (p != null) FloatingText.Spawn(p.transform.position + Vector3.up * 2.6f, text, color, 5f, 1.4f);
    }

    // ---------- Save / Load ----------

    public List<QuestSave> Export()
    {
        List<QuestSave> list = new List<QuestSave>();
        foreach (QuestProgress progress in quests)
        {
            list.Add(new QuestSave { id = progress.quest.name, killCount = progress.killCount, turnedIn = progress.turnedIn });
        }
        return list;
    }

    public void Import(List<QuestSave> saved, GameDatabase database)
    {
        quests.Clear();
        if (saved != null && database != null)
        {
            foreach (QuestSave s in saved)
            {
                QuestSO quest = database.FindQuest(s.id);
                if (quest != null)
                {
                    quests.Add(new QuestProgress { quest = quest, killCount = s.killCount, turnedIn = s.turnedIn });
                }
            }
        }
        NotifyChanged();
        CheckAutoComplete();
    }

    // ---------- HUD ----------

    private void NotifyChanged()
    {
        RefreshHud();
        Changed?.Invoke();
    }

    private void RefreshHud()
    {
        if (hudText == null) return;

        StringBuilder sb = new StringBuilder();
        foreach (QuestProgress progress in quests)
        {
            if (progress.turnedIn) continue;

            QuestSO quest = progress.quest;
            int current = GetProgress(quest);
            if (current >= quest.requiredAmount)
            {
                sb.AppendLine($"<color=#7CFC7C><b>{quest.questTitle}</b> — ready to turn in</color>");
            }
            else
            {
                sb.AppendLine($"<b>{quest.questTitle}</b>  {current}/{quest.requiredAmount}");
            }
        }
        hudText.text = sb.Length > 0 ? "<color=#FFD54A>QUESTS</color>\n" + sb : "";
    }
}