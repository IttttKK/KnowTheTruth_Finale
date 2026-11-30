#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

// จัดระเบียบสคริปต์ใน "Assets/RPG Asset/Scripts" ด้วย AssetDatabase.MoveAsset
// → ไฟล์ .meta (GUID) ย้ายตามไปด้วย การอ้างอิงใน Scene / Prefab / ScriptableObject จึงไม่หลุด
// เมนู: Tools > RPG > Organize Scripts (Preview)  = แสดงรายการที่จะย้ายใน Console เฉยๆ
//       Tools > RPG > Organize Scripts            = ย้ายจริง (มีหน้าต่างยืนยันก่อน)
// ใช้เสร็จแล้วลบไฟล์นี้ทิ้งได้
public static class OrganizeScripts
{
    private const string Root = "Assets/RPG Asset/Scripts";

    // (ที่อยู่เดิม, ที่อยู่ใหม่) — นับจาก Root
    private static readonly (string from, string to)[] Moves =
    {
        // Core: ระบบหลัก/เซฟ/คลาสพื้นฐาน
        ("GameAndSave/GameManager.cs", "Core/GameManager.cs"),
        ("GameAndSave/SaveData.cs",    "Core/SaveData.cs"),
        ("GameAndSave/SaveSystem.cs",  "Core/SaveSystem.cs"),
        ("ETC/GameDatabase.cs",        "Core/GameDatabase.cs"),
        ("ETC/Character.cs",           "Core/Character.cs"),
        ("ETC/Identity.cs",            "Core/Identity.cs"),

        // Player
        ("Player.cs",                  "Player/Player.cs"),
        ("StaminaHUD.cs",              "Player/StaminaHUD.cs"),

        // Enemy
        ("EnemyAI/Enemy.cs",           "Enemy/Enemy.cs"),
        ("EnemyAI/RangedEnemy.cs",     "Enemy/RangedEnemy.cs"),
        ("EnemyAI/BossEnemy.cs",       "Enemy/BossEnemy.cs"),
        ("EnemyAI/Projectile.cs",      "Enemy/Projectile.cs"),
        ("EnemyAI/EnemyHealthBar.cs",  "Enemy/EnemyHealthBar.cs"),
        ("EnemyAI/EnemyState.cs",      "Enemy/States/EnemyState.cs"),
        ("EnemyAI/IdleState.cs",       "Enemy/States/IdleState.cs"),
        ("EnemyAI/PatrolState.cs",     "Enemy/States/PatrolState.cs"),
        ("EnemyAI/ReturnState.cs",     "Enemy/States/ReturnState.cs"),
        ("EnemyAI/ChaseState.cs",      "Enemy/States/ChaseState.cs"),
        ("EnemyAI/AttackState.cs",     "Enemy/States/AttackState.cs"),

        // Combat
        ("AttackHitbox/AttackHitbox.cs",          "Combat/AttackHitbox.cs"),
        ("AttackHitbox/AttackAnimationEvents.cs", "Combat/AttackAnimationEvents.cs"),
        ("ETC/FloatingText.cs",                   "Combat/FloatingText.cs"),

        // Items
        ("ETC/Inventory.cs",           "Items/Inventory.cs"),

        // World: ของในฉากที่ผู้เล่นเดินชน/กดใช้
        ("ETC/Door.cs",                "World/Door.cs"),
        ("ETC/CheckPoint.cs",          "World/CheckPoint.cs"),
        ("ETC/SimpleGemsAnim.cs",      "World/SimpleGemsAnim.cs"),
        ("Interact/Switch.cs",         "World/Switch.cs"),
        ("Interact/Shop.cs",           "World/Shop.cs"),
        ("WinZone.cs",                 "World/WinZone.cs"),
        ("FallRespawnZone.cs",         "World/FallRespawnZone.cs"),

        // UI
        ("ETC/GameMenu.cs",            "UI/GameMenu.cs"),
    };

