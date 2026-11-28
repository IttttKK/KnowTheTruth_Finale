using System.IO;
using UnityEngine;

// อ่าน/เขียนไฟล์เซฟ (JSON) ที่ Application.persistentDataPath/save.json
public static class SaveSystem
{
    // เมนูหลัก/เมนูพักตั้งค่าเป็น true ก่อนโหลดซีน แล้ว GameManager จะโหลดเซฟให้ตอนเริ่มซีน
    public static bool PendingLoad;

    private static string FilePath => Path.Combine(Application.persistentDataPath, "save.json");

    public static bool HasSave => File.Exists(FilePath);

    public static void Save(SaveData data)
    {
        File.WriteAllText(FilePath, JsonUtility.ToJson(data, true));
        Debug.Log($"Game saved: {FilePath}");
    }

    public static SaveData Load()
    {
        if (!HasSave) return null;

        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"Failed to read save file: {e.Message}");
            return null;
        }
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(FilePath);
    }
}
