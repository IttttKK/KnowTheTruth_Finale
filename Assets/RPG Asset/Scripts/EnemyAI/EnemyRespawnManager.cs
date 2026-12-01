using System.Collections;
using UnityEngine;

// ตัวจัดการการเกิดใหม่ของศัตรู (สร้างตัวเองอัตโนมัติ ไม่ต้องวางในซีน)
// ศัตรูตาย → รอให้เห็นท่าตายสักพัก → ซ่อนตัว → ครบเวลา → เกิดใหม่ที่จุดเดิมพร้อมเลือดเต็ม
// (ต้องใช้ตัวกลาง เพราะ Coroutine บน GameObject ที่ถูกซ่อนจะหยุดทำงาน)
public class EnemyRespawnManager : MonoBehaviour
{
    private static EnemyRespawnManager instance;

    private static EnemyRespawnManager Instance
    {
        get
        {
            if (instance == null) instance = new GameObject("EnemyRespawnManager").AddComponent<EnemyRespawnManager>();
            return instance;
        }
    }

    public static void Schedule(Enemy enemy, float corpseTime, float respawnDelay)
    {
        if (enemy == null) return;
        Instance.StartCoroutine(Instance.RespawnRoutine(enemy, corpseTime, respawnDelay));
    }

    private IEnumerator RespawnRoutine(Enemy enemy, float corpseTime, float respawnDelay)
    {
        // ให้เห็นศพ/ท่าตายก่อน แล้วซ่อน
        float hideAfter = Mathf.Min(corpseTime, respawnDelay);
        yield return new WaitForSeconds(hideAfter);
        if (enemy == null) yield break;
        enemy.gameObject.SetActive(false);

        yield return new WaitForSeconds(Mathf.Max(0f, respawnDelay - hideAfter));
        if (enemy == null) yield break;
        enemy.Respawn();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
