using System.Collections.Generic;
using UnityEngine;

// Hitbox ของท่าตี: เปิด-ปิดโดย Animation Event (HitStart / HitEnd) ผ่าน AttackAnimationEvents
// ระหว่างที่เปิดอยู่ จะตรวจกล่องนี้ทุกเฟรม (หลังอนิเมชันขยับกระดูกแล้ว) และทำดาเมจ "ครั้งเดียวต่อเป้าหมายต่อ 1 ท่า"
// ใช้ได้ทั้ง Player และ Enemy: วางสคริปต์นี้บน GameObject ลูกของตัวละคร (แนะนำให้เป็นลูกของกระดูกมือ/อาวุธ จะได้ขยับตามท่า)
// ปรับตำแหน่ง/ขนาดกล่องด้วย Center/Size ดูกล่องใน Scene view: เหลือง = ปิดอยู่, แดงทึบ = เปิดอยู่ (ตอน Play)
public class AttackHitbox : MonoBehaviour
{
    [Header("Box (พิกัด local ของ GameObject นี้)")]
    [SerializeField] private Vector3 center = new Vector3(0f, 0f, 1f);
    [SerializeField] private Vector3 size = new Vector3(1.5f, 1.5f, 2f);

    [Header("Hit")]
    [SerializeField] private LayerMask targetLayers = ~0;
    [Tooltip("1 = ดาเมจปกติของตัวละคร, 1.5 = แรงขึ้น 50% (เช่น ท่าสุดท้ายของคอมโบ)")]
    [SerializeField, Min(0f)] private float damageMultiplier = 1f;
    [Tooltip("แรงผลักเป้าหมายที่โดน (0 = ไม่ผลัก)")]
    [SerializeField, Min(0f)] private float knockbackForce = 7f;

    [Header("Debug")]
    [SerializeField] private bool showGizmo = true;

    private Character owner;
    private bool active;
    private bool checkedOnce;
    private int hitCount;
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    public bool IsActive => active;

    // true = ไม่รับคำสั่ง HitStart ชั่วคราว (เช่น บอสกำลังใช้ท่า Slam ที่คิดดาเมจเอง จะได้ไม่โดนซ้อน 2 ต่อ)
    public bool Suppressed { get; set; }

    private void Awake()
    {
        owner = GetComponentInParent<Character>();
    }

    private void OnDisable()
    {
        active = false;
    }

    // Animation Event: HitStart
    public void Begin()
    {
        if (Suppressed) return;

        hitTargets.Clear();
        hitCount = 0;
        checkedOnce = false;
        active = true;
    }

    // Animation Event: HitEnd (ถ้าช่วงสั้นจนยังไม่เคยตรวจเลย จะตรวจให้ 1 ครั้งก่อนปิด)
    public void End()
    {
        if (active && !checkedOnce) Check();
        active = false;
    }

    private void LateUpdate()
    {
        if (active) Check();
    }

    private void Check()
    {
        checkedOnce = true;

        if (owner != null && owner.IsDead)
        {
            active = false;
            return;
        }

        Vector3 worldCenter = transform.TransformPoint(center);
        Vector3 scale = transform.lossyScale;
        Vector3 halfExtents = new Vector3(
            Mathf.Abs(size.x * scale.x), Mathf.Abs(size.y * scale.y), Mathf.Abs(size.z * scale.z)) * 0.5f;

        Collider[] colliders = Physics.OverlapBox(worldCenter, halfExtents, transform.rotation, targetLayers, QueryTriggerInteraction.Ignore);
        foreach (Collider col in colliders)
        {
            if (owner != null && col.transform.IsChildOf(owner.transform)) continue; // ไม่ตีตัวเอง

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            Character targetCharacter = target as Character;
            if (owner is Enemy && targetCharacter is Enemy) continue; // ศัตรูไม่ตีกันเอง

            if (!hitTargets.Add(target)) continue; // 1 ท่า โดนเป้าหมายเดียวกันครั้งเดียว (รวมถึงเป้าหมายที่กำลังกลิ้งหลบ จะพลาดทั้งท่า)

            target.TakeDamage(ComputeDamage(), owner);
            hitCount++;

            if (targetCharacter != null && knockbackForce > 0f && owner != null)
            {
                Vector3 push = targetCharacter.transform.position - owner.transform.position;
                targetCharacter.ApplyKnockback(push, knockbackForce);
            }

            if (owner is Player ownerPlayer)
            {
                if (hitCount == 1) AudioManager.Play(Sfx.Hit);
                ownerPlayer.NotifyMeleeHit(1); // ดาบเวท: ฟันโดนได้ Mana คืน
            }
        }
    }

    private int ComputeDamage()
    {
        if (owner == null) return 0;

        // Enemy ใช้ดาเมจที่รวมตัวคูณของบอสตอนโกรธแล้ว
        int baseDamage = owner is Enemy enemy ? enemy.CurrentAttackDamage : owner.AttackPoints;
        return Mathf.Max(0, Mathf.RoundToInt(baseDamage * damageMultiplier));
    }

    private void OnDrawGizmos()
    {
        if (!showGizmo) return;

        Gizmos.matrix = Matrix4x4.TRS(transform.TransformPoint(center), transform.rotation, Vector3.Scale(size, transform.lossyScale));
        if (active)
        {
            Gizmos.color = new Color(1f, 0.1f, 0.1f, 0.45f);
            Gizmos.DrawCube(Vector3.zero, Vector3.one);
            Gizmos.color = Color.red;
        }
        else
        {
            Gizmos.color = new Color(1f, 0.9f, 0.2f, 0.8f);
        }
        Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
    }
}
