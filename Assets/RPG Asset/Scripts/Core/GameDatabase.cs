using UnityEngine;

// ทะเบียนไอเทม/ภารกิจทั้งหมดในเกม ใช้แปลง "ชื่อที่เซฟไว้" กลับเป็น asset ตอนโหลดเซฟ
// สร้างจาก Assets > Create > Game > Database แล้วลากไอเทม/ภารกิจทุกตัวใส่ จากนั้นลากไฟล์นี้ใส่ช่อง Database ของ GameManager
// ข้อควรระวัง: ห้ามเปลี่ยนชื่อไฟล์ asset หลังเซฟแล้ว เพราะใช้ชื่อไฟล์เป็น id
[CreateAssetMenu(fileName = "GameDatabase", menuName = "Game/Database")]
public class GameDatabase : ScriptableObject
{
    public ItemSO[] items;
    public QuestSO[] quests;

#if UNITY_EDITOR
    // คลิกขวาที่หัวคอมโพเนนต์ (หรือปุ่ม ⋮) ของไฟล์ GameDatabase > "Auto Fill" : หาไอเทม/ภารกิจทุกตัวในโปรเจกต์มาใส่ให้เอง
    // ทำซ้ำทุกครั้งที่สร้างไอเทม/ภารกิจใหม่
    [ContextMenu("Auto Fill (find all items & quests)")]
    private void AutoFill()
    {
        items = FindAllAssets<ItemSO>();
        quests = FindAllAssets<QuestSO>();
        UnityEditor.EditorUtility.SetDirty(this);
        UnityEditor.AssetDatabase.SaveAssets();
        Debug.Log($"GameDatabase: {items.Length} items, {quests.Length} quests");
    }

    private static T[] FindAllAssets<T>() where T : ScriptableObject
    {
        var list = new System.Collections.Generic.List<T>();
        foreach (string guid in UnityEditor.AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            T asset = UnityEditor.AssetDatabase.LoadAssetAtPath<T>(UnityEditor.AssetDatabase.GUIDToAssetPath(guid));
            if (asset != null && !list.Contains(asset)) list.Add(asset);
        }
        list.Sort((x, y) => string.CompareOrdinal(x.name, y.name));
        return list.ToArray();
    }
#endif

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
