using System.Collections;
using UnityEngine;

// สกิลแลกเลือด: เสีย HP เป็นเปอร์เซ็นต์ของ Max HP แล้วได้บัฟเพิ่ม ATK ชั่วคราว
// (เลือดเหลือไม่พอ = ใช้ไม่ได้ สกิลนี้ไม่ทำให้ตายเอง) ตั้ง Mana Cost = 0 ได้ เพราะจ่ายด้วยเลือดแทน
[CreateAssetMenu(fileName = "NewBloodRageSkill", menuName = "Item System/Skills/Blood Rage (HP for Damage)")]
public class BloodRageSkillSO : SkillSO
{
    [Header("Blood Price")]
    [Tooltip("เสียเลือดกี่ % ของ Max HP")]
    [Range(1f, 90f)] public float hpCostPercent = 15f;

    [Header("Damage Buff")]
    [Tooltip("เพิ่ม ATK กี่ % (0.5 = +50%)")]
    public float attackBonusPercent = 0.5f;
    public float duration = 8f;
    public Color effectColor = new Color(0.9f, 0.1f, 0.1f, 1f);

    // ตรวจก่อนหักคูลดาวน์/Mana: เลือดต้องพอจ่าย
    public override bool CanActivate(Player caster)
    {
        return caster != null && caster.CanSpendHealth(HpCost(caster));
    }

    public override string CannotActivateMessage => "Not enough HP";

    public override IEnumerator Execute(Player caster, Vector3 aimDirection)
    {
        if (caster == null || caster.IsDead) yield break;
        if (!caster.TrySpendHealth(HpCost(caster))) yield break;

        caster.ApplyAttackBuff(skillName, attackBonusPercent, duration);
        PlayerProjectile.SpawnBurst(caster.transform.position, 1.8f, effectColor, 0.45f);
        AudioManager.Play(Sfx.PlayerHurt);
    }

    private int HpCost(Player caster)
    {
        return Mathf.Max(1, Mathf.RoundToInt(caster.MaxHp * hpCostPercent / 100f));
    }
}
