using UnityEngine;

public enum QuestType { KillEnemies, CollectItem }

// ข้อมูลภารกิจ: สร้างจาก Assets > Create > Quest System > Quest
[CreateAssetMenu(fileName = "NewQuest", menuName = "Quest System/Quest")]
public class QuestSO : ScriptableObject
{
    [Header("Info")]
    public string questTitle = "New Quest";
    [TextArea(2, 4)] public string description;
    [TextArea(2, 3)] public string completeText = "Thank you for your help!";

    [Header("Objective")]
    public QuestType type;
    [Tooltip("ใช้กับ KillEnemies: ต้องตรงกับช่อง Enemy Type ของศัตรู (ไม่สนตัวพิมพ์เล็กใหญ่)")]
    public string targetEnemyType;
    [Tooltip("ใช้กับ CollectItem: ไอเทมที่ต้องมีในกระเป๋า (ตอนส่งภารกิจจะถูกหักออก)")]
    public ItemSO targetItem;
    [Min(1)] public int requiredAmount = 3;

    [Header("Completion")]
    [Tooltip("เปิด = ทำครบเมื่อไหร่ได้รางวัลทันที ไม่ต้องกลับไปหา NPC (กระเป๋าเต็ม = ไอเทมรางวัลตกที่พื้นข้างตัว)\nปิด = ต้องกลับไปคุยกับ NPC เพื่อส่งภารกิจ")]
    public bool autoComplete = true;

    [Header("Rewards")]
    public int rewardGold = 50;
    public int rewardExp = 100;
    public ItemSO rewardItem;
}
