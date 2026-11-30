using UnityEngine;

// ผู้ฟังสัญญาณเริ่ม/จบท่าตี (Player และ Enemy ทำตาม interface นี้)
public interface IAttackAnimationListener
{
    void OnAttackStart();
    void OnAttackEnd();
}

// ตัวรับ Animation Event: ต้องวางบน GameObject เดียวกับ "Animator" (Unity ส่ง event ไปที่คอมโพเนนต์บน GameObject ที่มี Animator เท่านั้น)
// ในคลิปตี ให้เพิ่ม Animation Event ชื่อฟังก์ชันตามนี้:
//   AttackStart  — ต้นท่า (ตัวละครเริ่มถูกล็อกว่ากำลังตี)
//   HitStart     — เฟรมที่ฟาดเริ่มโดนจริง → เปิด hitbox
//   HitEnd       — เฟรมที่ฟาดจบ → ปิด hitbox
//   AttackEnd    — ท้ายท่า (ปลดล็อก ตีครั้งต่อไปได้ / ศัตรูกลับไปคิดต่อ)
// ถ้ามี hitbox หลายอัน (เช่น มือซ้ายและขวา) ใช้ HitStartNamed / HitEndNamed แล้วใส่ชื่อ GameObject ของ hitbox ที่ช่อง String
public class AttackAnimationEvents : MonoBehaviour
{
    private IAttackAnimationListener listener;
    private AttackHitbox[] hitboxes;

    private void Awake()
    {
        listener = GetComponentInParent<IAttackAnimationListener>();

        Character owner = GetComponentInParent<Character>();
        Transform root = owner != null ? owner.transform : transform;
        hitboxes = root.GetComponentsInChildren<AttackHitbox>(true);
    }

    // ---------- Animation Events ----------

    public void AttackStart()
    {
        listener?.OnAttackStart();
    }

    public void AttackEnd()
    {
        EndAll(); // กันกรณีลืมใส่ HitEnd
        listener?.OnAttackEnd();
    }

    public void HitStart()
    {
        foreach (AttackHitbox hitbox in hitboxes)
        {
            if (hitbox != null) hitbox.Begin();
        }
    }

    public void HitEnd()
    {
        EndAll();
    }

    public void HitStartNamed(string hitboxName)
    {
        foreach (AttackHitbox hitbox in hitboxes)
        {
            if (hitbox != null && hitbox.name == hitboxName) hitbox.Begin();
        }
    }

    public void HitEndNamed(string hitboxName)
    {
        foreach (AttackHitbox hitbox in hitboxes)
        {
            if (hitbox != null && hitbox.name == hitboxName) hitbox.End();
        }
    }

    private void EndAll()
    {
        foreach (AttackHitbox hitbox in hitboxes)
        {
            if (hitbox != null) hitbox.End();
        }
    }
}
