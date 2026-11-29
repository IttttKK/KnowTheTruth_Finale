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
        if (player != null) player.Inventory.Changed += RefreshHud;
        RefreshHud();
    }

    private void OnDestroy()
    {
        if (player != null) player.Inventory.Changed -= RefreshHud;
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
            if (progress.killCount >= quest.requiredAmount)
            {
                AudioManager.Play(Sfx.QuestComplete);
                Popup("Quest ready to turn in!", new Color(0.5f, 1f, 0.6f));
            }
        }
        NotifyChanged();
    }

    public bool TurnIn(QuestSO quest)
    {
        if (GetState(quest) != QuestState.ReadyToTurnIn) return false;

        Player p = GetPlayer();
        if (p == null) return false;

        // ต้องมีที่ว่างรับของรางวัลก่อนจะหักของ ไม่งั้นของหาย
        if (quest.rewardItem != null && !p.Inventory.CanAdd(quest.rewardItem))
        {
            Popup("Inventory full", new Color(1f, 0.5f, 0.4f));
            return false;
        }

        if (quest.type == QuestType.CollectItem && quest.targetItem != null)
        {
            p.Inventory.Remove(quest.targetItem, quest.requiredAmount);
        }

        if (quest.rewardGold > 0) GameManager.Instance?.AddGold(quest.rewardGold);
        if (quest.rewardExp > 0) GameManager.Instance?.GainExperience(quest.rewardExp);
        if (quest.rewardItem != null) p.Inventory.Add(quest.rewardItem);

        Find(quest).turnedIn = true;
        AudioManager.Play(Sfx.QuestComplete);
        Popup("Quest complete!", new Color(1f, 0.9f, 0.4f));
        NotifyChanged();
        return true;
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