    // ไฟล์ข้อมูล (ไม่ใช่โค้ด) ย้ายออกจาก Scripts ไปไว้คู่กับ ItemData
    private static readonly (string from, string to)[] DataMoves =
    {
        ("Assets/RPG Asset/Scripts/Quest/QuestSO/GiveMePotion.asset", "Assets/RPG Asset/QuestData/GiveMePotion.asset"),
        ("Assets/RPG Asset/Scripts/Quest/QuestSO/KillBabyLava.asset", "Assets/RPG Asset/QuestData/KillBabyLava.asset"),
    };

    // โฟลเดอร์เก่าที่จะลบ (ลบเฉพาะถ้าว่างจริง และย้ายไปถังขยะ ไม่ลบถาวร)
    private static readonly string[] OldFolders =
    {
        "GameAndSave", "ETC", "EnemyAI", "AttackHitbox", "Interact", "Quest/QuestSO",
    };

    private static IEnumerable<(string from, string to)> AllMoves()
    {
        foreach (var m in Moves) yield return (Root + "/" + m.from, Root + "/" + m.to);
        foreach (var m in DataMoves) yield return m;
    }

    [MenuItem("Tools/RPG/Organize Scripts (Preview)")]
    private static void Preview()
    {
        var sb = new StringBuilder("[OrganizeScripts] รายการที่จะย้าย:\n");
        foreach (var (from, to) in AllMoves())
        {
            string status = AssetExists(from) ? (AssetExists(to) ? "ปลายทางมีไฟล์อยู่แล้ว (ข้าม)" : "OK") : "ไม่พบไฟล์ (ข้าม)";
            sb.AppendLine($"{from}  →  {to}   [{status}]");
        }
        Debug.Log(sb.ToString());
    }

    [MenuItem("Tools/RPG/Organize Scripts")]
    private static void Run()
    {
        if (!EditorUtility.DisplayDialog("Organize Scripts",
            "ย้ายสคริปต์ใน RPG Asset/Scripts ไปโฟลเดอร์ใหม่?\n(.meta ย้ายตาม การอ้างอิงไม่หลุด)\n\nแนะนำให้ Save Scene และ commit git ก่อน",
            "ย้ายเลย", "ยกเลิก")) return;

        int moved = 0, skipped = 0;
        var log = new StringBuilder("[OrganizeScripts] ผลลัพธ์:\n");

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var (from, to) in AllMoves())
            {
                if (!AssetExists(from)) { skipped++; log.AppendLine($"ข้าม (ไม่พบ): {from}"); continue; }
                if (AssetExists(to))    { skipped++; log.AppendLine($"ข้าม (ปลายทางมีอยู่แล้ว): {to}"); continue; }

                EnsureFolder(to.Substring(0, to.LastIndexOf('/')));
                string error = AssetDatabase.MoveAsset(from, to);
                if (string.IsNullOrEmpty(error)) { moved++; log.AppendLine($"ย้าย: {from} → {to}"); }
                else { skipped++; log.AppendLine($"ผิดพลาด: {from} → {error}"); }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        // ลบโฟลเดอร์เก่าที่ว่างแล้ว
        foreach (string folder in OldFolders)
        {
            string path = Root + "/" + folder;
            if (!AssetDatabase.IsValidFolder(path)) continue;
            if (AssetDatabase.FindAssets("", new[] { path }).Length > 0)
            {
                log.AppendLine($"เก็บโฟลเดอร์ไว้ (ยังมีไฟล์ข้างใน): {path}");
                continue;
            }
            AssetDatabase.MoveAssetToTrash(path);
            log.AppendLine($"ลบโฟลเดอร์ว่าง (ไปถังขยะ): {path}");
        }

        AssetDatabase.Refresh();
        log.Insert(0, $"ย้าย {moved} ไฟล์, ข้าม {skipped}\n");
        Debug.Log(log.ToString());
        EditorUtility.DisplayDialog("Organize Scripts", $"เสร็จแล้ว: ย้าย {moved} ไฟล์, ข้าม {skipped}\nดูรายละเอียดใน Console", "OK");
    }

    private static bool AssetExists(string path)
    {
        return !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets));
    }

    private static void EnsureFolder(string folder)
    {
        if (AssetDatabase.IsValidFolder(folder)) return;
        int slash = folder.LastIndexOf('/');
        string parent = folder.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, folder.Substring(slash + 1));
    }
}
#endif
