using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// สกิลพุ่งฟัน: พุ่งไปทางที่เล็งเป็นระยะ Distance ทำดาเมจทุกตัวที่พุ่งผ่าน (ตัวละครอมตะระหว่างพุ่ง)
[CreateAssetMenu(fileName = "NewDashSkill", menuName = "Item System/Skills/Dash Strike")]
public class DashSkillSO : SkillSO
{
    [Header("Dash")]
    public float distance = 5f;
    public float duration = 0.25f;
    public float hitRadius = 1.3f;
    public float damageMultiplier = 2f;
    public float knockbackForce = 7f;
    public bool invincibleWhileDashing = true;
    public Color effectColor = new Color(0.7f, 0.9f, 1f, 1f);

    public override IEnumerator Execute(Player caster, Vector3 aimDirection)
    {
        if (caster == null) yield break;

        Vector3 dir = aimDirection;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) dir = caster.transform.forward;
        dir.Normalize();

        float time = Mathf.Max(0.05f, duration);
        float speed = distance / time;
        int damage = ScaledDamage(caster, damageMultiplier);
        HashSet<IDamageable> hit = new HashSet<IDamageable>();

        caster.BeginSkillLock();
        if (invincibleWhileDashing) caster.SetInvincibleFor(time + 0.05f);

        float elapsed = 0f;
        while (elapsed < time && caster != null && !caster.IsDead)
        {
            caster.MoveBy(dir * speed * Time.deltaTime);
            PlayerProjectile.DamageArea(caster, caster.transform.position + Vector3.up * 0.8f, hitRadius, damage, knockbackForce, hit);
            elapsed += Time.deltaTime;
            yield return null;
        }

        if (caster != null)
        {
            caster.EndSkillLock();
            PlayerProjectile.SpawnBurst(caster.transform.position, hitRadius * 1.5f, effectColor, 0.25f);
        }
        if (hit.Count > 0) AudioManager.Play(Sfx.Hit);
    }
}
