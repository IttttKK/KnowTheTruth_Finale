using System.Collections;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class Enemy : Character, IAttackAnimationListener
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

    [Header("Stagger Balance — กันโดนตีขัดจังหวะไม่รู้จบ ศัตรูจะได้มีโอกาสตีสวน")]
    [Tooltip("ง้างท่าไปกี่ % แล้วจะ 'ล็อกท่า' (super armor): หลังจุดนี้โดนตีก็ไม่กระเด็น ไม่ถูกขัด แต่ยังเสียเลือดปกติ  0 = ล็อกท่าตั้งแต่เริ่ม, 1 = ขัดได้ตลอดช่วงง้าง (เหมือนเดิม)")]
    [SerializeField, Range(0f, 1f)] private float armorStartProgress = 0.5f;
    [Tooltip("หลังกระเด็น/มึนจบแล้ว ภูมิคุ้มกันการกระเด็นต่ออีกกี่วินาที (กันโดนสะดุดซ้ำๆ จนไม่ได้ขยับ) ดาเมจยังเข้าปกติ")]
    [SerializeField, Min(0f)] private float staggerImmunity = 0.8f;

    [Header("Animator")]
    [Tooltip("ถ้า Animator ของคุณใช้ Float (เช่น Speed/MoveSpeed) คุมการเดิน ใส่ชื่อ parameter ตรงนี้ จะส่งความเร็วจริงของ NavMeshAgent (0-1) ให้ทุกเฟรม เว้นว่าง = ใช้แค่ State (Int)")]
    [SerializeField] private string speedParameter = "";

    [Header("Attack Hitbox — ดาเมจเกิดตาม Animation Event")]
    [Tooltip("เปิด = หลังง้างท่าเสร็จ จะเล่นอนิเมชันตี แล้วรอ Animation Event (HitStart/HitEnd) เปิด AttackHitbox ที่ติดบนตัว/อาวุธศัตรู ปิด = ตีทันทีหลังง้างท่าเหมือนเดิม")]
    [SerializeField] private bool useAnimationHitbox = false;
    [Tooltip("กันค้าง: ถ้า Animation Event AttackEnd ไม่มา จะจบท่าเองหลังเวลานี้ (วินาที)")]
    [SerializeField] private float maxAttackAnimationTime = 1.5f;

    [Header("Debug")]
    [Tooltip("เปิดแล้วจะ log ทุกครั้งที่เปลี่ยน state และทุกครั้งที่ส่งค่า State ไป Animator")]
    [SerializeField] private bool debugAI = false;
    [Tooltip("ดูได้ตอน Play: state ที่ศัตรูอยู่จริงตอนนี้ (อ่านอย่างเดียว)")]
    [SerializeField] private string debugStateName;

    [Header("Health Bar")]
    [SerializeField] private float healthBarWidth = 1.2f;
    [SerializeField] private float healthBarHeight = 2.2f;

    [Header("Respawn — เกิดใหม่หลังตาย")]
    [SerializeField] private bool respawn = true;
    [Tooltip("ตายแล้วเกิดใหม่หลังกี่วินาที")]
    [SerializeField, Min(0.5f)] private float respawnDelay = 10f;
    [Tooltip("ศพ/ท่าตายค้างให้เห็นกี่วินาทีก่อนหายไป")]
    [SerializeField, Min(0f)] private float corpseDuration = 3f;

    [Header("Lost Sight Behavior")]
    [SerializeField] private LostSightBehavior lostSightBehavior = LostSightBehavior.StandStill;
    [SerializeField] private Transform[] patrolPoints; // ใช้เฉพาะตอนเลือก Patrol

    private NavMeshAgent agent;
    private Animator animator;
    private Player player;
    private Vector3 spawnPosition;
    private Quaternion spawnRotation;
    private float baseAgentSpeed;
    private EnemyState currentState;
    private bool speedParameterValid;
    private AttackHitbox[] hitboxes;
    private bool waitingForAnimation;
    private bool attackAnimationDone;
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
    private bool attackCommitted;      // ง้างท่าเลยจุดล็อกแล้ว (super armor)
    private float staggerImmuneUntil;  // ช่วงภูมิคุ้มกันการกระเด็นหลังโดนสะดุด
    private float stunUntil;
    private bool stunWasStopped;

    // ท่าพิเศษที่ลูกหลานคุมเองทั้งท่า (เช่น บอสพุ่งชาร์จ/ขว้างหิน): ระหว่างนี้ state machine หยุดคิด
    private bool customAction;
    private bool aggroOnStart; // ลูกน้องที่บอสเรียกออกมา: เริ่มไล่ผู้เล่นทันที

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

    // ให้ลูกหลาน (BossEnemy) ใช้
    protected bool InCustomAction => customAction;
    protected bool IsStunnedNow => stunned;
    protected Animator EnemyAnimator => animator;
    protected float HealthBarHeight => healthBarHeight;
    protected AttackHitbox[] Hitboxes => hitboxes;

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
        spawnRotation = transform.rotation;
        baseAgentSpeed = agent != null ? agent.speed : 0f;
        ValidateAnimator();

        hitboxes = GetComponentsInChildren<AttackHitbox>(true);
        if (useAnimationHitbox && hitboxes.Length == 0)
        {
            Debug.LogWarning($"{name}: 'Use Animation Hitbox' is on but no AttackHitbox was found in children. Falling back to instant attack.");
        }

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

        TransitionTo(aggroOnStart && IsPlayerTargetable ? new ChaseState(this) : CreateInitialState());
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

        UpdateSpeedParameter();

        // มึนหลังโดนตี: หยุดคิดชั่วคราว
        if (stunned)
        {
            if (Time.time < stunUntil) return;
            stunned = false;
            agent.isStopped = stunWasStopped;
        }

        if (customAction) return; // ท่าพิเศษคุมตัวเองอยู่

        currentState?.Tick(deltaTime);
    }

    public void TransitionTo(EnemyState newState)
    {
        currentState?.Exit();
        currentState = newState;
        debugStateName = newState.GetType().Name;
        if (debugAI) Debug.Log($"{name}: -> {debugStateName}");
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

    // ตรวจ Animator ตอนเริ่ม: ถ้าตั้งค่าไม่ตรงกับโค้ด จะเตือนใน Console พร้อมบอกสิ่งที่ขาด
    private void ValidateAnimator()
    {
        if (animator == null)
        {
            Debug.LogWarning($"{name}: no Animator found on this object or its children, so no animations will play.");
            return;
        }
        if (!animator.enabled)
        {
            Debug.LogWarning($"{name}: the Animator component on '{animator.gameObject.name}' is disabled.");
        }
        if (GetComponentsInChildren<Animator>(true).Length > 1)
        {
            Debug.LogWarning($"{name}: found more than one Animator (code drives the one on '{animator.gameObject.name}'). " +
                             "If the visible model uses a different one, the 'State' parameter will change on the wrong Animator.");
        }
        if (animator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"{name}: Animator has no Controller assigned.");
            return;
        }

        if (!HasAnimatorParameter("State", AnimatorControllerParameterType.Int))
        {
            Debug.LogWarning($"{name}: Animator Controller has no Int parameter named 'State' (0 = idle, 1 = walk). " +
                             "Walk animation is driven by this parameter. Add it, or set 'Speed Parameter' to use a Float instead.");
        }

        if (!string.IsNullOrEmpty(speedParameter))
        {
            speedParameterValid = HasAnimatorParameter(speedParameter, AnimatorControllerParameterType.Float);
            if (!speedParameterValid)
            {
                Debug.LogWarning($"{name}: Animator has no Float parameter named '{speedParameter}'.");
            }
        }
    }

    private bool HasAnimatorParameter(string parameterName, AnimatorControllerParameterType type)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName && parameter.type == type) return true;
        }
        return false;
    }

    // ส่งความเร็วจริงของ agent (0-1) ให้ Animator ที่คุมการเดินด้วย Float / Blend Tree
    private void UpdateSpeedParameter()
    {
        if (animator == null || !speedParameterValid) return;

        float normalized = agent.speed > 0.01f ? Mathf.Clamp01(agent.velocity.magnitude / agent.speed) : 0f;
        animator.SetFloat(speedParameter, normalized);
    }

    // ให้แต่ละ state สั่งอนิเมชันตามที่ทำอยู่ (0 = idle, 1 = walk) ไม่ผูกกับ state ใด state หนึ่งโดยเฉพาะ
    public void SetMovementState(int state)
    {
        if (animator != null)
        {
            animator.SetInteger("State", state);
            if (debugAI) Debug.Log($"{name}: Animator 'State' = {state} (Animator on '{animator.gameObject.name}')");
        }
    }

    // ---------- Combat ----------

    // ฮุคให้ลูกหลาน override เพื่อปรับท่าโจมตี (เช่น บอสสลับเป็นท่า Slam)
    protected virtual void BeginAttackPlan() { }
    protected virtual float WindupDuration => attackWindup;
    protected virtual float TelegraphRadius => AttackExitRange;
    protected virtual bool ShowTelegraphArea => true; // ศัตรูยิงไกลปิดตัวนี้ (ไม่มีวงแดงที่พื้น)
    protected virtual bool UsesAnimationHitbox => useAnimationHitbox && hitboxes != null && hitboxes.Length > 0;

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
        attackCommitted = armorStartProgress <= 0f;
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
            if (progress >= armorStartProgress) attackCommitted = true;

            // ติดตามผู้เล่นแค่ครึ่งแรก แล้วล็อกทิศ ผู้เล่นจะหลบข้างทันถ้าไหวตัว
            if (progress < 0.5f) FacePlayer(Time.deltaTime);

            UpdateTelegraph(progress, radius);
            yield return null;
        }
        HideTelegraph();
        attackCommitted = true; // ช่วงลงมือ/เล่นท่าตี ล็อกท่าเสมอ

        // ลงมือจริง: โหมดปกติ ถ้าผู้เล่นหลุดวงแดงแล้ว (หรือกลิ้งหลบด้วย i-frame) ก็พลาด
        // โหมด Animation Hitbox: เล่นท่าตีเสมอ แล้วให้ hitbox ตัดสินว่าโดนไหม
        if (!IsDead && IsPlayerTargetable)
        {
            if (!ShowTelegraphArea || UsesAnimationHitbox || DistanceToPlayer() <= radius)
            {
                PerformAttack();
            }
        }

        // รอท่าตีเล่นจนจบ (Animation Event AttackEnd) ระหว่างนั้น hitbox ถูกเปิด-ปิดโดย HitStart/HitEnd
        if (waitingForAnimation)
        {
            float waited = 0f;
            while (waitingForAnimation && !attackAnimationDone && !IsDead && waited < maxAttackAnimationTime)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            EndHitboxes();
            waitingForAnimation = false;
        }

        lastAttackTime = Time.time;
        isAttacking = false;
        attackCommitted = false;
        attackRoutine = null;
    }

    // restartCooldown = false: ท่าที่ถูกขัด "ไม่นับว่าตีไปแล้ว" ศัตรูตีใหม่ได้ทันทีที่หายมึน (ไม่ต้องรอ cooldown ใหม่ทั้งก้อน)
    private void CancelAttack(bool restartCooldown = true)
    {
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        attackRoutine = null;
        isAttacking = false;
        attackCommitted = false;
        if (customAction)
        {
            customAction = false;
            if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
        }
        if (restartCooldown) lastAttackTime = Time.time;
        waitingForAnimation = false;
        EndHitboxes();
        HideTelegraph();
        OnAttackCancelled();
    }

    // ลูกหลาน override ได้: ท่าตีถูกขัด (โดนตีสะดุด/ตาย) เช่น RangedEnemy ยกเลิกกระสุนที่รอยิง
    protected virtual void OnAttackCancelled() { }

    // ---------- ท่าพิเศษที่ลูกหลานคุมเอง ----------

    // เริ่มท่าพิเศษ: ล็อกท่า (super armor) หยุด state machine และหยุดเดิน จนกว่า routine จะจบ
    // ตาย/ถูกยกเลิก → routine หยุดทันที และเรียก OnAttackCancelled ให้เก็บกวาด
    protected bool StartCustomAction(IEnumerator routine)
    {
        if (IsDead || isAttacking || routine == null) return false;
        attackRoutine = StartCoroutine(CustomActionRoutine(routine));
        return true;
    }

    private IEnumerator CustomActionRoutine(IEnumerator routine)
    {
        isAttacking = true;
        customAction = true;
        attackCommitted = true;
        if (agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
        }
        SetMovementState(0);

        // วน routine เองในเฟรมเดียวกัน (ไม่ซ้อน coroutine) เพื่อให้ StopCoroutine หยุดได้ทั้งก้อน
        while (routine.MoveNext()) yield return routine.Current;

        customAction = false;
        isAttacking = false;
        attackCommitted = false;
        attackRoutine = null;
        lastAttackTime = Time.time;

        if (!IsDead && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            TransitionTo(IsPlayerTargetable ? new ChaseState(this) : CreateLostSightState());
        }
    }

    // ลูกน้องที่ถูกเรียกออกมา: ไม่เกิดใหม่ เห็นไกลขึ้น ไล่ผู้เล่นทันที และให้รางวัลน้อยลง
    public void ConfigureAsSummon(float rewardScale)
    {
        respawn = false;
        aggroOnStart = true;
        visionRange = Mathf.Max(visionRange, 15f);
        rewardScale = Mathf.Clamp01(rewardScale);
        experienceReward = Mathf.RoundToInt(experienceReward * rewardScale);
        minGoldDrop = Mathf.RoundToInt(minGoldDrop * rewardScale);
        maxGoldDrop = Mathf.RoundToInt(maxGoldDrop * rewardScale);
    }

    // รับสัญญาณจาก AttackAnimationEvents (Animation Event: AttackStart / AttackEnd)
    public virtual void OnAttackStart() { }

    public virtual void OnAttackEnd()
    {
        attackAnimationDone = true;
    }

    private void EndHitboxes()
    {
        if (hitboxes == null) return;
        foreach (AttackHitbox hitbox in hitboxes)
        {
            if (hitbox != null) hitbox.End();
        }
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

        if (UsesAnimationHitbox)
        {
            // ดาเมจเกิดจาก AttackHitbox ตาม Animation Event ไม่ใช่ทันที (AttackRoutine จะรอจนท่าจบ)
            waitingForAnimation = true;
            attackAnimationDone = false;
            return;
        }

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

        // ล็อกท่าแล้ว (super armor) หรือเพิ่งโดนสะดุดไป: ไม่กระเด็น ไม่มึน (ดาเมจยังเข้าตามปกติ)
        if (attackCommitted || Time.time < staggerImmuneUntil) return;

        force *= 1f - knockbackResistance;
        direction.y = 0f;
        if (force <= 0.01f || direction.sqrMagnitude < 0.0001f) return;

        knockbackVelocity = direction.normalized * force;

        if (interruptible) CancelAttack(false); // ตีสวนทันตอนเริ่มง้างท่า = ขัดจังหวะได้ แต่ไม่โดนบังคับรอ cooldown ใหม่
        Stun(stunDuration);
        staggerImmuneUntil = Time.time + stunDuration + staggerImmunity;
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

    protected void ShowTelegraph(float radius)
    {
        EnsureTelegraph();
        telegraphRoot.gameObject.SetActive(true);
        telegraphRoot.position = transform.position + Vector3.up * 0.05f;
        telegraphOuter.transform.localScale = Vector3.one * radius * 2f;
        telegraphFill.transform.localScale = Vector3.zero;
    }

    protected void UpdateTelegraph(float progress, float radius)
    {
        if (telegraphRoot == null || !telegraphRoot.gameObject.activeSelf) return;
        telegraphRoot.position = transform.position + Vector3.up * 0.05f;
        telegraphFill.transform.localScale = Vector3.one * radius * 2f * progress;
    }

    protected void HideTelegraph()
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
        if (respawn && AllowRespawn)
        {
            EnemyRespawnManager.Schedule(this, corpseDuration, respawnDelay); // ซ่อนศพ แล้วเกิดใหม่ทีหลัง
        }
        else
        {
            Destroy(gameObject, corpseDuration); // ไม่เกิดใหม่: ลบออกจากซีน
        }
    }

    // ลูกหลาน override ได้ (BossEnemy ปิดไว้: บอสตายแล้วไม่เกิดใหม่)
    protected virtual bool AllowRespawn => true;

    // เกิดใหม่ที่จุดเดิม เลือดเต็ม สถานะเริ่มต้นใหม่ทั้งหมด (EnemyRespawnManager เรียก)
    public virtual void Respawn()
    {
        gameObject.SetActive(true);

        transform.SetPositionAndRotation(spawnPosition, spawnRotation);
        if (agent != null)
        {
            agent.enabled = true;
            agent.Warp(spawnPosition);
            agent.speed = baseAgentSpeed;
            agent.isStopped = false;
            agent.ResetPath();
        }

        foreach (Collider collider in GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = true;
        }

        Hp = MaxHp;
        damageMultiplier = 1f;
        attackSpeedMultiplier = 1f;
        knockbackVelocity = Vector3.zero;
        stunned = false;
        staggerImmuneUntil = 0f;
        lastAttackTime = float.NegativeInfinity;
        waitingForAnimation = false;
        attackAnimationDone = false;
        customAction = false;
        isAttacking = false;
        attackCommitted = false;
        HideTelegraph();

        if (animator != null)
        {
            animator.Rebind(); // ล้างท่าตายค้าง
            animator.Update(0f);
        }

        enabled = true;
        if (player == null) player = FindFirstObjectByType<Player>();
        currentState = null;
        TransitionTo(CreateInitialState());
        SetMovementState(0);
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