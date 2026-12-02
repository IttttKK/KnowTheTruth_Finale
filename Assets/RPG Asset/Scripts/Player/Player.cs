using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Player : Character, IAttackAnimationListener
{
    [Header("Movement")]
    [SerializeField] private float movementSpeed = 5f;
    [SerializeField] private float rotationSpeed = 15f;
    [SerializeField] private float gravity = -19.62f;
    [SerializeField] private float jumpHeight = 1.5f;

    [Header("Double Jump")]
    [Tooltip("กระโดดกลางอากาศได้กี่ครั้ง (1 = Double Jump, 0 = ปิด)")]
    [SerializeField, Min(0)] private int maxAirJumps = 1;
    [SerializeField] private float airJumpHeight = 1.3f;
    [Tooltip("ชื่อ Trigger ใน Animator ของท่ากระโดดกลางอากาศ (ไม่มี = ใช้ท่า Jump ปกติ)")]
    [SerializeField] private string airJumpTrigger = "DoubleJump";
    private int airJumpsUsed;

    [Header("Interaction")]
    [SerializeField] private float interactRange = 2f;
    [SerializeField] private LayerMask interactableLayer;

    [Header("Combat — เล็งด้วยเมาส์ + ตีเป็นวงกว้างหน้าตัว")]
    [SerializeField] private float attackRange = 2f;
    [SerializeField, Range(10f, 360f)] private float attackAngle = 100f; // องศารวมของวงตี (ซ้าย+ขวา)
    [SerializeField] private float attackCooldown = 0.5f;
    [SerializeField] private float knockbackForce = 7f; // แรงผลักศัตรูที่โดนตี
    [SerializeField] private float aimLockDuration = 0.25f; // หลังตีให้ตัวละครหันตามเมาส์ค้างไว้ ไม่ถูกดึงกลับไปหันตามทิศเดิน
    [SerializeField] private LayerMask attackLayers = ~0;
    [Tooltip("เปิด = ตัวละครหันตามเมาส์ตลอด (แบบ twin-stick), ปิด = หันตามทิศเดิน และหันตามเมาส์เฉพาะตอนตี")]
    [SerializeField] private bool alwaysFaceMouse = false;

    [Header("Attack Animation Hitbox — ดาเมจเกิดตามจังหวะ Animation Event")]
    [Tooltip("เปิด = ไม่ตีทันทีที่คลิก แต่เล่นท่าตีแล้วรอ Animation Event (HitStart/HitEnd) เปิด AttackHitbox ที่ติดบนอาวุธ/ตัวละคร ปิด = ตีแบบวงพัดทันทีเหมือนเดิม")]
    [SerializeField] private bool useAnimationHitbox = false;
    [Tooltip("กันค้าง: ถ้า Animation Event AttackEnd ไม่มา จะปลดล็อกการตีเองหลังเวลานี้ (วินาที)")]
    [SerializeField] private float maxAttackDuration = 1.2f;

    [Header("Dodge Roll")]
    [SerializeField] private KeyCode dodgeKey = KeyCode.LeftShift;
    [SerializeField] private float dodgeDistance = 4f;
    [SerializeField] private float dodgeDuration = 0.35f;
    [SerializeField] private float dodgeCooldown = 1f;
    [Tooltip("สัดส่วนของเวลากลิ้งที่เป็นอมตะ (i-frame) นับจากจุดเริ่ม")]
    [SerializeField, Range(0f, 1f)] private float invincibleRatio = 0.8f;
    [Tooltip("ชื่อ Trigger ใน Animator (ไม่มีก็ได้ จะข้ามไปเอง)")]
    [SerializeField] private string dodgeTrigger = "Roll";
    [Tooltip("ความเร็วท่ากลิ้ง: 0 = คำนวณเองให้ท่าจบพร้อมการกลิ้ง (หาคลิปที่ชื่อมีคำว่า Roll), ใส่ตัวเลข = กำหนดเอง (1 = ปกติ)")]
    [SerializeField, Min(0f)] private float rollAnimSpeed = 0f;
    [Tooltip("ชื่อ Float ใน Animator ที่ใช้เป็นตัวคูณความเร็วของ state กลิ้ง")]
    [SerializeField] private string rollSpeedParameter = "RollSpeed";
    private float resolvedRollSpeed = 1f;

    [Header("Stamina — ใช้กับการกลิ้ง")]
    [SerializeField] private float maxStamina = 100f;
    [Tooltip("ใช้ stamina ต่อการกลิ้ง 1 ครั้ง (ถ้า stamina ไม่พอ กลิ้งไม่ได้)")]
    [SerializeField] private float dodgeStaminaCost = 30f;
    [Tooltip("ฟื้น stamina ต่อวินาที")]
    [SerializeField] private float staminaRegenPerSecond = 30f;
    [Tooltip("หลังใช้ stamina แล้วรอกี่วินาทีก่อนเริ่มฟื้น")]
    [SerializeField] private float staminaRegenDelay = 0.8f;
    [Tooltip("เปิด = ใช้ stamina จนกลิ้งต่อไม่ได้แล้ว (เหลือไม่พอค่ากลิ้ง) จะ \"หมดแรง\" ต้องรอให้ฟื้นจนเต็มก่อนถึงกลิ้งได้อีก")]
    [SerializeField] private bool exhaustUntilFull = true;
    private bool exhausted;

    [Header("Mana — ใช้กับสกิล (ดาบเวทฟันโดนแล้วได้คืน)")]
    [SerializeField] private float maxMana = 100f;
    [Tooltip("ฟื้น Mana ต่อวินาที")]
    [SerializeField] private float manaRegenPerSecond = 6f;
    private float mana;
    private float lastManaDeniedTime = -10f;

    [Header("Skills — สกิลมาจากอาวุธที่ถืออยู่ (ช่อง 1 = Q, ช่อง 2 = R)")]
    [SerializeField] private KeyCode skillKey1 = KeyCode.Q;
    [SerializeField] private KeyCode skillKey2 = KeyCode.R;
    private readonly Dictionary<SkillSO, float> skillReadyTime = new Dictionary<SkillSO, float>();
    private Coroutine skillRoutine;
    private bool skillLocked;
    private float skillLockUntil;

    [Header("Level Up Bonus (ต่อ 1 เลเวล) — ได้เมื่อ GameManager แจ้งว่าเลเวลอัป")]
    [SerializeField] private int hpPerLevel = 10;
    [SerializeField] private int attackPerLevel = 2;
    [SerializeField] private int defensePerLevel = 0; // ระวัง: DEF สูงเกินจะทำให้ศัตรูตีไม่เข้า (ดาเมจ = ATK - DEF)

    private CharacterController controller;
    private Animator animator;
    private Vector3 velocity;
    private bool isGrounded;
    private int appliedLevel = 1;

    // combat state
    private float nextAttackTime;
    private float facingLockUntil;
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();
    private AttackHitbox[] hitboxes;
    private bool attackInProgress;
    private float attackFailsafeTime;

    // dodge state
    private bool isDodging;

    [Header("Stun — โดนท่าที่ทำให้มึน (เช่น Slam ของบอส)")]
    [Tooltip("ชื่อ Bool ใน Animator ที่คุมท่ามึน (Any State → Dizzy เมื่อ true)")]
    [SerializeField] private string stunnedParameter = "Stunned";
    private float stunEndTime;
    private bool isStunned;
    private float dodgeEndTime;
    private float nextDodgeTime;
    private float invincibleUntil;
    private Vector3 dodgeDirection;
    private bool hasDodgeTrigger;

    private float stamina;
    private float nextStaminaRegenTime;
    private float lastStaminaDeniedTime = -10f;

    public float Stamina => stamina;
    public bool IsExhausted => exhausted;
    public float MaxStamina => maxStamina;
    public float LastStaminaDeniedTime => lastStaminaDeniedTime; // ให้ HUD กะพริบแดงตอนกลิ้งไม่ได้
    public bool IsDodging => isDodging;
    public float Mana => mana;
    public float MaxMana => maxMana;
    public float LastManaDeniedTime => lastManaDeniedTime;
    public const int SkillSlotCount = 2;
    public Vector3 AimDirection => GetAimDirection();
    // จุดปล่อยกระสุน: ระดับอก ยื่นไปข้างหน้าเล็กน้อย
    public Vector3 ProjectileOrigin => transform.position + Vector3.up * 1.1f + FlatForward() * 0.6f;
    public bool IsStunned => isStunned;
    public bool IsAttacking => attackInProgress;
    public bool IsInvincible => Time.time < invincibleUntil;
    public bool IsGrounded => isGrounded; // บอส: คลื่นกระแทกโดนเฉพาะตอนยืนบนพื้น (ต้องกระโดดหลบ)

    // ดาเมจที่กลิ้งหลบไม่ได้ (เช่น คลื่นกระแทกของบอสที่ต้องกระโดดหลบ)
    public void TakeUnblockableDamage(int damage, Character attacker)
    {
        float saved = invincibleUntil;
        invincibleUntil = 0f;
        TakeDamage(damage, attacker);
        invincibleUntil = Mathf.Max(invincibleUntil, saved);
    }

    protected override Color DamageTextColor => new Color(1f, 0.35f, 0.3f);

    // กระเป๋า: สร้างให้อัตโนมัติครั้งแรกที่มีคนเรียกใช้
    private Inventory inventory;
    public Inventory Inventory
    {
        get
        {
            if (inventory == null)
            {
                inventory = GetComponent<Inventory>();
                if (inventory == null) inventory = gameObject.AddComponent<Inventory>();
            }
            return inventory;
        }
    }

    [Header("Equipment")]
    [SerializeField] private Transform weaponSocket; // จุดยึดที่มือขวา (child ของ bone มือขวา)
    [SerializeField] private Transform shieldSocket; // จุดยึดที่มือซ้าย (child ของ bone มือซ้าย)
    [Tooltip("(ไม่บังคับ) จุดยึดอาวุธมือซ้าย เช่น ธนู ไม่ใส่ = ใช้ Shield Socket")]
    [SerializeField] private Transform leftHandWeaponSocket;
    private Coroutine pendingShotRoutine;
    private bool hasAttackSpeedParam;

    [Header("Dual Wield — ฟันซ้าย/ขวาสลับกัน")]
    [Tooltip("Trigger ท่าฟันมือซ้าย (ใน Animator เป็นท่าฟันเดิมแบบ Mirror)")]
    [SerializeField] private string dualWieldLeftTrigger = "AttackLeft";
    [Tooltip("หยุดตีนานเกินเวลานี้ (วินาที) คอมโบเริ่มใหม่จากมือขวา")]
    [SerializeField] private float dualComboResetTime = 1.2f;
    private bool nextSwingLeft;
    private float lastSwingTime = -10f;

    [Header("Unarmed — มือเปล่า (ไม่มีอาวุธ): ต่อยซ้าย/ขวาสลับ ไม่มีสกิล")]
    [SerializeField] private string punchRightTrigger = "PunchRight";
    [SerializeField] private string punchLeftTrigger = "PunchLeft";
    [Tooltip("หมัดโดนหลังคลิกกี่วินาที (ให้ตรงกับท่าต่อย)")]
    [SerializeField] private float punchHitDelay = 0.2f;
    [Tooltip("ระยะต่อย (สั้นกว่าระยะฟันอาวุธ)")]
    [SerializeField] private float punchRange = 1.4f;
    private bool nextPunchLeft;
    private float lastPunchTime = -10f;
    private Coroutine punchRoutine;
    private RuntimeAnimatorController baseAnimatorController; // Controller ตั้งต้น (ใช้ตอนอาวุธไม่มี Override)

    // บัฟเพิ่ม ATK ชั่วคราว (เช่น Blood Rage ของขวาน)
    private int attackBuffAmount;
    private float attackBuffEndTime;
    private string attackBuffName;
    [SerializeField] private EquipmentSO equippedWeapon;
    [SerializeField] private EquipmentSO equippedShield;
    private GameObject equippedWeaponModel;
    private GameObject equippedShieldModel;

    public EquipmentSO EquippedWeapon => equippedWeapon;
    public EquipmentSO EquippedShield => equippedShield;

    protected override void Start()
    {
        base.Start();
        Debug.Log($"{IdentityName} has entered the game!");
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        hasDodgeTrigger = HasAnimatorParameter(dodgeTrigger);
        hasAttackSpeedParam = HasAnimatorParameter("AttackSpeed");
        baseAnimatorController = animator != null ? animator.runtimeAnimatorController : null;
        resolvedRollSpeed = ResolveRollSpeed();

        stamina = maxStamina;
        exhausted = false;
        if (FindFirstObjectByType<StaminaHud>() == null) gameObject.AddComponent<StaminaHud>(); // แถบ stamina บนจอ
        if (GetComponent<InteractPromptUI>() == null) gameObject.AddComponent<InteractPromptUI>(); // ป้าย "[E] ..." เหนือของที่กดได้
        mana = maxMana;
        if (FindFirstObjectByType<ManaHud>() == null) gameObject.AddComponent<ManaHud>();       // แถบ Mana
        if (FindFirstObjectByType<SkillBarUI>() == null) gameObject.AddComponent<SkillBarUI>(); // ช่องสกิล Q / R

        hitboxes = GetComponentsInChildren<AttackHitbox>(true);
        if (useAnimationHitbox && hitboxes.Length == 0)
        {
            Debug.LogWarning("Player: 'Use Animation Hitbox' is on but no AttackHitbox was found in children. Falling back to instant arc attack.");
        }

        // ของที่ใส่ไว้ใน Inspector ตั้งแต่ต้น: สวมจริงผ่าน Equip() เพื่อให้โบนัสและโมเดลถูกนับ
        EquipmentSO startWeapon = equippedWeapon;
        EquipmentSO startShield = equippedShield;
        equippedWeapon = null;
        equippedShield = null;
        if (startWeapon != null) Equip(startWeapon);
        if (startShield != null) Equip(startShield);

        // ตั้งค่า UI เลือดให้ตรงกับสถานะเริ่มต้นของ Player ตั้งแต่ตอนเข้าเกม (exp/level เริ่มต้นถูกตั้งค่าโดย GameManager เอง)
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
    }

    void Update()
    {
        // บัฟหมดเวลา / ความเร็วท่าตี (ทำก่อนเช็คสตั้นหรือกลิ้ง ให้นับเวลาเสมอ)
        if (attackBuffAmount != 0 && Time.time >= attackBuffEndTime) EndAttackBuff();
        if (hasAttackSpeedParam) animator.SetFloat("AttackSpeed", AttackSpeedMultiplier);

        Vector3 currentVelocity = velocity;
        currentVelocity.y += gravity * Time.deltaTime;
        velocity = currentVelocity;
        controller.Move(velocity * Time.deltaTime);

        isGrounded = controller.isGrounded;
        if (isGrounded && velocity.y < 0)
        {
            airJumpsUsed = 0; // แตะพื้น: คืนสิทธิ์กระโดดกลางอากาศ
            currentVelocity = velocity;
            currentVelocity.y = -2f;
            velocity = currentVelocity;
        }

        RegenStamina();
        RegenMana();

        // กันค้าง: ถ้า Animation Event AttackEnd ไม่มา ปลดล็อกการตีเอง
        if (attackInProgress && Time.time >= attackFailsafeTime) EndAttack();

        // ติดสตั้น: ขยับไม่ได้ ตี/กลิ้ง/กระโดด/โต้ตอบไม่ได้ จนกว่าจะหมดเวลา
        if (isStunned)
        {
            if (Time.time >= stunEndTime) EndStun();
            else
            {
                animator.SetFloat("MoveSpeed", 0f);
                return;
            }
        }

        // ระหว่างกลิ้ง: ล็อกการควบคุมทั้งหมด (เดิน/ตี/กระโดด/โต้ตอบ) จนกว่าจะกลิ้งเสร็จ
        if (isDodging)
        {
            UpdateDodge();
            return;
        }

        // ระหว่างร่าย/พุ่งสกิล: ล็อกการควบคุม
        if (skillLocked || Time.time < skillLockUntil)
        {
            animator.SetFloat("MoveSpeed", 0f);
            return;
        }

        float moveX = Input.GetAxisRaw("Horizontal");
        float moveZ = Input.GetAxisRaw("Vertical");
        Vector3 moveDirection = new Vector3(moveX, 0f, moveZ).normalized;

        if (Input.GetKeyDown(dodgeKey) && TryStartDodge(moveDirection))
        {
            return;
        }

        Movement(moveDirection);
        HandleFacing(moveDirection);

        if (Input.GetButtonDown("Jump"))
        {
            if (isGrounded)
            {
                Jump();
            }
            else if (airJumpsUsed < maxAirJumps)
            {
                AirJump();
            }
        }
        if (Input.GetKeyDown(KeyCode.E))
        {
            Interaction();
        }
        if (Input.GetKeyDown(skillKey1))
        {
            TryUseSkill(0);
        }
        else if (Input.GetKeyDown(skillKey2))
        {
            TryUseSkill(1);
        }
        else if (Input.GetMouseButton(0)) // กดค้างได้ ตีซ้ำตาม cooldown
        {
            TryAttack();
        }
    }

    // ---------- Movement ----------

    public void Movement(Vector3 moveDirection)
    {
        controller.Move(moveDirection * movementSpeed * Time.deltaTime);
        animator.SetFloat("MoveSpeed", moveDirection.magnitude);
    }

    public void Turn(Vector3 moveDirection)
    {
        if (moveDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
        }
    }

    private void HandleFacing(Vector3 moveDirection)
    {
        if (attackInProgress || Time.time < facingLockUntil) return; // กำลังตี/เพิ่งตี: คงทิศที่หันตามเมาส์ไว้ก่อน

        if (alwaysFaceMouse)
        {
            Quaternion target = Quaternion.LookRotation(GetAimDirection());
            transform.rotation = Quaternion.Slerp(transform.rotation, target, rotationSpeed * Time.deltaTime);
        }
        else
        {
            Turn(moveDirection);
        }
    }

    public void Jump()
    {
        Vector3 currentVelocity = velocity;
        currentVelocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        velocity = currentVelocity;
        animator.SetTrigger("Jump");
    }

    // กระโดดครั้งที่ 2 กลางอากาศ: ตั้งความเร็วขึ้นใหม่ (ไม่สนว่ากำลังตกเร็วแค่ไหน) แล้วเล่นท่าตีลังกา
    public void AirJump()
    {
        airJumpsUsed++;

        Vector3 currentVelocity = velocity;
        currentVelocity.y = Mathf.Sqrt(airJumpHeight * -2f * gravity);
        velocity = currentVelocity;

        animator.ResetTrigger("Jump");
        if (HasAnimatorParameter(airJumpTrigger)) animator.SetTrigger(airJumpTrigger);
        else animator.SetTrigger("Jump");
        AudioManager.Play(Sfx.Dodge);
    }

    // ---------- Aiming ----------

    // ทิศจากตัวผู้เล่นไปยังตำแหน่งเมาส์บนพื้น (ระนาบแนวนอนที่ระดับเท้า) ไม่เอาแกน Y
    private Vector3 GetAimDirection()
    {
        Camera cam = Camera.main;
        if (cam != null)
        {
            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            Ray ray = cam.ScreenPointToRay(Input.mousePosition);
            if (groundPlane.Raycast(ray, out float enter))
            {
                Vector3 direction = ray.GetPoint(enter) - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > 0.01f)
                {
                    return direction.normalized;
                }
            }
        }
        return FlatForward();
    }

    private Vector3 FlatForward()
    {
        Vector3 forward = transform.forward;
        forward.y = 0f;
        return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
    }

    // ---------- Combat ----------

    private void TryAttack()
    {
        if (attackInProgress || Time.time < nextAttackTime) return;

        EquipmentSO weapon = equippedWeapon;
        bool ranged = weapon != null && weapon.weaponType == WeaponType.Bow;

        // ธนูที่ตั้ง Mana Per Shot: Mana ไม่พอ = ยิงไม่ได้ (รอสั้นๆ กันข้อความเด้งรัว)
        if (ranged && weapon.manaPerShot > 0 && !TrySpendMana(weapon.manaPerShot))
        {
            nextAttackTime = Time.time + 0.3f;
            return;
        }

        float cooldown = weapon != null && weapon.attackCooldown > 0f ? weapon.attackCooldown : attackCooldown;
        nextAttackTime = Time.time + cooldown / AttackSpeedMultiplier;

        // หันไปทางเมาส์ทันทีแล้วล็อกทิศไว้ช่วงสั้นๆ ให้ภาพตรงกับทิศที่ตีจริง
        Vector3 aim = GetAimDirection();
        transform.rotation = Quaternion.LookRotation(aim);
        facingLockUntil = Time.time + aimLockDuration;

        PlayActionTrigger(ranged ? weapon.attackTrigger : MeleeSwingTrigger(weapon));

        if (ranged)
        {
            FireWeapon(weapon, aim);
            return;
        }

        AudioManager.Play(Sfx.Swing);

        // มือเปล่า: ต่อย (ท่าต่อยไม่มี Animation Event จึงตัดสินโดนด้วยวงหน้าตัวหลังหน่วงเวลาสั้นๆ)
        if (weapon == null)
        {
            if (punchRoutine != null) StopCoroutine(punchRoutine);
            punchRoutine = StartCoroutine(DelayedPunch(aim));
            return;
        }

        if (useAnimationHitbox && hitboxes != null && hitboxes.Length > 0)
        {
            attackInProgress = true;
            attackFailsafeTime = Time.time + maxAttackDuration;
            return; // ดาเมจเกิดตอน Animation Event (HitStart..HitEnd) เปิด AttackHitbox
        }

        ArcAttack(aim, attackRange);
    }

    private IEnumerator DelayedPunch(Vector3 aim)
    {
        if (punchHitDelay > 0f) yield return new WaitForSeconds(punchHitDelay);
        punchRoutine = null;
        if (!IsDead && !isStunned && equippedWeapon == null) ArcAttack(aim, punchRange);
    }

    // ตีเป็นวงพัดหน้าตัว (ใช้กับอาวุธระยะประชิดเมื่อไม่ได้ใช้ AttackHitbox และกับการต่อยมือเปล่า)
    private void ArcAttack(Vector3 aim, float range)
    {
        // ตีเป็นวงกว้าง: หาทุกอย่างในรัศมี แล้วกรองเฉพาะที่อยู่ในมุมหน้าตัว (ตีได้หลายเป้าหมายพร้อมกัน)
        Vector3 origin = transform.position + transform.up * 0.8f;
        Collider[] colliders = Physics.OverlapSphere(origin, range, attackLayers, QueryTriggerInteraction.Ignore);

        int hitCount = 0;
        hitTargets.Clear();
        foreach (Collider col in colliders)
        {
            if (col.transform.IsChildOf(transform)) continue; // ไม่ตีตัวเอง/อาวุธที่ถือ

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            Vector3 toTarget = col.ClosestPointOnBounds(origin) - origin;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.0001f && Vector3.Angle(aim, toTarget) > attackAngle * 0.5f) continue;

            if (!hitTargets.Add(target)) continue; // เป้าหมายที่มีหลาย collider โดนครั้งเดียว

            Attack(target);
            hitCount++;

            // ผลักศัตรูถอยหลัง (ตัวที่ตายแล้วจะข้ามเอง)
            Character targetCharacter = target as Character;
            if (targetCharacter != null)
            {
                Vector3 push = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : aim;
                targetCharacter.ApplyKnockback(push, knockbackForce);
            }
        }

        if (hitCount > 0)
        {
            AudioManager.Play(Sfx.Hit);
            NotifyMeleeHit(hitCount);
        }
    }

    // ฟันโดนศัตรู (เรียกจากการตีแบบวงพัด และจาก AttackHitbox): ดาบเวทได้ Mana คืนตามจำนวนตัวที่โดน
    public void NotifyMeleeHit(int targets = 1)
    {
        if (equippedWeapon == null || targets <= 0) return;
        if (equippedWeapon.manaOnHit > 0f) RestoreMana(equippedWeapon.manaOnHit * targets);

        // ถืออาวุธคู่: ตีโดนได้เลือดคืน % ของ Max HP ต่อเป้าหมาย
        if (IsDualWielding && equippedWeapon.dualWieldLifeStealPercent > 0f && !IsDead)
        {
            int heal = Mathf.Max(1, Mathf.RoundToInt(MaxHp * equippedWeapon.dualWieldLifeStealPercent / 100f)) * targets;
            Heal(heal);
        }
    }

    // ---------- Dual Wield / Buffs ----------

    // ถืออาวุธคู่: มือขวาและมือซ้าย (ช่องโล่) เป็นอาวุธที่ติ๊ก Dual Wield ทั้งคู่
    public bool IsDualWielding => equippedWeapon != null && equippedWeapon.dualWield
        && equippedShield != null && equippedShield.slot == EquipSlot.Weapon && equippedShield.dualWield;
    public float AttackSpeedMultiplier => (IsDualWielding ? 1f + equippedWeapon.dualWieldAttackSpeedBonus : 1f) + ArmorAttackSpeedBonus;

    // ข้อความสถานะบัฟ (แสดงเหนือช่องสกิล)
    public string BuffStatusText
    {
        get
        {
            string text = "";
            if (IsDualWielding) text += $"Dual Wield  +{Mathf.RoundToInt(equippedWeapon.dualWieldAttackSpeedBonus * 100f)}% ATK SPD";
            if (attackBuffAmount != 0)
            {
                if (text.Length > 0) text += "    ";
                text += $"<color=#FF6060>{attackBuffName} +{attackBuffAmount} ATK  {Mathf.CeilToInt(attackBuffEndTime - Time.time)}s</color>";
            }
            return text;
        }
    }

    // เพิ่ม ATK เป็น % ชั่วคราว (ใช้ซ้ำระหว่างบัฟ = รีเซ็ตเวลาและคำนวณใหม่)
    public void ApplyAttackBuff(string buffName, float percent, float duration)
    {
        EndAttackBuff();
        attackBuffAmount = Mathf.Max(1, Mathf.RoundToInt(attackPoints * percent));
        attackPoints += attackBuffAmount;
        attackBuffEndTime = Time.time + duration;
        attackBuffName = buffName;
        FloatingText.Spawn(transform.position + Vector3.up * (FeedbackHeight + 0.5f), $"{buffName.ToUpper()}! +{attackBuffAmount} ATK", new Color(1f, 0.3f, 0.25f), 5.5f, 1.4f);
    }

    private void EndAttackBuff()
    {
        if (attackBuffAmount == 0) return;
        attackPoints -= attackBuffAmount;
        attackBuffAmount = 0;
    }

    public bool CanSpendHealth(int amount) => !IsDead && Hp - amount >= 1;

    // จ่ายเลือด (สกิลแลกเลือด) เลือดต้องเหลืออย่างน้อย 1
    public bool TrySpendHealth(int amount)
    {
        if (!CanSpendHealth(amount))
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "Not enough HP", new Color(1f, 0.4f, 0.4f), 4f, 0.9f);
            return false;
        }
        Hp -= amount;
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
        FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "-" + amount, new Color(0.85f, 0.1f, 0.1f), 5f, 1f);
        return true;
    }

    // ธนู: ยิงลูกธนู (ดาเมจ = ATK × Damage Multiplier ของอาวุธ)
    private void FireWeapon(EquipmentSO weapon, Vector3 aim)
    {
        float delay = weapon.fireDelay / Mathf.Max(0.1f, AttackSpeedMultiplier); // ตีเร็วขึ้น = ปล่อยลูกเร็วขึ้นด้วย
        if (delay > 0f)
        {
            // รอให้ท่าง้างธนูถึงจังหวะปล่อย แล้วค่อยยิง (หันค้างทางเดิมระหว่างรอ)
            facingLockUntil = Mathf.Max(facingLockUntil, Time.time + delay + 0.1f);
            CancelPendingShot();
            pendingShotRoutine = StartCoroutine(DelayedShot(weapon, aim, delay));
            return;
        }
        SpawnArrow(weapon, aim);
    }

    private IEnumerator DelayedShot(EquipmentSO weapon, Vector3 aim, float delay)
    {
        yield return new WaitForSeconds(delay);
        pendingShotRoutine = null;
        if (!IsDead && equippedWeapon == weapon) SpawnArrow(weapon, aim);
    }

    // ยกเลิกลูกที่กำลังง้าง (โดนตี, กลิ้ง, โดนสตั้น, ใช้สกิล)
    private void CancelPendingShot()
    {
        if (pendingShotRoutine != null) StopCoroutine(pendingShotRoutine);
        pendingShotRoutine = null;
    }

    private void SpawnArrow(EquipmentSO weapon, Vector3 aim)
    {
        int damage = Mathf.Max(1, Mathf.RoundToInt(AttackPoints * weapon.damageMultiplier));
        PlayerProjectile.Shape shape = PlayerProjectile.Shape.Arrow;
        PlayerProjectile.Spawn(this, weapon.projectilePrefab, ProjectileOrigin, aim, damage,
            weapon.projectileSpeed, weapon.projectileRange, weapon.projectileColor, shape, false, 0f, knockbackForce * 0.5f);
        AudioManager.Play(Sfx.Shoot);
    }

    // ท่าฟันปกติ: ถืออาวุธคู่ = สลับ ขวา → ซ้าย → ขวา ... (หยุดตีนานคอมโบเริ่มใหม่ที่มือขวา)
    private string MeleeSwingTrigger(EquipmentSO weapon)
    {
        // มือเปล่า: ต่อยขวา/ซ้ายสลับกัน (ไม่มี parameter ต่อยใน Animator = ใช้ท่า Attack)
        if (weapon == null)
        {
            if (!HasAnimatorParameter(punchRightTrigger)) return "Attack";
            if (Time.time - lastPunchTime > dualComboResetTime) nextPunchLeft = false;
            lastPunchTime = Time.time;
            string punch = nextPunchLeft && HasAnimatorParameter(punchLeftTrigger) ? punchLeftTrigger : punchRightTrigger;
            nextPunchLeft = !nextPunchLeft;
            return punch;
        }

        string rightTrigger = weapon.attackTrigger;
        if (!IsDualWielding || !HasAnimatorParameter(dualWieldLeftTrigger))
        {
            nextSwingLeft = false;
            return rightTrigger;
        }

        if (Time.time - lastSwingTime > dualComboResetTime) nextSwingLeft = false;
        lastSwingTime = Time.time;

        string trigger = nextSwingLeft ? dualWieldLeftTrigger : rightTrigger;
        nextSwingLeft = !nextSwingLeft;
        return trigger;
    }

    // เล่น Trigger ที่ตั้งไว้ ถ้า Animator ไม่มี parameter ชื่อนั้น ใช้ "Attack" แทน (เว้นว่าง = ไม่เล่น)
    private void PlayActionTrigger(string trigger)
    {
        if (string.IsNullOrEmpty(trigger)) return;
        animator.SetTrigger(HasAnimatorParameter(trigger) ? trigger : "Attack");
    }

    // ---------- Mana ----------

    private void RegenMana()
    {
        if (mana < maxMana) mana = Mathf.Min(maxMana, mana + ManaRegenPerSecond * Time.deltaTime);
    }

    public bool TrySpendMana(int amount)
    {
        if (amount <= 0) return true;
        if (mana < amount)
        {
            if (Time.time - lastManaDeniedTime > 0.8f)
            {
                FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "No mana", new Color(0.5f, 0.7f, 1f), 4f, 0.8f);
            }
            lastManaDeniedTime = Time.time;
            return false;
        }
        mana -= amount;
        return true;
    }

    public void RestoreMana(float amount)
    {
        mana = Mathf.Clamp(mana + amount, 0f, maxMana);
    }

    // ---------- Skills ----------

    public static string SkillKeyLabel(int slot)
    {
        return slot == 0 ? "Q" : slot == 1 ? "R" : (slot + 1).ToString();
    }

    // สกิลในช่องนี้ของอาวุธที่ถืออยู่ (อาวุธไม่ได้ใส่สกิล = สกิลพื้นฐานตามประเภทอาวุธ)
    public SkillSO GetSkill(int slot)
    {
        if (equippedWeapon == null) return null; // มือเปล่า: ไม่มีสกิล
        SkillSO[] skills = DefaultSkills.For(equippedWeapon);
        return skills != null && slot >= 0 && slot < skills.Length ? skills[slot] : null;
    }

    // คูลดาวน์จริงหลังหัก Cooldown Reduction จากเกราะ
    public float GetSkillCooldownDuration(SkillSO skill)
    {
        return skill == null ? 0f : skill.cooldown * (1f - CooldownReduction);
    }

    public float GetSkillCooldownRemaining(int slot)
    {
        SkillSO skill = GetSkill(slot);
        if (skill == null || !skillReadyTime.TryGetValue(skill, out float ready)) return 0f;
        return Mathf.Max(0f, ready - Time.time);
    }

    private void TryUseSkill(int slot)
    {
        SkillSO skill = GetSkill(slot);
        if (skill == null) return;

        if (GetSkillCooldownRemaining(slot) > 0f) return;
        if (!skill.CanActivate(this))
        {
            string reason = skill.CannotActivateMessage;
            if (!string.IsNullOrEmpty(reason)) FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, reason, new Color(1f, 0.4f, 0.4f), 4f, 0.9f);
            return;
        }
        if (!TrySpendMana(skill.manaCost)) return;

        skillReadyTime[skill] = Time.time + GetSkillCooldownDuration(skill);
        EndAttack(); // สกิลตัดท่าตีปกติได้

        Vector3 aim = GetAimDirection();
        transform.rotation = Quaternion.LookRotation(aim);
        facingLockUntil = Time.time + Mathf.Max(aimLockDuration, skill.castLockDuration);
        skillLockUntil = Time.time + skill.castLockDuration;
        PlayActionTrigger(skill.animationTrigger);

        if (skillRoutine != null) StopCoroutine(skillRoutine);
        skillRoutine = StartCoroutine(RunSkill(skill, aim));
    }

    private IEnumerator RunSkill(SkillSO skill, Vector3 aim)
    {
        yield return skill.Execute(this, aim);
        skillRoutine = null;
    }

    // ยกเลิกสกิลที่กำลังทำงาน (ตาย, เกิดใหม่, โดนสตั้น, วาร์ป)
    private void CancelSkill()
    {
        if (skillRoutine != null) StopCoroutine(skillRoutine);
        skillRoutine = null;
        skillLocked = false;
        skillLockUntil = 0f;
    }

    // ให้สกิลเรียกใช้ (เช่น Dash Strike)
    public void BeginSkillLock() { skillLocked = true; }
    public void EndSkillLock() { skillLocked = false; }
    public void MoveBy(Vector3 delta) { if (controller != null && controller.enabled) controller.Move(delta); }
    public void SetInvincibleFor(float seconds) { invincibleUntil = Mathf.Max(invincibleUntil, Time.time + seconds); }

    // รับสัญญาณจาก AttackAnimationEvents (Animation Event: AttackStart / AttackEnd)
    public void OnAttackStart()
    {
        attackInProgress = true;
        attackFailsafeTime = Time.time + maxAttackDuration;
    }

    public void OnAttackEnd()
    {
        EndAttack();
    }

    // ปลดล็อกการตีและปิด hitbox ทุกอัน (เรียกเมื่อจบท่า, ถูกตีสะดุด, กลิ้ง, ตาย, เกิดใหม่)
    private void EndAttack()
    {
        attackInProgress = false;
        CancelPendingShot();
        if (punchRoutine != null) StopCoroutine(punchRoutine);
        punchRoutine = null;
        if (hitboxes == null) return;
        foreach (AttackHitbox hitbox in hitboxes)
        {
            if (hitbox != null) hitbox.End();
        }
    }

    // ---------- Stamina ----------

    // ฟื้น stamina เมื่อพ้นช่วงรอ และไม่ได้กำลังกลิ้ง
    private void RegenStamina()
    {
        if (isDodging || stamina >= maxStamina || Time.time < nextStaminaRegenTime) return;
        stamina = Mathf.Min(maxStamina, stamina + staminaRegenPerSecond * Time.deltaTime);
        if (exhausted && stamina >= maxStamina) exhausted = false;
    }

    private void DenyDodge()
    {
        // ข้อความเตือนไม่ให้รัวทุกเฟรมถ้ากดค้าง
        if (Time.time - lastStaminaDeniedTime > 0.8f)
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, exhausted ? "Exhausted" : "No stamina", new Color(1f, 0.7f, 0.3f), 4f, 0.8f);
        }
        lastStaminaDeniedTime = Time.time;
    }

    // ---------- Dodge Roll ----------

    private bool TryStartDodge(Vector3 moveDirection)
    {
        if (!isGrounded || Time.time < nextDodgeTime) return false;

        // stamina ไม่พอ: กลิ้งไม่ได้ (เช็คหลังเงื่อนไข cooldown/พื้น เพื่อไม่หัก stamina โดยเปล่าประโยชน์)
        float cost = Mathf.Min(dodgeStaminaCost, maxStamina);
        if (exhausted || stamina < cost)
        {
            DenyDodge();
            return false;
        }
        stamina -= cost;
        nextStaminaRegenTime = Time.time + staminaRegenDelay;

        // ใช้จนกลิ้งครั้งต่อไปไม่ไหวแล้ว = หมดแรง ต้องรอเต็มก่อน
        if (exhaustUntilFull && stamina < cost) exhausted = true;

        EndAttack(); // กลิ้งตัดท่าตีได้ (hitbox ปิดทันที)

        // กลิ้งไปทางที่กดเดินอยู่ ถ้าไม่ได้กดอะไรให้กลิ้งไปข้างหน้า
        dodgeDirection = moveDirection != Vector3.zero ? moveDirection : FlatForward();

        isDodging = true;
        dodgeEndTime = Time.time + dodgeDuration;
        invincibleUntil = Time.time + dodgeDuration * invincibleRatio;
        nextDodgeTime = Time.time + dodgeCooldown;

        transform.rotation = Quaternion.LookRotation(dodgeDirection);
        AudioManager.Play(Sfx.Dodge);
        if (hasDodgeTrigger)
        {
            if (HasAnimatorParameter(rollSpeedParameter)) animator.SetFloat(rollSpeedParameter, resolvedRollSpeed);
            animator.SetTrigger(dodgeTrigger);
        }
        return true;
    }

    private void UpdateDodge()
    {
        if (Time.time >= dodgeEndTime)
        {
            isDodging = false;
            return;
        }

        float dodgeSpeed = dodgeDistance / Mathf.Max(dodgeDuration, 0.01f);
        controller.Move(dodgeDirection * dodgeSpeed * Time.deltaTime);
    }

    // ---------- Stun ----------

    // ทำให้ผู้เล่นมึน duration วินาที (กำลังกลิ้ง i-frame อยู่ = หลบได้, โดนซ้ำระหว่างมึน = ต่อเวลาเป็นค่าที่ยาวกว่า)
    public bool Stun(float duration)
    {
        if (IsDead || IsInvincible || duration <= 0f) return false;

        stunEndTime = Mathf.Max(stunEndTime, Time.time + duration);
        if (isStunned) return true;

        isStunned = true;
        isDodging = false;
        EndAttack();
        CancelSkill();
        animator.ResetTrigger("Hit"); // ไม่ให้ท่าโดนตีค้างคิวไว้เล่นหลังหายมึน
        if (HasAnimatorParameter(stunnedParameter)) animator.SetBool(stunnedParameter, true);
        else Debug.LogWarning($"Player: Animator has no Bool parameter '{stunnedParameter}' for the stun animation.");

        FloatingText.Spawn(transform.position + Vector3.up * (FeedbackHeight + 0.4f), "STUNNED", new Color(1f, 0.85f, 0.2f), 5.5f, duration);
        return true;
    }

    private void EndStun()
    {
        isStunned = false;
        stunEndTime = 0f;
        if (HasAnimatorParameter(stunnedParameter)) animator.SetBool(stunnedParameter, false);
    }

    // ท่ากลิ้งในคลิปมักยาวกว่าการกลิ้งจริง (dodgeDuration) ทำให้ตัวไถลไปจบแล้วท่ายังกลิ้งไม่ถึงไหน
    // → เร่งท่าให้ส่วนหลักของท่า (~85%) จบพร้อมการกลิ้ง
    private float ResolveRollSpeed()
    {
        if (rollAnimSpeed > 0f) return rollAnimSpeed;
        if (animator == null || animator.runtimeAnimatorController == null) return 1f;

        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (clip != null && clip.name.ToLowerInvariant().Contains("roll"))
            {
                float speed = clip.length * 0.85f / Mathf.Max(dodgeDuration, 0.05f);
                return Mathf.Clamp(speed, 0.5f, 4f);
            }
        }
        return 1f;
    }

    private bool HasAnimatorParameter(string parameterName)
    {
        if (animator == null || string.IsNullOrEmpty(parameterName)) return false;

        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.name == parameterName) return true;
        }
        return false;
    }

    // ---------- Interaction ----------

    void Interaction()
    {
        IInteractable interactable = FindInteractable(out Collider hitCollider);
        if (interactable != null)
        {
            Debug.Log("Interacted with: " + hitCollider.name);
            interactable.Use(this);
        }
    }

    // หาสิ่งที่กด E ได้ตอนนี้ (ปุ่ม E และป้าย InteractPromptUI ใช้เมธอดเดียวกัน)
    // 1) ของที่อยู่ตรงหน้า (ยิง ray ไปข้างหน้าเหมือนเดิม)  2) ถ้าไม่มี เอาอันที่ใกล้ที่สุดในรัศมี interactRange
    public IInteractable FindInteractable(out Collider hitCollider)
    {
        hitCollider = null;
        Vector3 origin = transform.position + transform.up * 0.8f;

        if (Physics.Raycast(origin, transform.forward, out RaycastHit hit, interactRange, interactableLayer))
        {
            IInteractable front = hit.collider.GetComponentInParent<IInteractable>();
            if (front != null)
            {
                hitCollider = hit.collider;
                return front;
            }
        }

        IInteractable best = null;
        float bestDistance = float.MaxValue;
        foreach (Collider col in Physics.OverlapSphere(origin, interactRange, interactableLayer))
        {
            if (col.transform.IsChildOf(transform)) continue; // ไม่นับตัวเอง

            IInteractable candidate = col.GetComponentInParent<IInteractable>();
            if (candidate == null) continue;

            float distance = (col.ClosestPoint(origin) - origin).sqrMagnitude;
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = candidate;
                hitCollider = col;
            }
        }
        return best;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position + transform.up * 0.8f;

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(origin, transform.forward * interactRange);

        // ขอบวงตี (แดง): ใช้ปรับ attackRange / attackAngle ให้เหมาะ
        Gizmos.color = Color.red;
        Vector3 forward = transform.forward;
        Gizmos.DrawRay(origin, Quaternion.AngleAxis(-attackAngle * 0.5f, Vector3.up) * forward * attackRange);
        Gizmos.DrawRay(origin, Quaternion.AngleAxis(attackAngle * 0.5f, Vector3.up) * forward * attackRange);
    }

    // ---------- Level ----------

    // GameManager เรียกเมื่อเลเวลอัป (หรือตอนโหลดเซฟ): เพิ่มค่าพลังตามจำนวนเลเวลที่เพิ่ม และฟื้นเลือดเต็ม
    public void ApplyLevelUps(int newLevel, bool showEffect = true)
    {
        int gained = newLevel - appliedLevel;
        if (gained <= 0) return;

        maxHp += hpPerLevel * gained;
        attackPoints += attackPerLevel * gained;
        defensePoints += defensePerLevel * gained;
        appliedLevel = newLevel;

        Hp = MaxHp;
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);

        if (showEffect)
        {
            FloatingText.Spawn(transform.position + Vector3.up * 2.4f, "LEVEL UP!", new Color(1f, 0.9f, 0.3f), 6f, 1.4f);
            AudioManager.Play(Sfx.LevelUp);
        }
    }

    // ---------- Equipment ----------

    public void Equip(EquipmentSO equipment)
    {
        if (equipment == null) return;
        bool wasDualWielding = IsDualWielding;

        // อาวุธคู่: มือขวาถืออาวุธ Dual Wield อยู่แล้ว และมือซ้ายยังไม่ใช่อาวุธ Dual Wield
        //   → อาวุธ Dual Wield ชิ้นใหม่ไปอยู่มือซ้าย (โล่เดิมถอดเข้ากระเป๋า)
        // (ถ้าถือคู่ครบสองมือแล้ว ชิ้นใหม่จะเปลี่ยนมือขวาตามปกติ)
        bool offHandHasDualWeapon = equippedShield != null && equippedShield.slot == EquipSlot.Weapon && equippedShield.dualWield;
        bool goesToOffHand = equipment.slot == EquipSlot.Weapon && equipment.dualWield
            && equippedWeapon != null && equippedWeapon.dualWield && !offHandHasDualWeapon;

        // เปลี่ยนมือขวาเป็นอาวุธที่ถือคู่ไม่ได้ (ดาบ/ธนู): อาวุธที่อยู่มือซ้ายถอดเข้ากระเป๋า
        if (equipment.slot == EquipSlot.Weapon && !goesToOffHand && !equipment.dualWield
            && equippedShield != null && equippedShield.slot == EquipSlot.Weapon)
        {
            UnequipShield();
        }

        if (equipment.slot == EquipSlot.Weapon && !goesToOffHand)
        {
            if (equippedWeapon != null)
            {
                // ถอด bonus ของเดิมออกก่อน ป้องกันสวมทับแล้วค่าพลังบวกซ้อนกันไม่รู้จบ แล้วคืนของเดิมเข้ากระเป๋า
                attackPoints -= equippedWeapon.bonusAttack;
                defensePoints -= equippedWeapon.bonusDefense;
                ReturnToInventory(equippedWeapon);
            }
            if (equippedWeaponModel != null)
            {
                Destroy(equippedWeaponModel);
            }

            equippedWeapon = equipment;
            Transform socket = equipment.holdInLeftHand ? (leftHandWeaponSocket != null ? leftHandWeaponSocket : shieldSocket) : weaponSocket;
            equippedWeaponModel = SpawnModel(equipment, socket);
        }
        else
        {
            if (equippedShield != null)
            {
                attackPoints -= equippedShield.bonusAttack;
                defensePoints -= equippedShield.bonusDefense;
                ReturnToInventory(equippedShield);
            }
            if (equippedShieldModel != null)
            {
                Destroy(equippedShieldModel);
            }

            equippedShield = equipment;
            equippedShieldModel = SpawnModel(equipment, shieldSocket, equipment.slot == EquipSlot.Weapon);
        }

        attackPoints += equipment.bonusAttack;
        defensePoints += equipment.bonusDefense;

        RefreshShieldVisibility();
        ApplyWeaponAnimations();
        if (IsDualWielding && !wasDualWielding)
        {
            FloatingText.Spawn(transform.position + Vector3.up * (FeedbackHeight + 0.5f), "DUAL WIELD!", new Color(1f, 0.75f, 0.3f), 5f, 1.2f);
        }
        Debug.Log($"{IdentityName} equipped {equipment.itemName} (+{equipment.bonusAttack} ATK, +{equipment.bonusDefense} DEF).");
    }

    // ---------- ถอดอุปกรณ์ (ปุ่มในหน้าต่างกระเป๋า) ----------

    // ถอดอาวุธมือขวาเข้ากระเป๋า ถ้ามือซ้ายถืออาวุธคู่อยู่ จะย้ายอาวุธมือซ้ายมามือขวาแทน
    public bool UnequipMainHand()
    {
        if (equippedWeapon == null) return false;
        if (!Inventory.CanAdd(equippedWeapon))
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "Inventory full", new Color(1f, 0.5f, 0.4f), 4.5f, 1.1f);
            return false;
        }

        EquipmentSO offHandWeapon = equippedShield != null && equippedShield.slot == EquipSlot.Weapon ? equippedShield : null;
        string removedName = equippedWeapon.itemName;
        UnequipWeapon();

        if (offHandWeapon != null)
        {
            DetachOffHand();       // เอาออกจากมือซ้ายโดยไม่คืนเข้ากระเป๋า
            Equip(offHandWeapon);  // แล้วสวมที่มือขวาแทน
        }

        OnEquipmentRemoved(removedName);
        return true;
    }

    // ถอดของมือซ้าย (โล่ หรืออาวุธคู่) เข้ากระเป๋า
    public bool UnequipOffHand()
    {
        if (equippedShield == null) return false;
        if (!Inventory.CanAdd(equippedShield))
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "Inventory full", new Color(1f, 0.5f, 0.4f), 4.5f, 1.1f);
            return false;
        }

        string removedName = equippedShield.itemName;
        UnequipShield();
        OnEquipmentRemoved(removedName);
        return true;
    }

    private void OnEquipmentRemoved(string itemName)
    {
        EndAttack();
        RefreshShieldVisibility();
        ApplyWeaponAnimations();
        FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "- " + itemName, new Color(0.8f, 0.8f, 0.85f), 4f, 1f);
    }

    private void DetachOffHand()
    {
        if (equippedShield == null) return;
        attackPoints -= equippedShield.bonusAttack;
        defensePoints -= equippedShield.bonusDefense;
        if (equippedShieldModel != null) Destroy(equippedShieldModel);
        equippedShield = null;
        equippedShieldModel = null;
    }

    private void UnequipWeapon()
    {
        if (equippedWeapon == null) return;
        attackPoints -= equippedWeapon.bonusAttack;
        defensePoints -= equippedWeapon.bonusDefense;
        ReturnToInventory(equippedWeapon);
        if (equippedWeaponModel != null) Destroy(equippedWeaponModel);
        equippedWeapon = null;
        equippedWeaponModel = null;
    }

    private void UnequipShield()
    {
        if (equippedShield == null) return;
        attackPoints -= equippedShield.bonusAttack;
        defensePoints -= equippedShield.bonusDefense;
        ReturnToInventory(equippedShield);
        if (equippedShieldModel != null) Destroy(equippedShieldModel);
        equippedShield = null;
        equippedShieldModel = null;
    }

    // คืนของที่ถอดเข้ากระเป๋า ถ้ากระเป๋าเต็ม ตกพื้นหน้าตัวแทน (ไม่ให้ของหาย)
    private void ReturnToInventory(ItemSO item)
    {
        if (item == null) return;
        if (Inventory.Add(item, 1, true)) return;
        Vector3 pos = transform.position + FlatForward() * 1.2f;
        WorldItemDrop.Spawn(item, 1, pos, 0f);
        FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "Inventory full - dropped " + item.itemName, new Color(1f, 0.6f, 0.4f), 4f, 1.4f);
    }

    // ---------- เกราะ (หัว / ตัว / เท้า): เพิ่มค่าพลังอย่างเดียว ไม่มีโมเดลบนตัว ----------

    private readonly Dictionary<ArmorSlot, ArmorSO> equippedArmor = new Dictionary<ArmorSlot, ArmorSO>();

    public ArmorSO GetArmor(ArmorSlot slot) => equippedArmor.TryGetValue(slot, out ArmorSO armor) ? armor : null;
    public IEnumerable<ArmorSO> EquippedArmor => equippedArmor.Values;

    public float ArmorAttackSpeedBonus
    {
        get
        {
            float total = 0f;
            foreach (ArmorSO a in equippedArmor.Values) if (a != null) total += a.attackSpeedBonus;
            return total;
        }
    }

    // ลดคูลดาวน์สกิล รวมทุกชิ้นได้สูงสุด 60%
    public float CooldownReduction
    {
        get
        {
            float total = 0f;
            foreach (ArmorSO a in equippedArmor.Values) if (a != null) total += a.cooldownReduction;
            return Mathf.Clamp(total, 0f, 0.6f);
        }
    }

    public float ArmorManaRegenBonus
    {
        get
        {
            float total = 0f;
            foreach (ArmorSO a in equippedArmor.Values) if (a != null) total += a.manaRegenBonus;
            return total;
        }
    }

    public float ManaRegenPerSecond => manaRegenPerSecond + ArmorManaRegenBonus;

    // สวมเกราะ: ช่องเดียวกันมีของเดิม → ถอดของเดิมคืนกระเป๋า (เต็ม = ตกพื้น)
    public void EquipArmor(ArmorSO armor)
    {
        if (armor == null) return;

        ArmorSO old = GetArmor(armor.slot);
        if (old != null)
        {
            RemoveArmorStats(old);
            equippedArmor.Remove(armor.slot);
            ReturnToInventory(old);
        }

        equippedArmor[armor.slot] = armor;
        AddArmorStats(armor);
        Debug.Log($"{IdentityName} equipped {armor.itemName} ({armor.slot}): {armor.StatsText(", ")}");
    }

    public bool UnequipArmor(ArmorSlot slot)
    {
        ArmorSO armor = GetArmor(slot);
        if (armor == null) return false;
        if (!Inventory.CanAdd(armor))
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "Inventory full", new Color(1f, 0.5f, 0.4f), 4.5f, 1.1f);
            return false;
        }

        RemoveArmorStats(armor);
        equippedArmor.Remove(slot);
        ReturnToInventory(armor);
        FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "- " + armor.itemName, new Color(0.8f, 0.8f, 0.85f), 4f, 1f);
        return true;
    }

    private void AddArmorStats(ArmorSO armor)
    {
        maxHp += armor.bonusMaxHp;
        attackPoints += armor.bonusAttack;
        defensePoints += armor.bonusDefense;
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
    }

    private void RemoveArmorStats(ArmorSO armor)
    {
        maxHp -= armor.bonusMaxHp;
        attackPoints -= armor.bonusAttack;
        defensePoints -= armor.bonusDefense;
        Hp = Mathf.Min(Hp, MaxHp); // เลือดเกิน Max HP ใหม่ → ตัดลงให้พอดี
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
    }

    // อนิเมชันตามอาวุธ:
    //  1) อาวุธมี Animator Override Controller → สลับคลิปทั้งชุด (ไม่มี = กลับไปใช้ Controller ตั้งต้น)
    //  2) ส่งค่า Int "WeaponType" (0 Melee, 1 Bow, 2 MagicSword, 3 Axe, -1 มือเปล่า) และ Bool "DualWield" ให้ Animator ถ้ามี parameter
    private void ApplyWeaponAnimations()
    {
        if (animator == null) return;

        RuntimeAnimatorController target = equippedWeapon != null && equippedWeapon.animatorOverride != null
            ? equippedWeapon.animatorOverride
            : baseAnimatorController;
        if (target != null && animator.runtimeAnimatorController != target)
        {
            animator.runtimeAnimatorController = target;
            hasAttackSpeedParam = HasAnimatorParameter("AttackSpeed");
            hasDodgeTrigger = HasAnimatorParameter(dodgeTrigger);
        }

        if (HasAnimatorParameter("WeaponType")) animator.SetInteger("WeaponType", equippedWeapon != null ? (int)equippedWeapon.weaponType : -1);
        if (HasAnimatorParameter("DualWield")) animator.SetBool("DualWield", IsDualWielding);
    }

    // อาวุธถือมือซ้าย (ธนู): ซ่อนโมเดลโล่ไว้ก่อน (ค่า DEF ของโล่ยังได้อยู่) เปลี่ยนอาวุธแล้วโล่กลับมา
    private void RefreshShieldVisibility()
    {
        if (equippedShieldModel == null) return;
        bool leftHandBusy = equippedWeapon != null && equippedWeapon.holdInLeftHand;
        equippedShieldModel.SetActive(!leftHandBusy);
    }

    private GameObject SpawnModel(EquipmentSO equipment, Transform socket, bool offHandWeapon = false)
    {
        GameObject modelPrefab = equipment != null ? equipment.modelPrefab : null;
        if (modelPrefab == null || socket == null) return null;

        GameObject model = Instantiate(modelPrefab, socket);
        Vector3 rotation = offHandWeapon ? equipment.offHandRotationOffset : equipment.modelRotationOffset;
        model.transform.SetLocalPositionAndRotation(equipment.modelPositionOffset,
            modelPrefab.transform.localRotation * Quaternion.Euler(rotation));
        return model;
    }

    // ---------- Damage / Life ----------

    public override void TakeDamage(int damage, Character attacker)
    {
        // ตายแล้วไม่รับดาเมจซ้ำ ไม่งั้น Die() -> OnPlayerDeath() จะถูกเรียกซ้ำและหัก Life เกิน
        if (IsDead) return;

        // ช่วงกลิ้ง (i-frame) หลบดาเมจได้
        if (IsInvincible)
        {
            FloatingText.Spawn(transform.position + Vector3.up * FeedbackHeight, "MISS", new Color(0.75f, 0.85f, 1f), 4f, 0.7f);
            return;
        }

        base.TakeDamage(damage, attacker);
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
        if (Hp > 0)
        {
            if (!isStunned) animator.SetTrigger("Hit"); // กำลังมึนอยู่: คงท่ามึนไว้ ไม่สลับไปท่าโดนตี
            EndAttack(); // โดนตีสะดุดกลางท่า: ปิด hitbox ทันที
            AudioManager.Play(Sfx.PlayerHurt);
        }
        else
        {
            if (isStunned) EndStun();
            animator.SetBool("isDead", true);
        }
    }

    // ผู้เล่นตาย: ระบบอื่นฟังได้ (เช่น บอสรีเซ็ตเลือดเต็ม)
    public static event System.Action Died;

    public override void Die(Character attacker)
    {
        Debug.Log($"{IdentityName} has died.");
        Died?.Invoke();
        EndAttack();
        CancelSkill();
        EndAttackBuff();
        this.enabled = false;
        GameManager.Instance?.OnPlayerDeath();
    }

    public override void Heal(int amount)
    {
        base.Heal(amount);
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
    }

    // วาร์ปไปตำแหน่งที่กำหนดโดยไม่ฟื้นเลือด (ใช้ตอนตกแมพ): ล้างความเร็วตกและท่าตี/กลิ้งที่ค้าง
    public void TeleportTo(Vector3 pos)
    {
        EndAttack();
        CancelSkill();
        EndStun();
        isDodging = false;
        velocity = Vector3.zero;

        controller.enabled = false; // ต้องปิดก่อนย้าย ไม่งั้น CharacterController จะดึงตำแหน่งกลับ
        transform.position = pos;
        controller.enabled = true;
    }

    public void RespawnAt(Vector3 pos)
    {
        Debug.Log("Player Respawn!!");
        Hp = MaxHp;
        UIManager.Instance?.UpdateHealthUI(Hp, MaxHp);
        controller.enabled = false;
        transform.SetPositionAndRotation(pos, Quaternion.identity);
        velocity = Vector3.zero; // ล้างความเร็วเดิม กันตกหรือกระเด็นต่อหลังเกิดใหม่

        // ล้างสถานะต่อสู้/กลิ้งที่อาจค้างจากตอนตาย
        isDodging = false;
        invincibleUntil = 0f;
        nextAttackTime = 0f;
        nextDodgeTime = 0f;
        stamina = maxStamina;
        exhausted = false;
        facingLockUntil = 0f;
        EndAttack();
        EndStun();
        CancelSkill();
        EndAttackBuff();
        mana = maxMana;

        animator.SetBool("isDead", false);
        controller.enabled = true;
    }
}