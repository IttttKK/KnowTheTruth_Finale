using System.Collections.Generic;

[System.Serializable]
public class ItemSave
{
    public string id;   // ชื่อ asset ของ ItemSO
    public int count;
}

[System.Serializable]
public class QuestSave
{
    public string id;   // ชื่อ asset ของ QuestSO
    public int killCount;
    public bool turnedIn;
}

// ข้อมูลที่เซฟลงไฟล์ JSON (เซฟแบบ "ความก้าวหน้า + จุดเช็คพอยท์" ไม่เซฟสถานะของโลก เช่น ศัตรูที่ตายแล้ว/หีบที่เปิดแล้ว)
[System.Serializable]
public class SaveData
{
    public int version = 1;
    public string sceneName;
    public string savedAt;

    public int level = 1;
    public int experience;
    public int gold;
    public int life;
    public int hp;

    public float checkpointX;
    public float checkpointY;
    public float checkpointZ;

    public string weaponId;
    public string shieldId;
    public List<string> armorIds = new List<string>(); // เกราะ หัว/ตัว/เท้า ที่สวมอยู่
    public List<ItemSave> inventory = new List<ItemSave>();
    public List<QuestSave> quests = new List<QuestSave>();
    public List<string> unlockedDoors = new List<string>(); // ประตูล็อคที่ปลดแล้ว (LockedDoor)
    public List<string> activatedWarps = new List<string>(); // เสาวาร์ปที่เปิดแล้ว (WarpPillar)
    public List<string> collectedPickups = new List<string>(); // ของในฉากที่เก็บไปแล้ว (ItemPickup)
}
