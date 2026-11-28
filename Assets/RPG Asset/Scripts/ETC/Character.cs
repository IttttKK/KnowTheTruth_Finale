using UnityEngine;

public class Character : Identity, IDamageable
{
    [SerializeField] protected int maxHp;
    [SerializeField] protected int hp;
    [SerializeField] protected int attackPoints;
    [SerializeField] protected int defensePoints;

    public int MaxHp
    {
        get { return maxHp; }
        protected set { maxHp = value; }
    }

    public int Hp
    {
        get { return hp; }
        // Encapsulation win: Hp can never be set outside 0..MaxHp from anywhere in the code.
        set { hp = Mathf.Clamp(value, 0, maxHp); }
    }

    public bool IsDead => hp <= 0;
    public int AttackPoints => attackPoints;
    public int DefensePoints => defensePoints;

    // สีและความสูงของตัวเลขดาเมจที่ลอยขึ้น (ลูกหลาน override ได้)
    protected virtual Color DamageTextColor => Color.white;
    protected virtual float FeedbackHeight => 1.8f;

    protected virtual void Start()
    {
        Hp = MaxHp;
    }

    public virtual void TakeDamage(int damage, Character attacker)
    {
        if (IsDead) return; // ตายแล้วไม่รับดาเมจซ้ำ กัน Die() ถูกเรียกหลายรอบ

        int effectiveDamage = Mathf.Max(damage - defensePoints, 0);
        Hp -= effectiveDamage;
        ShowDamageFeedback(effectiveDamage);
        if (Hp <= 0)
        {
            Die(attacker);
        }
    }

    protected void ShowDamageFeedback(int amount)
    {
        Color color = amount > 0 ? DamageTextColor : new Color(0.7f, 0.7f, 0.7f);
        FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, amount.ToString(), color, amount > 0 ? 5f : 3.5f);
    }

    // ถูกตีแล้วกระเด็น (Enemy override เพื่อใช้จริง, ตัวอื่นไม่ทำอะไร)
    public virtual void ApplyKnockback(Vector3 direction, float force) { }

    public virtual void Die(Character attacker)
    {
        // Handle character death (e.g., play animation, disable character, etc.)
        if (attacker != null)
        {
            // Exp เป็นสถานะรวมของเกม (ความก้าวหน้าของผู้เล่น) จึงให้ GameManager ตัวเดียวเป็นคนเก็บและคำนวณเลเวลอัป
            GameManager.Instance?.GainExperience(50); // Example: 50 experience points for defeating this character
        }
        Debug.Log($"{IdentityName} has died.");
        this.enabled = false; // Disable the character's script to prevent further actions
        Destroy(gameObject, 3); // Remove the character from the scene after 3 seconds
    }

    public virtual void Heal(int amount)
    {
        int before = Hp;
        Hp = Mathf.Min(Hp + amount, MaxHp);
        int healed = Hp - before;
        if (healed > 0)
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "+" + healed, new Color(0.35f, 1f, 0.45f), 4.5f);
        }
    }

    public virtual void Attack(IDamageable target)
    {
        if (target != null)
        {
            target.TakeDamage(attackPoints, this);
            Debug.Log($"{IdentityName} attacks {(target as Identity)?.IdentityName} for {attackPoints} damage.");
        }
    }
}
