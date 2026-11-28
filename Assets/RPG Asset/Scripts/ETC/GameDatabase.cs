using UnityEngine;

// ทะเบียนไอเทม/ภารกิจทั้งหมดในเกม ใช้แปลง "ชื่อที่เซฟไว้" กลับเป็น asset ตอนโหลดเซฟ
// สร้างจาก Assets > Create > Game > Database แล้วลากไอเทม/ภารกิจทุกตัวใส่ จากนั้นลากไฟล์นี้ใส่ช่อง Database ของ GameManager
// ข้อควรระวัง: ห้ามเปลี่ยนชื่อไฟล์ asset หลังเซฟแล้ว เพราะใช้ชื่อไฟล์เป็น id
[CreateAssetMenu(fileName = "GameDatabase", menuName = "Game/Database")]
public class GameDatabase : ScriptableObject
{
    public ItemSO[] items;
    public QuestSO[] quests;

    public ItemSO FindItem(string id)
    {
        if (string.IsNullOrEmpty(id) || items == null) return null;
        foreach (ItemSO item in items)
        {
            if (item != null && item.name == id) return item;
        }
        return null;
    }

    public QuestSO FindQuest(string id)
    {
        if (string.IsNullOrEmpty(id) || quests == null) return null;
        foreach (QuestSO quest in quests)
        {
            if (quest != null && quest.name == id) return quest;
        }
        return null;
    }
}
