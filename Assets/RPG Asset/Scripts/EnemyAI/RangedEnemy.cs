using UnityEngine;

// ศัตรูยิงไกล: สืบทอดจาก Enemy แล้ว override PerformAttack ตัวเดียว (ระบบ state, cooldown, ง้างท่า ใช้ของเดิมทั้งหมด)
// วิธีตั้งค่าให้ "ยืนยิง": ตั้ง Attack Range ใน Enemy ให้ไกล (เช่น 7) และ Vision Range มากกว่านั้น (เช่น 10)
//   ศัตรูจะวิ่งเข้ามาจนถึงระยะ Attack Range แล้วหยุดยืนยิงจากตรงนั้น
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

    // ยิงไกลไม่มีวงแดงที่พื้น (ยังมีเครื่องหมาย "!" และช่วงง้างท่าให้เห็นก่อนยิง)
    protected override bool ShowTelegraphArea => false;

    public override void PerformAttack()
    {
        if (Player == null) return;

        TriggerAttackAnimation();

        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up * 1f;
        Vector3 target = Player.transform.position + Vector3.up * 1f;
        Vector3 direction = target - origin;
        direction.y = 0f; // ยิงขนานพื้น
        if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;

        Projectile.Spawn(projectilePrefab, origin, direction, this, CurrentAttackDamage,
            projectileSpeed, projectileLifetime, projectileColor);
        AudioManager.Play(Sfx.Shoot);
    }
}
