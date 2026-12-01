using System.Collections.Generic;
using UnityEngine;

public enum ArmorSlot { Head, Body, Feet }

// ชุดเกราะ (หัว / ตัว / เท้า): ใส่แล้วเพิ่มค่าพลังอย่างเดียว ไม่มีโมเดลบนตัวละคร
// สร้างจาก Create > Item System > Armor แล้วใส่ในหีบ/ร้านค้า/ดรอปได้เหมือนไอเทมอื่น
// อย่าลืมกด Auto Fill ใน GameDatabase เพื่อให้เซฟ/โหลดเกราะได้
[CreateAssetMenu(fileName = "NewArmor", menuName = "Item System/Armor")]
public class ArmorSO : ItemSO
{
    [Header("Armor")]
    public ArmorSlot slot = ArmorSlot.Body;

    [Header("Stats (ใส่เฉพาะค่าที่ต้องการ ที่เหลือปล่อย 0)")]
    [Tooltip("เพิ่ม HP สูงสุด")]
    [Min(0)] public int bonusMaxHp;
    [Tooltip("เพิ่ม ATK")]
    [Min(0)] public int bonusAttack;
    [Tooltip("เพิ่ม DEF")]
    [Min(0)] public int bonusDefense;
    [Tooltip("ตีเร็วขึ้น ทั้งดาบ/ขวาน/มือเปล่า และยิงธนู (0.15 = เร็วขึ้น 15%)")]
    [Range(0f, 1f)] public float attackSpeedBonus;
    [Tooltip("ลดคูลดาวน์สกิล Q / R (0.1 = ลด 10%) รวมทุกชิ้นได้สูงสุด 60%")]
    [Range(0f, 0.6f)] public float cooldownReduction;
    [Tooltip("ฟื้น Mana เพิ่มต่อวินาที")]
    [Min(0f)] public float manaRegenBonus;

    public override bool Stackable => false;

    public override void ApplyEffect(Player player)
    {
        player.EquipArmor(this);
    }

    // ข้อความสรุปค่าพลัง (ใช้ในหน้าต่างกระเป๋า/ร้านค้า)
    public string StatsText(string separator = "   ")
    {
        List<string> parts = new List<string>();
        if (bonusMaxHp > 0) parts.Add($"+{bonusMaxHp} Max HP");
        if (bonusAttack > 0) parts.Add($"+{bonusAttack} ATK");
        if (bonusDefense > 0) parts.Add($"+{bonusDefense} DEF");
        if (attackSpeedBonus > 0f) parts.Add($"+{Mathf.RoundToInt(attackSpeedBonus * 100f)}% ATK SPD");
        if (cooldownReduction > 0f) parts.Add($"-{Mathf.RoundToInt(cooldownReduction * 100f)}% Cooldown");
        if (manaRegenBonus > 0f) parts.Add($"+{manaRegenBonus:0.#} MP/s");
        return parts.Count > 0 ? string.Join(separator, parts) : "No stats";
    }
}
