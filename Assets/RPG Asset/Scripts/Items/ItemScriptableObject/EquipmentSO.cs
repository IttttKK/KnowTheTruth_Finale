using UnityEngine;

public enum EquipSlot { Weapon, Shield }

// ประเภทอาวุธ: กำหนดวิธีโจมตีปกติ (คลิกซ้าย) และสกิลพื้นฐาน (Q / R)
//   Melee      = ดาบ/ขวาน ฟันระยะประชิด
//   Bow        = ธนู ยิงลูกธนู
//   MagicSword = ดาบเวท ฟันระยะประชิด + ฟันโดนแล้วได้ Mana คืน + สกิลเวท (Fireball / Heal)
public enum WeaponType { Melee, Bow, MagicSword }

[CreateAssetMenu(fileName = "NewEquipment", menuName = "Item System/Equipment")]
public class EquipmentSO : ItemSO
{
    [Header("Equipment Settings")]
    public EquipSlot slot;
    public int bonusAttack;
    public int bonusDefense;
    public GameObject modelPrefab;

    [Header("Weapon (ใช้เมื่อ Slot = Weapon)")]
    public WeaponType weaponType = WeaponType.Melee;
    [Tooltip("ระยะห่างระหว่างการโจมตีปกติ (วินาที) 0 = ใช้ค่า Attack Cooldown ของ Player")]
    [Min(0f)] public float attackCooldown = 0f;
    [Tooltip("ชื่อ Trigger ใน Animator ตอนโจมตีปกติ (ไม่มี parameter นี้ = ใช้ \"Attack\")")]
    public string attackTrigger = "Attack";
    [Tooltip("ฟันโดนศัตรู 1 ตัว ได้ Mana คืนเท่านี้ (เหมาะกับดาบเวท) 0 = ไม่ได้")]
    [Min(0f)] public float manaOnHit = 0f;

    [Header("Ranged — ใช้กับธนูเท่านั้น")]
    [Tooltip("ดาเมจต่อนัด = ATK ของผู้เล่น × ค่านี้")]
    [Min(0f)] public float damageMultiplier = 1f;
    public float projectileSpeed = 18f;
    [Tooltip("ระยะยิงไกลสุด (เมตร)")]
    public float projectileRange = 14f;
    [Tooltip("Mana ที่ใช้ต่อการยิง 1 นัด 0 = ไม่ใช้")]
    [Min(0)] public int manaPerShot = 0;
    [Tooltip("(ไม่บังคับ) Prefab ลูกธนู ไม่ใส่ = สร้างแท่งลูกศรให้เอง")]
    public GameObject projectilePrefab;
    public Color projectileColor = new Color(0.85f, 0.7f, 0.45f);

    [Header("Skills — ช่องแรก = ปุ่ม Q, ช่องสอง = ปุ่ม R (เว้นว่าง = ใช้สกิลพื้นฐานตามประเภทอาวุธ)")]
    public SkillSO[] skills;

    public override bool Stackable => false;

    public override void ApplyEffect(Player player)
    {
        player.Equip(this);
    }
}
