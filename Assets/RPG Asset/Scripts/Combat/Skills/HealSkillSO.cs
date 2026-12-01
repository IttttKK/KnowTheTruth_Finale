using System.Collections;
using UnityEngine;

// สกิลฟื้นเลือดตัวเองเป็นเปอร์เซ็นต์ของ Max HP
[CreateAssetMenu(fileName = "NewHealSkill", menuName = "Item System/Skills/Heal")]
public class HealSkillSO : SkillSO
{
    [Header("Heal")]
    [Range(1, 100)] public int healPercent = 30;
    public Color effectColor = new Color(0.4f, 1f, 0.5f, 1f);

    public override IEnumerator Execute(Player caster, Vector3 aimDirection)
    {
        if (caster == null || caster.IsDead) yield break;
        int amount = Mathf.Max(1, Mathf.RoundToInt(caster.MaxHp * healPercent / 100f));
        caster.Heal(amount);
        PlayerProjectile.SpawnBurst(caster.transform.position, 1.6f, effectColor, 0.5f);
        AudioManager.Play(Sfx.LevelUp);
    }
}
