using System.Collections;
using UnityEngine;

// ศัตรูยิงไกล: สืบทอดจาก Enemy แล้ว override PerformAttack ตัวเดียว (ระบบ state, cooldown, ง้างท่า ใช้ของเดิมทั้งหมด)
// วิธีตั้งค่าให้ "ยืนยิง": ตั้ง Attack Range ใน Enemy ให้ไกล (เช่น 7) และ Vision Range มากกว่านั้น (เช่น 10)
//   ศัตรูจะวิ่งเข้ามาจนถึงระยะ Attack Range แล้วหยุดยืนยิงจากตรงนั้น
// Fire On Animation Event = เปิด: เล่นท่าตีก่อน แล้วปล่อยกระสุนตอน Animation Event "AttackEnd" (ท้ายท่า)
//   ต้องมี AttackAnimationEvents บน GameObject เดียวกับ Animator และใส่ Event AttackEnd ในคลิปท่าตี
//   ถ้า Event ไม่มา จะยิงเองหลัง Fallback Fire Delay (กันศัตรูไม่ยิงเลย)
public class RangedEnemy : Enemy
{
    [Header("Ranged Attack")]
    [Tooltip("ไม่ใส่ก็ได้: จะสร้างลูกกลมสีส้มให้อัตโนมัติ")]
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("จุดปล่อยกระสุน (ไม่ใส่ = ระดับอกของตัวศัตรู)")]
    [SerializeField] private Transform muzzle;
    [SerializeField] private float projectileSpeed = 10f;
    [SerializeField] private float projectileLifetime = 3f;
    [SerializeField] private Color projectileColor = new Color(1f, 0.5f, 0.1f);

    [Header("Fire Timing")]
    [Tooltip("เปิด = ยิงตอน Animation Event AttackEnd (ท้ายท่าตี), ปิด = ยิงทันทีที่ง้างเสร็จ")]
    [SerializeField] private bool fireOnAnimationEvent = true;
    [Tooltip("ถ้า Animation Event ไม่มาภายในเวลานี้ (วินาที) จะยิงเอง")]
    [SerializeField] private float fallbackFireDelay = 1.5f;
    [Tooltip("หันตามผู้เล่นระหว่างรอยิง (เล็งใหม่ตอนปล่อยกระสุน)")]
    [SerializeField] private bool aimAtFireTime = true;

    private bool shotPending;
    private Vector3 pendingDirection;
    private Coroutine fallbackRoutine;

    // ยิงไกลไม่มีวงแดงที่พื้น (ยังมีเครื่องหมาย "!" และช่วงง้างท่าให้เห็นก่อนยิง)
    protected override bool ShowTelegraphArea => false;

    public override void PerformAttack()
    {
        if (Player == null) return;

        TriggerAttackAnimation();

        if (!fireOnAnimationEvent)
        {
            Fire(AimDirection());
            return;
        }

        // รอ Animation Event AttackEnd แล้วค่อยปล่อยกระสุน
        shotPending = true;
        pendingDirection = AimDirection();
        if (fallbackRoutine != null) StopCoroutine(fallbackRoutine);
        fallbackRoutine = StartCoroutine(FallbackFire());
    }

    // Animation Event "AttackEnd" (ผ่าน AttackAnimationEvents)
    public override void OnAttackEnd()
    {
        base.OnAttackEnd();
        if (shotPending) ReleasePendingShot();
    }

    protected override void OnAttackCancelled()
    {
        base.OnAttackCancelled();
        ClearPendingShot();
    }

    private IEnumerator FallbackFire()
    {
        yield return new WaitForSeconds(Mathf.Max(0.05f, fallbackFireDelay));
        fallbackRoutine = null;
        if (shotPending) ReleasePendingShot();
    }

    private void ReleasePendingShot()
    {
        Vector3 direction = aimAtFireTime && Player != null ? AimDirection() : pendingDirection;
        ClearPendingShot();
        if (IsDead) return;
        Fire(direction);
    }

    private void ClearPendingShot()
    {
        shotPending = false;
        if (fallbackRoutine != null) StopCoroutine(fallbackRoutine);
        fallbackRoutine = null;
    }

    private Vector3 MuzzlePosition => muzzle != null ? muzzle.position : transform.position + Vector3.up * 1f;

    private Vector3 AimDirection()
    {
        if (Player == null) return transform.forward;
        Vector3 target = Player.transform.position + Vector3.up * 1f;
        Vector3 direction = target - MuzzlePosition;
        direction.y = 0f; // ยิงขนานพื้น
        return direction.sqrMagnitude < 0.0001f ? transform.forward : direction;
    }

    private void Fire(Vector3 direction)
    {
        Projectile.Spawn(projectilePrefab, MuzzlePosition, direction, this, CurrentAttackDamage,
            projectileSpeed, projectileLifetime, projectileColor);
        AudioManager.Play(Sfx.Shoot);
    }
}
