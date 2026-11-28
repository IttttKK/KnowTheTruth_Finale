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

    [Header("Lost Sight Behavior")]
    [SerializeField] private LostSightBehavior lostSightBehavior = LostSightBehavior.StandStill;
    [SerializeField] private Transform[] patrolPoints; // ใช้เฉพาะตอนเลือก Patrol

    private NavMeshAgent agent;
    private Animator animator;
    private Player player;
    private Vector3 spawnPosition;
    private EnemyState currentState;
    private float lastAttackTime = float.NegativeInfinity; // เก็บไว้ที่ Enemy เพื่อให้ cooldown ไม่ถูกรีเซ็ตตอนเปลี่ยน state

    public NavMeshAgent Agent => agent;
    public Player Player => player;
    public Vector3 SpawnPosition => spawnPosition;
    public float VisionRange => visionRange;
    public float AttackRange => attackRange;
    public float AttackCooldown => attackCooldown;
    public float LoseSightRange => visionRange * rangeHysteresis;
    public float AttackExitRange => attackRange * rangeHysteresis;
    public Transform[] PatrolPoints => patrolPoints;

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

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        animator = GetComponentInChildren<Animator>();
        spawnPosition = transform.position;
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

    private void Update()
    {
        currentState?.Tick(Time.deltaTime);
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

    // State เรียกตัวนี้: เช็ค cooldown ที่เดียว แล้วค่อยเรียก PerformAttack ถ้าพร้อม
    public bool TryAttack()
    {
        if (IsDead || !IsPlayerTargetable) return false;
        if (Time.time < lastAttackTime + attackCooldown) return false;

        lastAttackTime = Time.time;
        PerformAttack();
        return true;
    }

    // จุดต่อยอดสำหรับอนาคต: Enemy พันธุ์โจมตีระยะไกลแค่ override เมธอดนี้ตัวเดียว
    // (เช่น ยิงกระสุนแทนการโจมตีประชิด) โดยไม่ต้องแตะ AttackState เลย (cooldown จัดการให้โดย TryAttack แล้ว)
    public virtual void PerformAttack()
    {
        if (animator != null)
        {
            animator.SetTrigger("Attack");
        }
        Attack(player);
    }

    public override void Attack(IDamageable target)
    {
        if (target != null)
        {
            int damage = attackPoints;
            target.TakeDamage(damage, this);
            Debug.Log($"{EnemyType} attacks {(target as Component)?.name} for {damage} damage!");
        }
    }

    public override void TakeDamage(int damage, Character attacker)
    {
        if (IsDead) return;

        int effectiveDamage = Mathf.Max(damage - defensePoints, 1);
        Hp -= effectiveDamage;
        Debug.Log($"{EnemyType} takes {effectiveDamage} damage! Remaining HP: {Hp}");
        if (Hp <= 0)
        {
            Die(attacker);
        }
    }

    public override void Die(Character attacker)
    {
        if (attacker != null)
        {
            GameManager.Instance?.GainExperience(ExperienceReward);

            int goldDropped = Random.Range(minGoldDrop, maxGoldDrop + 1); // Random.Range(int,int) ไม่รวมค่า max จึง +1
            GameManager.Instance?.AddGold(goldDropped);
            Debug.Log($"{EnemyType} dropped {goldDropped} gold!");
        }
        Debug.Log($"{EnemyType} has been defeated!");

        currentState?.Exit();
        SetMovementState(-1);
        agent.isStopped = true;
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