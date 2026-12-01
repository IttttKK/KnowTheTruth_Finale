using System.Collections;
using UnityEngine;

// สกิลแบบ ScriptableObject: สร้างเองได้จาก Create > Item System > Skills > ... แล้วลากใส่ช่อง Skills ของอาวุธ
// (อาวุธที่ไม่ได้ใส่สกิล จะใช้สกิลพื้นฐานจาก DefaultSkills ตามประเภทอาวุธ)
// ดาเมจของสกิล = ATK ของผู้เล่น × Damage Multiplier ของสกิล
public abstract class SkillSO : ScriptableObject
{
    [Header("Skill Info")]
    public string skillName = "Skill";
    public Sprite icon;
    [TextArea(2, 3)] public string description;

    [Header("Cost")]
    [Min(0)] public int manaCost = 20;
    [Min(0f)] public float cooldown = 5f;

    [Header("Animation")]
    [Tooltip("ชื่อ Trigger ใน Animator ตอนใช้สกิล (ไม่มี parameter นี้ = ใช้ \"Attack\", เว้นว่าง = ไม่เล่นท่า)")]
    public string animationTrigger = "Attack";
    [Tooltip("ล็อกการเดิน/ตีระหว่างร่ายสกิลกี่วินาที (0 = ไม่ล็อก)")]
    [Min(0f)] public float castLockDuration = 0.3f;

    // เงื่อนไขเพิ่มเติมก่อนใช้ (เช่น เลือดพอจ่ายไหม) คืน false = ใช้ไม่ได้ ไม่เสีย Mana/คูลดาวน์
    public virtual bool CanActivate(Player caster) => true;
    // ข้อความที่ขึ้นเมื่อ CanActivate เป็น false
    public virtual string CannotActivateMessage => null;

    // ทำงานของสกิล (Player เป็นคนเรียกผ่าน StartCoroutine หลังหัก Mana และเริ่มคูลดาวน์แล้ว)
    public abstract IEnumerator Execute(Player caster, Vector3 aimDirection);

    protected static int ScaledDamage(Player caster, float multiplier)
    {
        return Mathf.Max(1, Mathf.RoundToInt(caster.AttackPoints * multiplier));
    }

    // สร้างสกิลระหว่างเล่น (ใช้กับสกิลพื้นฐาน ไม่ต้องมีไฟล์ asset)
    public static T CreateRuntime<T>(string name, int mana, float cd, string desc) where T : SkillSO
    {
        T skill = CreateInstance<T>();
        skill.hideFlags = HideFlags.DontUnloadUnusedAsset; // กันถูกล้างทิ้งตอนเปลี่ยนซีน
        skill.name = name;
        skill.skillName = name;
        skill.manaCost = mana;
        skill.cooldown = cd;
        skill.description = desc;
        return skill;
    }
}
