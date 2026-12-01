using System.Collections.Generic;
using UnityEngine;

// สกิลพื้นฐานของแต่ละประเภทอาวุธ (ใช้เมื่ออาวุธไม่ได้ใส่สกิลเอง) สร้างระหว่างเล่น ไม่ต้องมีไฟล์ asset
//   ดาบ/อาวุธระยะประชิด: Q = Whirlwind (ฟันรอบตัว), R = Dash Strike (พุ่งฟัน)
//   ธนู:                 Q = Multi Shot (ยิง 5 ดอกกระจาย), R = Piercing Arrow (ลูกทะลุ)
//   ดาบเวท:              Q = Fireball (ลูกไฟระเบิด), R = Heal (ฟื้นเลือด 30%)
//   ขวาน:                Q = Blood Rage (เสียเลือด 15% แลก ATK +50% 8 วิ), R = Leap Slam (พุ่งเข้าไปฟาดเป็นวงกว้าง + กระเด็น)
public static class DefaultSkills
{
    private static readonly Dictionary<WeaponType, SkillSO[]> cache = new Dictionary<WeaponType, SkillSO[]>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        cache.Clear();
    }

    // สกิลที่ใช้จริงของอาวุธนี้ (null = มือเปล่า ใช้ชุดดาบ)
    public static SkillSO[] For(EquipmentSO weapon)
    {
        if (weapon != null && weapon.skills != null && weapon.skills.Length > 0) return weapon.skills;
        WeaponType type = weapon != null ? weapon.weaponType : WeaponType.Melee;

        if (!cache.TryGetValue(type, out SkillSO[] skills) || skills == null || skills[0] == null)
        {
            skills = Build(type);
            cache[type] = skills;
        }
        return skills;
    }

    private static SkillSO[] Build(WeaponType type)
    {
        switch (type)
        {
            case WeaponType.Bow:
            {
                ProjectileSkillSO multi = SkillSO.CreateRuntime<ProjectileSkillSO>("Multi Shot", 20, 5f, "Fire 5 arrows in a fan.");
                multi.count = 5; multi.spreadAngle = 40f; multi.damageMultiplier = 0.8f; multi.speed = 20f; multi.range = 14f;
                multi.shape = PlayerProjectile.Shape.Arrow;

                ProjectileSkillSO pierce = SkillSO.CreateRuntime<ProjectileSkillSO>("Piercing Arrow", 30, 9f, "A powerful arrow that pierces every enemy in a line.");
                pierce.count = 1; pierce.damageMultiplier = 2.5f; pierce.speed = 30f; pierce.range = 22f; pierce.pierce = true;
                pierce.knockbackForce = 6f; pierce.size = 1.6f; pierce.color = new Color(0.5f, 0.9f, 1f);
                return new SkillSO[] { multi, pierce };
            }
            case WeaponType.MagicSword:
            {
                ProjectileSkillSO fireball = SkillSO.CreateRuntime<ProjectileSkillSO>("Fireball", 25, 4f, "Hurl a fireball that explodes on impact.");
                fireball.count = 1; fireball.damageMultiplier = 2f; fireball.speed = 14f; fireball.range = 16f;
                fireball.explodeRadius = 3f; fireball.knockbackForce = 6f; fireball.shape = PlayerProjectile.Shape.Orb;
                fireball.size = 1.6f; fireball.color = new Color(1f, 0.45f, 0.1f); fireball.releaseDelay = 0.2f;

                HealSkillSO heal = SkillSO.CreateRuntime<HealSkillSO>("Heal", 40, 15f, "Restore 30% of your max HP.");
                heal.healPercent = 30; heal.castLockDuration = 0.4f;
                return new SkillSO[] { fireball, heal };
            }
            case WeaponType.Axe:
            {
                BloodRageSkillSO rage = SkillSO.CreateRuntime<BloodRageSkillSO>("Blood Rage", 0, 15f, "Sacrifice 15% max HP to gain +50% ATK for 8 seconds.");
                rage.hpCostPercent = 15f; rage.attackBonusPercent = 0.5f; rage.duration = 8f; rage.castLockDuration = 0.3f;

                DashSkillSO slam = SkillSO.CreateRuntime<DashSkillSO>("Leap Slam", 25, 9f, "Dash in and smash the ground, hitting and knocking back everything around.");
                slam.distance = 6f; slam.duration = 0.3f; slam.damageAlongPath = false; slam.castLockDuration = 0f;
                slam.endAreaRadius = 3.5f; slam.endAreaDamageMultiplier = 2.5f; slam.endAreaKnockback = 12f;
                slam.effectColor = new Color(1f, 0.55f, 0.2f, 1f);
                return new SkillSO[] { rage, slam };
            }
            default:
            {
                AreaSkillSO whirlwind = SkillSO.CreateRuntime<AreaSkillSO>("Whirlwind", 20, 6f, "Spin and slash every enemy around you.");
                whirlwind.radius = 3f; whirlwind.damageMultiplier = 1.5f; whirlwind.knockbackForce = 7f;

                DashSkillSO dash = SkillSO.CreateRuntime<DashSkillSO>("Dash Strike", 30, 10f, "Dash forward, striking everything in your path.");
                dash.distance = 5f; dash.duration = 0.25f; dash.damageMultiplier = 2f; dash.castLockDuration = 0f;
                return new SkillSO[] { whirlwind, dash };
            }
        }
    }
}
