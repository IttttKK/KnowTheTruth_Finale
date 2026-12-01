using System.Collections;
using UnityEngine;

// สกิลยิงกระสุน: ยิงพร้อมกันหลายนัดแบบกระจาย (Multi Shot), ลูกทะลุ (Piercing), หรือลูกระเบิด (Fireball)
[CreateAssetMenu(fileName = "NewProjectileSkill", menuName = "Item System/Skills/Projectile")]
public class ProjectileSkillSO : SkillSO
{
    [Header("Projectile")]
    [Min(1)] public int count = 1;
    [Tooltip("มุมกระจายรวม (องศา) เมื่อยิงหลายนัด")]
    public float spreadAngle = 0f;
    public float damageMultiplier = 1.5f;
    public float speed = 20f;
    public float range = 16f;
    public bool pierce = false;
    [Tooltip("มากกว่า 0 = ระเบิดเป็นวงเมื่อชน")]
    public float explodeRadius = 0f;
    public float knockbackForce = 3f;
    public PlayerProjectile.Shape shape = PlayerProjectile.Shape.Arrow;
    public float size = 1f;
    public Color color = new Color(0.85f, 0.7f, 0.45f);
    [Tooltip("(ไม่บังคับ) Prefab กระสุน")]
    public GameObject projectilePrefab;
    [Tooltip("รอกี่วินาทีหลังกดก่อนปล่อยกระสุน (ให้ตรงกับท่า)")]
    public float releaseDelay = 0.1f;

    public override IEnumerator Execute(Player caster, Vector3 aimDirection)
    {
        if (releaseDelay > 0f) yield return new WaitForSeconds(releaseDelay);
        if (caster == null || caster.IsDead) yield break;

        int damage = ScaledDamage(caster, damageMultiplier);
        Vector3 origin = caster.ProjectileOrigin;
        int n = Mathf.Max(1, count);

        for (int i = 0; i < n; i++)
        {
            float angle = n == 1 ? 0f : Mathf.Lerp(-spreadAngle * 0.5f, spreadAngle * 0.5f, i / (float)(n - 1));
            Vector3 dir = Quaternion.AngleAxis(angle, Vector3.up) * aimDirection;
            PlayerProjectile.Spawn(caster, projectilePrefab, origin, dir, damage, speed, range, color, shape,
                pierce, explodeRadius, knockbackForce, size);
        }
        AudioManager.Play(Sfx.Shoot);
    }
}
