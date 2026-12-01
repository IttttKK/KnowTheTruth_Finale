using UnityEngine;

// บอส: สืบทอดจาก Enemy
//  - ทุกๆ N ครั้งที่ตี จะเปลี่ยนเป็นท่า Slam (ง้างนานกว่า วงแดงใหญ่ ทำดาเมจรอบตัว) ผู้เล่นต้องกลิ้งหรือถอยออกจากวง
//  - เลือดลดถึงเกณฑ์ → โกรธ (ตีแรงขึ้น เร็วขึ้น เดินเร็วขึ้น)
//  - ตายแล้วดรอปของ และ/หรือ จบเกมแบบชนะ
// แนะนำตั้งค่าใน Enemy: Interruptible = ปิด, Knockback Resistance = 0.8-1, Health Bar Width = 3, Attack Range ~2.5
public class BossEnemy : Enemy
{
    [Header("Boss — Slam")]
    [SerializeField] private int slamEveryNthAttack = 3;
    [SerializeField] private float slamWindup = 1.1f;
    [SerializeField] private float slamRadius = 4.5f;
    [SerializeField] private float slamDamageMultiplier = 1.5f;
    [Tooltip("โดน Slam แล้วผู้เล่นมึนกี่วินาที (0 = ไม่มึน) กลิ้งหลบทัน = ไม่โดนทั้งดาเมจและมึน")]
    [SerializeField] private float slamStunDuration = 1.5f;

    [Header("Boss — Enrage")]
    [SerializeField, Range(0.05f, 0.9f)] private float enrageHpRatio = 0.5f;
    [SerializeField] private float enrageDamageMultiplier = 1.25f;
    [SerializeField] private float enrageAttackSpeed = 1.4f;
    [SerializeField] private float enrageMoveSpeed = 1.3f;

    [Header("Boss — Rewards")]
    [Tooltip("Prefab ของ pickup ที่จะตกเมื่อบอสตาย (เช่น EquipmentPickup, HealthPotion)")]
    [SerializeField] private GameObject[] deathDrops;
    [SerializeField] private bool winOnDeath = false;

    [Header("Boss — Respawn")]
    [Tooltip("บอสเกิดใหม่หลังตายไหม (ค่าเริ่มต้น: ไม่เกิดใหม่)")]
    [SerializeField] private bool bossCanRespawn = false;

    private int attackCount;
    private bool isSlam;
    private bool enraged;
    private AttackHitbox[] bossHitboxes;

    protected override bool AllowRespawn => bossCanRespawn;

    public override void Respawn()
    {
        enraged = false;
        attackCount = 0;
        isSlam = false;
        base.Respawn();
    }

    protected override void BeginAttackPlan()
    {
        attackCount++;
        isSlam = slamEveryNthAttack > 0 && attackCount % slamEveryNthAttack == 0;
    }

    protected override float WindupDuration => isSlam ? slamWindup : base.WindupDuration;
    protected override float TelegraphRadius => isSlam ? slamRadius : base.TelegraphRadius;

    public override void PerformAttack()
    {
        // ท่า Slam คิดดาเมจเป็นวงรอบตัวเอง → ปิด AttackHitbox ชั่วคราว กันโดนซ้อน (ท่าปกติเปิดตามเดิม)
        if (bossHitboxes == null) bossHitboxes = GetComponentsInChildren<AttackHitbox>(true);
        foreach (AttackHitbox hitbox in bossHitboxes)
        {
            if (hitbox != null) hitbox.Suppressed = isSlam;
        }

        if (!isSlam)
        {
            base.PerformAttack();
            return;
        }

        TriggerAttackAnimation();
        AudioManager.Play(Sfx.Slam);
        FloatingText.Spawn(transform.position + Vector3.up * 2.8f, "SLAM!", new Color(1f, 0.4f, 0.2f), 7f, 0.8f);

        if (Player != null && DistanceToPlayer() <= slamRadius)
        {
            int damage = Mathf.RoundToInt(CurrentAttackDamage * slamDamageMultiplier);
            Player.TakeDamage(damage, this);
            if (slamStunDuration > 0f) Player.Stun(slamStunDuration);
        }
    }

    public override void TakeDamage(int damage, Character attacker)
    {
        base.TakeDamage(damage, attacker);

        if (!enraged && !IsDead && Hp <= MaxHp * enrageHpRatio)
        {
            Enrage();
        }
    }

    private void Enrage()
    {
        enraged = true;
        damageMultiplier *= enrageDamageMultiplier;
        attackSpeedMultiplier *= enrageAttackSpeed;
        Agent.speed *= enrageMoveSpeed;

        FloatingText.Spawn(transform.position + Vector3.up * 3.2f, "ENRAGED!", new Color(1f, 0.25f, 0.2f), 8f, 1.5f);
        Debug.Log($"{EnemyType} is enraged!");
    }

    public override void Die(Character attacker)
    {
        base.Die(attacker);

        if (deathDrops != null)
        {
            foreach (GameObject prefab in deathDrops)
            {
                if (prefab == null) continue;
                Vector2 offset = Random.insideUnitCircle * 1.2f;
                Instantiate(prefab, transform.position + new Vector3(offset.x, 0.5f, offset.y), Quaternion.identity);
            }
        }

        if (winOnDeath)
        {
            GameManager.Instance?.EnterWinZone();
        }
    }
}
