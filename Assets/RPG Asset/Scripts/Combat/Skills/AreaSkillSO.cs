using System.Collections;
using UnityEngine;

// สกิลวงกว้างรอบตัว (เช่น ฟันหมุนรอบตัว): รอ Delay ให้ท่าเหวี่ยงถึงจังหวะ แล้วทำดาเมจทุกตัวในรัศมี
[CreateAssetMenu(fileName = "NewAreaSkill", menuName = "Item System/Skills/Area Around Player")]
public class AreaSkillSO : SkillSO
{
    [Header("Area")]
    public float radius = 3f;
    public float damageMultiplier = 1.5f;
    public float knockbackForce = 6f;
    [Tooltip("รอกี่วินาทีหลังกดก่อนดาเมจเกิด (ให้ตรงกับท่า)")]
    public float hitDelay = 0.15f;
    public Color effectColor = new Color(1f, 0.85f, 0.4f, 1f);

    public override IEnumerator Execute(Player caster, Vector3 aimDirection)
    {
        if (hitDelay > 0f) yield return new WaitForSeconds(hitDelay);
        if (caster == null || caster.IsDead) yield break;

        Vector3 center = caster.transform.position;
        PlayerProjectile.SpawnBurst(center, radius, effectColor);
        int hits = PlayerProjectile.DamageArea(caster, center + Vector3.up * 0.8f, radius, ScaledDamage(caster, damageMultiplier), knockbackForce);
        AudioManager.Play(hits > 0 ? Sfx.Hit : Sfx.Swing);
    }
}
