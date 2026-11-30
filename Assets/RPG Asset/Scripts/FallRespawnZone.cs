using UnityEngine;

// โซนกันตกแมพ: วางไว้ใต้แมพ (Collider แบบ Is Trigger) ผู้เล่นตกลงมาแตะแล้วจะถูกวาร์ปกลับ checkpoint ล่าสุด
// ไม่ฟื้นเลือด ไม่หัก Life (ถ้าอยากให้เสียเลือดด้วย ตั้ง Damage Percent)
// ถ้ายังไม่เคยแตะ CheckPoint จะกลับไปจุดที่เริ่มเกม
[RequireComponent(typeof(Collider))]
public class FallRespawnZone : MonoBehaviour
{
    [Tooltip("ดาเมจตอนตกแมพ เป็น % ของ HP สูงสุด (0 = ไม่เสียเลือด) เป็นดาเมจจริงไม่ถูกหักด้วย DEF ถ้าเลือดหมดจะตายตามระบบปกติ (หัก Life แล้วเกิดใหม่ที่ checkpoint)")]
    [SerializeField, Range(0, 100)] private int damagePercent = 0;
    [SerializeField] private string message = "Back to checkpoint";

    // ตั้ง Is Trigger ให้เองตอนเพิ่มคอมโพเนนต์
    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        Player player = other.GetComponentInParent<Player>();
        if (player == null || player.IsDead) return;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (damagePercent > 0)
        {
            int damage = Mathf.CeilToInt(player.MaxHp * damagePercent / 100f);
            player.TakeDamage(damage + player.DefensePoints, null); // บวก DEF กลับ ให้เป็นดาเมจจริง
            if (player.IsDead) return; // ตายจากการตก: ระบบเกิดใหม่ปกติจะพากลับ checkpoint เอง
        }

        if (gm.TeleportPlayerToCheckpoint())
        {
            if (!string.IsNullOrEmpty(message))
            {
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.2f, message, new Color(0.4f, 0.9f, 1f), 5f, 1.2f);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.25f);
        Gizmos.DrawCube(col.bounds.center, col.bounds.size);
        Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.9f);
        Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
    }
}