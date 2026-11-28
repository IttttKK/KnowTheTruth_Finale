using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : Character
{
    // เลือกได้ทีละตัวว่าหลุดระยะมองเห็นแล้วจะกลับไปยืนเฉยๆ ที่จุดเกิด หรือเดิน patrol ต่อ
    public enum LostSightBehavior { StandStill, Patrol }

    [SerializeField] private string enemyType;
    [SerializeField] private int experienceReward = 100;

    [Header("Loot — สุ่มจำนวน Gold ที่ดรอปตอนตายในช่วง min-max")]
    [SerializeField] private int minGoldDrop = 5;
    [SerializeField] private int maxGoldDrop = 15;

    [Header("AI Settings — ปรับต่างกันได้ทีละ Enemy/ทีละ prefab")]
    [SerializeField] private float visionRange = 6f;
    [SerializeField] private float attackRange = 1.5f;
    [SerializeField] private float attackCooldown = 1.5f;
    [Tooltip("ตัวคูณระยะ 'เลิก' ไล่/โจมตี เทียบกับระยะ 'เริ่ม' (กันสลับ state ถี่ๆ ที่ขอบระยะ)")]
    [SerializeField, Min(1f)] private float rangeHysteresis = 1.2f;
    [SerializeField] private float turnSpeed = 10f;
    [Tooltip("เปิดแล้วคิดระยะเฉพาะแนวราบ (ไม่นับความสูง) เหมาะกับเกม top-down")]
    [SerializeField] private bool ignoreHeight = false;

    [Header("Attack Telegraph — ง้างท่าก่อนตี ให้ผู้เล่นมีเวลาหลบ")]
    [SerializeField] private float attackWindup = 0.5f;
    [Tooltip("ปิด = ถูกตีแล้วท่าไม่ถูกขัดจังหวะ (เหมาะกับบอส)")]
    [SerializeField] private bool interruptible = true;

    [Header("Knockback")]
    [Tooltip("0 = กระเด็นเต็มที่, 1 = ไม่กระเด็นเลย")]
    [SerializeField, Range(0f, 1f)] private float knockbackResistance = 0f;
    [SerializeField] private float knockbackDecay = 25f;
    [SerializeField] private float stunDuration = 0.25f;

    [Header("Health Bar")]
    [SerializeField] private float healthBarWidth = 1.2f;
    [SerializeField] private float healthBarHeight = 2.2f;

    [Header("Lost Sight Behavior")]
    [SerializeField] private LostSightBehavior lostSightBehavior = LostSightBehavior.StandStill;
    [SerializeField] private Transform[] patrolPoints; // ใช้เฉพาะตอนเลือก Patrol

    private NavMeshAgent agent;
    private Animator animator;
    private Player player;
    private Vector3 spawnPosition;
    private EnemyState currentState;
    private float lastAttackTime = float.NegativeInfinity; // เก็บไว้ที่ Enemy เพื่อให้ cooldown ไม่ถูกรีเซ็ตตอนเปลี่ยน state

    // ตัวคูณที่ลูกหลาน (เช่น บอสตอนโกรธ) ปรับได้
    protected float damageMultiplier = 1f;
    protected float attackSpeedMultiplier = 1f;

    // attack routine / telegraph
    private bool isAttacking;
    private Coroutine attackRoutine;
    private Transform telegraphRoot;
    private SpriteRenderer telegraphOuter;
    private SpriteRenderer telegraphFill;

    // knockback / stun
    private Vector3 knockbackVelocity;
    private bool stunned;
    private float stunUntil;
    private bool stunWasStopped;

    public NavMeshAgent Agent => agent;
    public Player Player => player;
    public Vector3 SpawnPosition => spawnPosition;
    public float VisionRange => visionRange;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public float LoseSightRange => visionRange * rangeHysteresis;
    public float AttackExitRange => attackRange * rangeHysteresis;
    public Transform[] PatrolPoints => patrolPoints;
    public bool IsAttacking => isAttacking;
    public int CurrentAttackDamage => Mathf.RoundToInt(attackPoints * damageMultiplier);

    protected override Color DamageTextColor => new Color(1f, 0.92f, 0.4f);
    protected override float FeedbackHeight => healthBarHeight;

    public bool HasPatrolPoints
    {
        get
        {
            if (patrolPoints == null) return false;
            foreach (Transform point in patrolPoints)
            {
                if (point != null) return true;
            }
            return false;
        }
    }

    public string EnemyType
    {
        get { return enemyType; }
        private set { enemyType = value; }
    }

    public int ExperienceReward
    {
        get { return experienceReward; }
        private set { experienceReward = value; }
    }

    protected virtual void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        spawnPosition = transform.position;

        // แถบเลือดเหนือหัว: เพิ่มให้อัตโนมัติ ไม่ต้องตั้งค่าใน Prefab
        EnemyHealthBar bar = GetComponent<EnemyHealthBar>();
        if (bar == null) bar = gameObject.AddComponent<EnemyHealthBar>();
        bar.Configure(healthBarWidth, healthBarHeight);
    }

    protected override void Start()
    {
        base.Start();
        player = FindFirstObjectByType<Player>();

        if (lostSightBehavior == LostSightBehavior.Patrol && !HasPatrolPoints)
        {
            Debug.LogWarning($"{name} is set to Patrol but has no PatrolPoints assigned. Falling back to StandStill.");
        }

        TransitionTo(CreateInitialState());
    }

    protected virtual void Update()
    {
        float deltaTime = Time.deltaTime;

        // knockback: ดันตัวไปตามแรงที่ค่อยๆ ลดลง (agent.Move เคารพ NavMesh ไม่ทะลุกำแพง)
        if (knockbackVelocity.sqrMagnitude > 0.01f)
        {
            agent.Move(knockbackVelocity * deltaTime);
            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, knockbackDecay * deltaTime);
        }

        // มึนหลังโดนตี: หยุดคิดชั่วคราว
        if (stunned)
        {
            if (Time.time < stunUntil) return;
            stunned = false;
            agent.isStopped = stunWasStopped;
        }

        currentState?.Tick(deltaTime);
    }

    public void TransitionTo(EnemyState newState)
    {
        currentState?.Exit();
        currentState = newState;
        currentState.Enter();
    }

    // ตอนเริ่มเกม: StandStill เริ่มยืนเฉยที่จุดเกิด, Patrol เริ่มเดินตามจุด patrol เลย
    private EnemyState CreateInitialState()
    {
        if (lostSightBehavior == LostSightBehavior.Patrol && HasPatrolPoints)
        {
            return new PatrolState(this);
        }
        return new IdleState(this);
    }

    // ตอนหลุดระยะมองเห็นระหว่างไล่ล่า: StandStill เดินกลับจุดเกิดก่อนค่อยยืนเฉย, Patrol กลับไปเดิน patrol ต่อทันที
    public EnemyState CreateLostSightState()
    {
        if (lostSightBehavior == LostSightBehavior.Patrol && HasPatrolPoints)
        {
            return new PatrolState(this);
        }
        return new ReturnState(this);
    }

    // ---------- Player awareness (จุดเดียวที่ทุก state ใช้ ต่อยอดเป็น line-of-sight/FOV ได้ที่นี่) ----------

    // Player ยังเป็นเป้าหมายได้ไหม: มีตัวตน, ยังไม่ตาย, และเกมยังไม่จบ (ชนะ/แพ้แล้วศัตรูหยุดสนใจ)
    public bool IsPlayerTargetable
    {
        get
        {
            if (player == null || player.IsDead) return false;
            if (GameManager.Instance != null && GameManager.Instance.IsGameEnded) return false;
            return true;
        }
    }

    public float DistanceToPlayer()
    {
        if (player == null) return float.MaxValue;

        Vector3 offset = player.transform.position - transform.position;
        if (ignoreHeight) offset.y = 0f;
        return offset.magnitude;
    }

    // ระยะ "เริ่ม" ไล่
    public bool CanSeePlayer()
    {
        return IsPlayerTargetable && DistanceToPlayer() <= visionRange;
    }

    // ระยะ "เลิก" ไล่ (ใหญ่กว่าระยะเริ่มไล่ ผ่าน rangeHysteresis)
    public bool HasLostPlayer()
    {
        return !IsPlayerTargetable || DistanceToPlayer() > LoseSightRange;
    }

    // ถึงจุดหมายของ NavMeshAgent หรือยัง (ตามแพทเทิร์นที่ Unity แนะนำ + กัน path ใช้ไม่ได้ไม่ให้ค้าง)
    public bool HasReachedDestination()
    {
        if (agent.pathPending) return false;
        if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return true; // ไปไม่ได้ ข้ามไปเลยดีกว่าค้าง
        if (agent.remainingDistance > agent.stoppingDistance) return false;
        return !agent.hasPath || agent.velocity.sqrMagnitude < 0.01f;
    }

    public void FacePlayer(float deltaTime)
    {
        if (player == null) return;

        Vector3 direction = player.transform.position - transform.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) return;

        Quaternion targetRotation = Quaternion.LookRotation(direction);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Mathf.Clamp01(turnSpeed * deltaTime));
    }

    // ให้แต่ละ state สั่งอนิเมชันตามที่ทำอยู่ (0 = idle, 1 = walk) ไม่ผูกกับ state ใด state หนึ่งโดยเฉพาะ
    public void SetMovementState(int state)
    {
        if (animator != null)
        {
            animator.SetInteger("State", state);
        }
    }

    // ---------- Combat ----------

    // ฮุคให้ลูกหลาน override เพื่อปรับท่าโจมตี (เช่น บอสสลับเป็นท่า Slam)
    protected virtual void BeginAttackPlan() { }
    protected virtual float WindupDuration => attackWindup;
    protected virtual float TelegraphRadius => AttackExitRange;
    protected virtual bool ShowTelegraphArea => true; // ศัตรูยิงไกลปิดตัวนี้ (ไม่มีวงแดงที่พื้น)

    // State เรียกตัวนี้: เช็ค cooldown ที่เดียว แล้วเริ่มท่าตี (ง้าง -> ตี)
    public bool TryAttack()
    {
        if (IsDead || isAttacking || !IsPlayerTargetable) return false;

        float cooldown = attackCooldown / Mathf.Max(0.1f, attackSpeedMultiplier);
        if (Time.time < lastAttackTime + cooldown) return false;

        attackRoutine = StartCoroutine(AttackRoutine());
        return true;
    }

    private IEnumerator AttackRoutine()
    {
        isAttacking = true;
        BeginAttackPlan();

        float windup = Mathf.Max(0.05f, WindupDuration);
        float radius = TelegraphRadius;

        // เตือนผู้เล่น: เครื่องหมาย "!" + วงแดงที่พื้นค่อยๆ เต็ม
        AudioManager.Play(Sfx.EnemyWindup);
        FloatingText.Spawn(transform.position + Vector3.up * (healthBarHeight + 0.4f), "!", new Color(1f, 0.85f, 0.2f), 7f, 0.6f);
        if (ShowTelegraphArea) ShowTelegraph(radius);

        float elapsed = 0f;
        while (elapsed < windup)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / windup);

            // ติดตามผู้เล่นแค่ครึ่งแรก แล้วล็อกทิศ ผู้เล่นจะหลบข้างทันถ้าไหวตัว
            if (progress < 0.5f) FacePlayer(Time.deltaTime);

            UpdateTelegraph(progress, radius);
            yield return null;
        }
        HideTelegraph();

        // ลงมือจริง: ถ้าผู้เล่นหลุดวงแดงแล้ว (หรือกลิ้งหลบด้วย i-frame) ก็พลาด
        if (!IsDead && IsPlayerTargetable)
        {
            if (!ShowTelegraphArea || DistanceToPlayer() <= radius)
            {
                PerformAttack();
            }
        }

        lastAttackTime = Time.time;
        isAttacking = false;
        attackRoutine = null;
    }

    private void CancelAttack()
    {
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        attackRoutine = null;
        isAttacking = false;
        lastAttackTime = Time.time;
        HideTelegraph();
    }

    protected void TriggerAttackAnimation()
    {
        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }
    }

    // จุดต่อยอด: Enemy พันธุ์อื่น override เมธอดนี้ตัวเดียว (ยิงกระสุน, ท่าพิเศษ) โดยไม่ต้องแตะ AttackState
    // (cooldown และการง้างท่าจัดการให้โดย TryAttack แล้ว)
    public virtual void PerformAttack()
    {
        TriggerAttackAnimation();
        Attack(player);
    }

    public override void Attack(IDamageable target)
    {
        if (target != null)
        {
            int damage = CurrentAttackDamage;
            target.TakeDamage(damage, this);
            Debug.Log($"{EnemyType} attacks {(target as Component)?.name} for {damage} damage!");
        }
    }

    public override void TakeDamage(int damage, Character attacker)
    {
        if (IsDead) return;

        int effectiveDamage = Mathf.Max(damage - defensePoints, 0);
        Hp -= effectiveDamage;
        ShowDamageFeedback(effectiveDamage);
        Debug.Log($"{EnemyType} takes {effectiveDamage} damage! Remaining HP: {Hp}");
        if (Hp <= 0)
        {
            Die(attacker);
        }
    }

    // ---------- Knockback ----------

    public override void ApplyKnockback(Vector3 direction, float force)
    {
        if (IsDead) return;

        force *= 1f - knockbackResistance;
        direction.y = 0f;
        if (force <= 0.01f || direction.sqrMagnitude < 0.0001f) return;

        knockbackVelocity = direction.normalized * force;

        if (interruptible) CancelAttack(); // ตีสวนทันตอนง้างท่า = ขัดจังหวะได้
        Stun(stunDuration);
    }

    private void Stun(float duration)
    {
        if (duration <= 0f) return;

        if (!stunned) stunWasStopped = agent.isStopped;
        stunned = true;
        stunUntil = Time.time + duration;
        agent.isStopped = true;
    }

    // ---------- Telegraph indicator ----------

    private void EnsureTelegraph()
    {
        if (telegraphRoot != null) return;

        telegraphRoot = new GameObject(name + "_Telegraph").transform;
        telegraphRoot.rotation = Quaternion.Euler(90f, 0f, 0f); // นอนราบกับพื้น
        telegraphOuter = CreateTelegraphSprite("Outer", new Color(1f, 0.15f, 0.1f, 0.18f), 0);
        telegraphFill = CreateTelegraphSprite("Fill", new Color(1f, 0.15f, 0.1f, 0.45f), 1);
    }

    private SpriteRenderer CreateTelegraphSprite(string objectName, Color color, int order)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(telegraphRoot, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSprites.Circle;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    private void ShowTelegraph(float radius)
    {
        EnsureTelegraph();
        telegraphRoot.gameObject.SetActive(true);
        telegraphRoot.position = transform.position + Vector3.up * 0.05f;
        telegraphOuter.transform.localScale = Vector3.one * radius * 2f;
        telegraphFill.transform.localScale = Vector3.zero;
    }

    private void UpdateTelegraph(float progress, float radius)
    {
        if (telegraphRoot == null || !telegraphRoot.gameObject.activeSelf) return;
        telegraphRoot.position = transform.position + Vector3.up * 0.05f;
        telegraphFill.transform.localScale = Vector3.one * radius * 2f * progress;
    }

    private void HideTelegraph()
    {
        if (telegraphRoot != null) telegraphRoot.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (telegraphRoot != null) Destroy(telegraphRoot.gameObject);
    }

    // ---------- Death ----------

    public override void Die(Character attacker)
    {
        CancelAttack();
        AudioManager.Play(Sfx.EnemyDie);

        if (attacker != null)
        {
            GameManager.Instance?.GainExperience(ExperienceReward);

            int goldDropped = Random.Range(minGoldDrop, maxGoldDrop + 1); // Random.Range(int,int) ไม่รวมค่า max จึง +1
            GameManager.Instance?.AddGold(goldDropped);
            Debug.Log($"{EnemyType} dropped {goldDropped} gold!");
        }
        if (attacker is Player)
        {
            QuestManager.Instance?.ReportKill(EnemyType); // นับเข้าภารกิจ "ฆ่าศัตรู"
        }
        Debug.Log($"{EnemyType} has been defeated!");

        currentState?.Exit();
        SetMovementState(-1);
        agent.isStopped = true;
        knockbackVelocity = Vector3.zero;
        Collider[] colliders = GetComponentsInChildren<Collider>();
        this.enabled = false; // Disable the enemy's script to prevent further actions
        foreach (Collider collider in colliders)
        {
            collider.enabled = false;
        }
        Destroy(gameObject, 3); // Remove the enemy from the scene after 3 seconds
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, visionRange);

        Gizmos.color = new Color(1f, 0.5f, 0f); // ส้ม: ระยะที่เลิกไล่
        Gizmos.DrawWireSphere(transform.position, LoseSightRange);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // ก่อนกด Play ยังไม่มี spawnPosition (ตั้งค่าจริงใน Awake) ใช้ตำแหน่งปัจจุบันแทนไปก่อน
        Vector3 origin = Application.isPlaying ? spawnPosition : transform.position;

        if (lostSightBehavior == LostSightBehavior.StandStill)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(origin, 0.3f);
        }
        else if (patrolPoints != null && patrolPoints.Length > 0)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < patrolPoints.Length; i++)
            {
                if (patrolPoints[i] == null) continue;

                Gizmos.DrawWireSphere(patrolPoints[i].position, 0.3f);

                Transform next = patrolPoints[(i + 1) % patrolPoints.Length];
                if (next != null)
                {
                    Gizmos.DrawLine(patrolPoints[i].position, next.position);
                }
            }
        }
    }
}
