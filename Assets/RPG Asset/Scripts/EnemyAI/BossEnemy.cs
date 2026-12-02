using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// บอส: สืบทอดจาก Enemy
// ตีธรรมดาใช้ระบบเดิมของ Enemy (AttackHitbox + Animation Event) และสุ่มท่าพิเศษทุกๆ 3.5-6 วินาที ตามระยะห่างจากผู้เล่น:
//  - Slam       : ทุบพื้น วงแดงใหญ่รอบตัว โดนแล้วมึน (ใกล้)
//  - Charge     : ง้าง แถบแดงบอกทาง แล้วพุ่งชน ชนแล้วกระเด็น (กลาง-ไกล) หลังพุ่งจะหอบ = จังหวะสวน
//  - Lava Rocks : ขว้างหินลาวาตกเป็นวงหลายจุดรอบผู้เล่น (ทุกระยะ) กลิ้งหลบได้
//  - Shockwave  : กระทืบพื้น ปล่อยคลื่นวงแหวนขยายออก ต้อง "กระโดด" ข้าม กลิ้งหลบไม่ได้ (ใกล้-กลาง) โกรธแล้วปล่อย 2 ลูก
//  - Summon     : เรียกลูกน้อง (ตอนโกรธเท่านั้น เรียกทันทีที่โกรธ และสุ่มซ้ำได้เมื่อพ้นคูลดาวน์)
//  - เลือดลดถึงเกณฑ์ → โกรธ (ตีแรงขึ้น เร็วขึ้น เดินเร็วขึ้น ท่าพิเศษถี่ขึ้น หินเยอะขึ้น)
// แต่ละท่าตั้ง Weight = 0 เพื่อปิดได้ / เพิ่ม Weight = ออกบ่อยขึ้น
// Animator ต้องมี Trigger: Slam, Shockwave, Throw, Summon และ Bool: Charging (ถ้าไม่มี จะใช้ท่า Attack แทน)
public class BossEnemy : Enemy
{
    public enum BossMove { Slam, Charge, LavaRocks, Shockwave, Summon }

    [Header("Boss — ท่าพิเศษ (สุ่ม)")]
    [Tooltip("เวลาสุ่มระหว่างท่าพิเศษ (วินาที) min-max")]
    [SerializeField] private Vector2 specialInterval = new Vector2(3.5f, 6f);
    [Tooltip("เจอผู้เล่นแล้วรอกี่วินาทีก่อนใช้ท่าพิเศษแรก")]
    [SerializeField] private float firstSpecialDelay = 2.5f;
    [Tooltip("ตอนโกรธ เวลาระหว่างท่าพิเศษคูณค่านี้ (น้อย = ถี่ขึ้น)")]
    [SerializeField, Range(0.3f, 1f)] private float enragedIntervalScale = 0.7f;
    [SerializeField] private Color lavaColor = new Color(1f, 0.45f, 0.1f);

    [Header("Slam — ทุบพื้นรอบตัว")]
    [SerializeField, Min(0f)] private float slamWeight = 40f;
    [SerializeField] private float slamRadius = 4.5f;
    [Tooltip("จากเริ่มท่าถึงจังหวะทุบพื้น (วินาที) ตั้งให้ตรงกับท่าในคลิป")]
    [SerializeField] private float slamImpactTime = 1.3f;
    [SerializeField] private float slamDamageMultiplier = 1.5f;
    [Tooltip("โดน Slam แล้วผู้เล่นมึนกี่วินาที (0 = ไม่มึน) กลิ้งหลบทัน = ไม่โดนทั้งดาเมจและมึน")]
    [SerializeField] private float slamStunDuration = 1.5f;
    [SerializeField] private float slamRecovery = 0.7f;

    [Header("Charge — พุ่งชาร์จ")]
    [SerializeField, Min(0f)] private float chargeWeight = 35f;
    [Tooltip("ผู้เล่นต้องอยู่ไกลกว่านี้ถึงจะพุ่ง")]
    [SerializeField] private float chargeMinDistance = 4.5f;
    [SerializeField] private float chargeWindup = 0.9f;
    [SerializeField] private float chargeSpeed = 14f;
    [SerializeField] private float chargeMaxDistance = 15f;
    [Tooltip("พุ่งเลยตำแหน่งผู้เล่นไปอีกกี่เมตร")]
    [SerializeField] private float chargeOvershoot = 3f;
    [SerializeField] private float chargeHitRadius = 1.6f;
    [SerializeField] private float chargeDamageMultiplier = 1.3f;
    [Tooltip("ชนแล้วผู้เล่นกระเด็นกี่เมตร")]
    [SerializeField] private float chargePushDistance = 3f;
    [Tooltip("หลังพุ่งยืนหอบกี่วินาที (จังหวะให้ผู้เล่นสวน)")]
    [SerializeField] private float chargeRecovery = 1.1f;

    [Header("Lava Rocks — ขว้างหินลาวาเป็นวง")]
    [SerializeField, Min(0f)] private float rocksWeight = 30f;
    [SerializeField, Min(1)] private int rockCount = 5;
    [SerializeField, Min(1)] private int enragedRockCount = 8;
    [Tooltip("หินตกกระจายรอบผู้เล่นในรัศมีนี้ (ลูกแรกตกตรงตัวผู้เล่นเสมอ)")]
    [SerializeField] private float rockSpread = 4.5f;
    [SerializeField] private float rockRadius = 1.4f;
    [Tooltip("จากเริ่มท่าถึงจังหวะปล่อยหิน")]
    [SerializeField] private float rockReleaseTime = 0.5f;
    [Tooltip("เวลาตั้งแต่วงเตือนขึ้นจนหินตกถึงพื้น")]
    [SerializeField] private float rockFallTime = 1.2f;
    [Tooltip("หินแต่ละลูกตกห่างกันกี่วินาที")]
    [SerializeField] private float rockStagger = 0.12f;
    [SerializeField] private float rockDamageMultiplier = 1f;
    [SerializeField] private float rocksRecovery = 0.6f;

    [Header("Shockwave — คลื่นวงแหวน (ต้องกระโดด)")]
    [SerializeField, Min(0f)] private float shockwaveWeight = 30f;
    [Tooltip("จากเริ่มท่าถึงจังหวะกระทืบพื้น")]
    [SerializeField] private float shockwaveImpactTime = 1f;
    [SerializeField] private float shockwaveSpeed = 7f;
    [SerializeField] private float shockwaveMaxRadius = 13f;
    [SerializeField] private float shockwaveThickness = 0.9f;
    [SerializeField] private float shockwaveDamageMultiplier = 1f;
    [SerializeField, Min(1)] private int enragedShockwaves = 2;
    [SerializeField] private float shockwaveGap = 0.8f;
    [SerializeField] private float shockwaveRecovery = 0.6f;

    [Header("Summon — เรียกลูกน้อง (ตอนโกรธ)")]
    [Tooltip("Prefab ศัตรูที่จะเรียกออกมา (สุ่มจากในลิสต์) ไม่ใส่ = ปิดท่านี้")]
    [SerializeField] private GameObject[] minionPrefabs;
    [SerializeField] private bool summonOnEnrage = true;
    [SerializeField, Min(0f)] private float summonWeight = 25f;
    [SerializeField, Min(1)] private int minionsPerSummon = 3;
    [SerializeField, Min(1)] private int maxAliveMinions = 4;
    [SerializeField] private float summonRadius = 3.5f;
    [SerializeField] private float summonCastTime = 1.4f;
    [SerializeField] private float summonCooldown = 18f;
    [Tooltip("ลูกน้องให้ EXP/Gold กี่ส่วนของปกติ (กันฟาร์ม)")]
    [SerializeField, Range(0f, 1f)] private float minionRewardScale = 0.25f;
    [SerializeField] private bool killMinionsOnDeath = true;
    [SerializeField] private Color summonColor = new Color(0.7f, 0.3f, 1f);

    [Header("Boss — Enrage")]
    [SerializeField, Range(0.05f, 0.9f)] private float enrageHpRatio = 0.5f;
    [SerializeField] private float enrageDamageMultiplier = 1.25f;
    [SerializeField] private float enrageAttackSpeed = 1.4f;
    [SerializeField] private float enrageMoveSpeed = 1.3f;

    [System.Serializable]
    public class LootEntry
    {
        public ItemSO item;
        [Min(1)] public int minAmount = 1;
        [Min(1)] public int maxAmount = 1;
        [Tooltip("โอกาสตก 1 = ตกแน่นอน, 0.25 = 25%")]
        [Range(0f, 1f)] public float chance = 1f;
    }

    [Header("Boss — Rewards (ตกเมื่อตาย)")]
    [Tooltip("ไอเทมที่ตกตอนตาย ไม่ต้องมี Prefab (ใช้ ItemSO ได้เลย) ผู้เล่นเดินไปกด E เก็บ")]
    [SerializeField] private LootEntry[] lootTable;
    [Tooltip("สุ่มตกเพิ่ม 1 ชิ้นจากลิสต์นี้เสมอ (เช่น ของหายาก) เว้นว่าง = ไม่มี")]
    [SerializeField] private ItemSO[] bonusLootPool;
    [Tooltip("ของตกกระจายรอบตัวบอสในรัศมีนี้")]
    [SerializeField] private float lootScatterRadius = 2f;
    [Tooltip("(ไม่บังคับ) Prefab ของ pickup ที่จะตกเพิ่ม (เช่น EquipmentPickup, HealthPotion, ItemPickup)")]
    [SerializeField] private GameObject[] deathDrops;
    [SerializeField] private bool winOnDeath = false;

    [Header("Boss — Respawn")]
    [Tooltip("บอสเกิดใหม่หลังตายไหม (ค่าเริ่มต้น: ไม่เกิดใหม่)")]
    [SerializeField] private bool bossCanRespawn = false;
    [Tooltip("ผู้เล่นตาย → บอสเลือดเต็ม กลับจุดเริ่ม หายโกรธ และลูกน้องหายหมด (สู้ใหม่ตั้งแต่ต้น)")]
    [SerializeField] private bool resetOnPlayerDeath = true;

    [Header("Animator")]
    [SerializeField] private string slamTrigger = "Slam";
    [SerializeField] private string shockwaveTrigger = "Shockwave";
    [SerializeField] private string throwTrigger = "Throw";
    [SerializeField] private string summonTrigger = "Summon";
    [SerializeField] private string chargingBool = "Charging";

    private bool enraged;
    private bool engaged;
    private bool pendingSummon;
    private float nextSpecialTime;
    private float nextSummonTime;
    private BossMove? lastMove;

    private readonly List<Enemy> minions = new List<Enemy>();
    private readonly List<GameObject> activeObjects = new List<GameObject>(); // วงเตือน/หิน/คลื่น ที่ต้องลบเมื่อบอสตาย
    private readonly Dictionary<string, bool> paramCache = new Dictionary<string, bool>();

    protected override bool AllowRespawn => bossCanRespawn;

    private float DamageBase => CurrentAttackDamage;
    private bool HasMinionPrefab
    {
        get
        {
            if (minionPrefabs == null) return false;
            foreach (GameObject p in minionPrefabs) if (p != null) return true;
            return false;
        }
    }

    // ---------- เลือกท่า ----------

    protected override void Update()
    {
        base.Update();
        if (IsDead || !enabled) return;

        // เข้าโหมดสู้: เห็นผู้เล่นแล้ว จนกว่าจะหลุดระยะเลิกไล่
        if (!engaged && CanSeePlayer())
        {
            engaged = true;
            nextSpecialTime = Mathf.Max(nextSpecialTime, Time.time + firstSpecialDelay);
        }
        else if (engaged && HasLostPlayer())
        {
            engaged = false;
        }

        if (!engaged || InCustomAction || IsAttacking || IsStunnedNow) return;

        if (pendingSummon && CanSummon)
        {
            pendingSummon = false;
            StartMove(BossMove.Summon);
            return;
        }
        if (Time.time < nextSpecialTime) return;

        BossMove? move = PickMove();
        if (move.HasValue) StartMove(move.Value);
        else nextSpecialTime = Time.time + 0.5f; // ตอนนี้ไม่มีท่าที่เหมาะ ลองใหม่เร็วๆ
    }

    private BossMove? PickMove()
    {
        float d = DistanceToPlayer();
        List<KeyValuePair<BossMove, float>> pool = new List<KeyValuePair<BossMove, float>>();

        void Add(BossMove m, float w)
        {
            if (w <= 0f) return;
            if (lastMove.HasValue && lastMove.Value == m) w *= 0.35f; // ไม่ค่อยออกท่าซ้ำติดกัน
            pool.Add(new KeyValuePair<BossMove, float>(m, w));
        }

        if (d <= slamRadius * 0.85f) Add(BossMove.Slam, slamWeight);
        if (d >= chargeMinDistance) Add(BossMove.Charge, chargeWeight * (d > 8f ? 1.5f : 1f));
        Add(BossMove.LavaRocks, d >= 3f ? rocksWeight : rocksWeight * 0.3f);
        if (d <= shockwaveMaxRadius * 0.7f) Add(BossMove.Shockwave, shockwaveWeight);
        if (enraged && CanSummon && Time.time >= nextSummonTime) Add(BossMove.Summon, summonWeight);

        float total = 0f;
        foreach (var e in pool) total += e.Value;
        if (total <= 0f) return null;

        float roll = Random.value * total;
        foreach (var e in pool)
        {
            roll -= e.Value;
            if (roll <= 0f) return e.Key;
        }
        return pool[pool.Count - 1].Key;
    }

    private void StartMove(BossMove move)
    {
        IEnumerator routine = null;
        switch (move)
        {
            case BossMove.Slam: routine = SlamRoutine(); break;
            case BossMove.Charge: routine = ChargeRoutine(); break;
            case BossMove.LavaRocks: routine = LavaRocksRoutine(); break;
            case BossMove.Shockwave: routine = ShockwaveRoutine(); break;
            case BossMove.Summon: routine = SummonRoutine(); break;
        }

        if (StartCustomAction(routine))
        {
            lastMove = move;
            SetHitboxesSuppressed(true);
            nextSpecialTime = float.MaxValue; // ตั้งเวลาท่าต่อไปตอนท่านี้จบ
        }
    }

    private void FinishMove()
    {
        SetHitboxesSuppressed(false);
        float wait = Random.Range(specialInterval.x, Mathf.Max(specialInterval.x, specialInterval.y));
        if (enraged) wait *= enragedIntervalScale;
        nextSpecialTime = Time.time + wait;
    }

    // ---------- Slam ----------

    private IEnumerator SlamRoutine()
    {
        Warn("!", new Color(1f, 0.85f, 0.2f));
        AudioManager.Play(Sfx.EnemyWindup);
        PlayTrigger(slamTrigger);
        ShowTelegraph(slamRadius);

        float t = 0f;
        while (t < slamImpactTime)
        {
            t += Time.deltaTime;
            if (t < slamImpactTime * 0.5f) FacePlayer(Time.deltaTime);
            UpdateTelegraph(t / slamImpactTime, slamRadius);
            yield return null;
        }
        HideTelegraph();

        PlayerProjectile.SpawnBurst(transform.position, slamRadius, lavaColor, 0.4f);
        CameraFollow.Shake(0.35f, 0.35f);
        AudioManager.Play(Sfx.Slam);
        Warn("SLAM!", new Color(1f, 0.4f, 0.2f));

        if (Player != null && FlatDistance(Player.transform.position) <= slamRadius)
        {
            bool canHit = !Player.IsInvincible;
            Player.TakeDamage(Mathf.RoundToInt(DamageBase * slamDamageMultiplier), this);
            if (canHit && slamStunDuration > 0f) Player.Stun(slamStunDuration);
        }

        yield return new WaitForSeconds(slamRecovery);
        FinishMove();
    }

    // ---------- Charge ----------

    private IEnumerator ChargeRoutine()
    {
        Warn("!", new Color(1f, 0.85f, 0.2f));
        AudioManager.Play(Sfx.EnemyWindup);

        GroundMarker lane = GroundMarker.Lane(new Color(1f, 0.15f, 0.1f));
        activeObjects.Add(lane.gameObject);

        Vector3 dir = Flat(transform.forward);
        float length = chargeMaxDistance;
        float t = 0f;
        while (t < chargeWindup)
        {
            t += Time.deltaTime;
            if (t < chargeWindup * 0.75f) FacePlayer(Time.deltaTime * 1.5f); // ล็อกทิศช่วงท้าย ผู้เล่นหลบข้างได้
            dir = Flat(transform.forward);
            length = ChargeLength(dir);
            lane.SetLane(transform.position, dir, length, chargeHitRadius * 2f);
            lane.SetProgress(t / chargeWindup);
            yield return null;
        }
        RemoveObject(lane.gameObject);

        SetCharging(true);
        AudioManager.Play(Sfx.Dodge);
        float traveled = 0f;
        float stuck = 0f;
        bool hit = false;
        while (traveled < length)
        {
            float step = chargeSpeed * Time.deltaTime;
            Vector3 before = transform.position;
            Agent.Move(dir * step);
            float moved = Flat(transform.position - before).magnitude;
            traveled += moved;

            // ชนกำแพง/ขอบ NavMesh: หยุด
            if (moved < step * 0.2f)
            {
                stuck += Time.deltaTime;
                if (stuck > 0.12f) break;
            }
            else stuck = 0f;

            if (!hit && Player != null && !Player.IsDead && FlatDistance(Player.transform.position) <= chargeHitRadius)
            {
                hit = true;
                bool canHit = !Player.IsInvincible;
                Player.TakeDamage(Mathf.RoundToInt(DamageBase * chargeDamageMultiplier), this);
                if (canHit && !Player.IsDead)
                {
                    Vector3 away = Flat(Player.transform.position - transform.position);
                    Vector3 push = (dir + away.normalized).normalized; // กระเด็นไปข้างหน้าเฉียงออกจากตัวบอส
                    Player.MoveBy(push * chargePushDistance);
                    CameraFollow.Shake(0.25f, 0.25f);
                }
            }
            yield return null;
        }

        SetCharging(false);
        CameraFollow.Shake(0.1f, 0.15f);
        yield return new WaitForSeconds(chargeRecovery);
        FinishMove();
    }

    // ระยะพุ่ง: ถึงผู้เล่น + เลยไปอีกนิด ไม่เกินระยะสูงสุด และไม่ทะลุขอบ NavMesh
    private float ChargeLength(Vector3 dir)
    {
        float length = Mathf.Min(chargeMaxDistance, (Player != null ? FlatDistance(Player.transform.position) : 0f) + chargeOvershoot);
        length = Mathf.Max(length, 2f);
        Vector3 from = transform.position;
        if (NavMesh.Raycast(from, from + dir * length, out NavMeshHit hit, NavMesh.AllAreas))
        {
            length = Mathf.Max(0.5f, hit.distance - 0.3f);
        }
        return length;
    }

    // ---------- Lava Rocks ----------

    private IEnumerator LavaRocksRoutine()
    {
        Warn("!", new Color(1f, 0.85f, 0.2f));
        AudioManager.Play(Sfx.EnemyWindup);
        PlayTrigger(throwTrigger);

        float t = 0f;
        while (t < rockReleaseTime)
        {
            t += Time.deltaTime;
            FacePlayer(Time.deltaTime);
            yield return null;
        }

        AudioManager.Play(Sfx.Shoot);
        int count = enraged ? enragedRockCount : rockCount;
        int damage = Mathf.RoundToInt(DamageBase * rockDamageMultiplier);
        Vector3 center = Player != null ? Player.transform.position : transform.position + transform.forward * 4f;

        List<Vector3> points = PickRockPoints(center, count);
        for (int i = 0; i < points.Count; i++)
        {
            LavaRock rock = LavaRock.Spawn(points[i], rockRadius, i * rockStagger, rockFallTime, damage, this, Player, lavaColor);
            activeObjects.Add(rock.gameObject);
        }

        yield return new WaitForSeconds(rocksRecovery);
        FinishMove();
    }

    // ลูกแรกตกตรงตัวผู้เล่น ที่เหลือกระจายรอบๆ ไม่ทับกันเกินไป และอยู่บน NavMesh (พื้นที่เดินได้)
    private List<Vector3> PickRockPoints(Vector3 center, int count)
    {
        List<Vector3> points = new List<Vector3>();
        if (NavMesh.SamplePosition(center, out NavMeshHit first, 2f, NavMesh.AllAreas)) center = first.position;
        points.Add(center);

        int attempts = 0;
        while (points.Count < count && attempts < count * 12)
        {
            attempts++;
            Vector2 r = Random.insideUnitCircle * rockSpread;
            Vector3 p = center + new Vector3(r.x, 0f, r.y);
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)) continue;

            bool tooClose = false;
            foreach (Vector3 q in points)
            {
                if (Flat(q - hit.position).magnitude < rockRadius * 1.2f) { tooClose = true; break; }
            }
            if (!tooClose) points.Add(hit.position);
        }
        return points;
    }

    // ---------- Shockwave ----------

    private IEnumerator ShockwaveRoutine()
    {
        Warn("JUMP!", new Color(1f, 0.85f, 0.2f));
        AudioManager.Play(Sfx.EnemyWindup);
        PlayTrigger(shockwaveTrigger);

        float telegraphRadius = 2f;
        ShowTelegraph(telegraphRadius);
        float t = 0f;
        while (t < shockwaveImpactTime)
        {
            t += Time.deltaTime;
            UpdateTelegraph(t / shockwaveImpactTime, telegraphRadius);
            yield return null;
        }
        HideTelegraph();

        int waves = enraged ? enragedShockwaves : 1;
        int damage = Mathf.RoundToInt(DamageBase * shockwaveDamageMultiplier);
        for (int i = 0; i < waves; i++)
        {
            ShockwaveRing ring = ShockwaveRing.Spawn(transform.position + Vector3.up * 0.05f, shockwaveSpeed, shockwaveMaxRadius,
                shockwaveThickness, damage, this, Player, lavaColor);
            activeObjects.Add(ring.gameObject);
            PlayerProjectile.SpawnBurst(transform.position, 2f, lavaColor, 0.3f);
            CameraFollow.Shake(0.25f, 0.3f);
            AudioManager.Play(Sfx.Slam);

            if (i < waves - 1) yield return new WaitForSeconds(shockwaveGap);
        }

        yield return new WaitForSeconds(shockwaveRecovery);
        FinishMove();
    }

    // ---------- Summon ----------

    private int AliveMinions
    {
        get
        {
            minions.RemoveAll(m => m == null || m.IsDead);
            return minions.Count;
        }
    }

    private bool CanSummon => HasMinionPrefab && AliveMinions < maxAliveMinions;

    private IEnumerator SummonRoutine()
    {
        Warn("SUMMON!", summonColor);
        AudioManager.Play(Sfx.EnemyWindup);
        PlayTrigger(summonTrigger);

        int count = Mathf.Min(minionsPerSummon, maxAliveMinions - AliveMinions);
        List<Vector3> points = new List<Vector3>();
        List<GroundMarker> markers = new List<GroundMarker>();
        float startAngle = Random.value * 360f;
        for (int i = 0; i < count; i++)
        {
            float angle = (startAngle + i * 360f / count) * Mathf.Deg2Rad;
            Vector3 p = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * summonRadius;
            if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas)) continue;
            points.Add(hit.position);
            GroundMarker m = GroundMarker.Circle(hit.position, 0.9f, summonColor);
            markers.Add(m);
            activeObjects.Add(m.gameObject);
        }

        float t = 0f;
        while (t < summonCastTime)
        {
            t += Time.deltaTime;
            FacePlayer(Time.deltaTime);
            foreach (GroundMarker m in markers) if (m != null) m.SetProgress(t / summonCastTime);
            yield return null;
        }
        foreach (GroundMarker m in markers) if (m != null) RemoveObject(m.gameObject);

        foreach (Vector3 p in points)
        {
            GameObject prefab = RandomMinionPrefab();
            if (prefab == null) continue;

            Quaternion rot = Player != null ? Quaternion.LookRotation(Flat(Player.transform.position - p) + Vector3.forward * 0.001f) : Quaternion.identity;
            GameObject go = Instantiate(prefab, p, rot);
            Enemy minion = go.GetComponent<Enemy>();
            if (minion != null)
            {
                minion.ConfigureAsSummon(minionRewardScale);
                minions.Add(minion);
            }
            PlayerProjectile.SpawnBurst(p, 1.2f, summonColor, 0.35f);
        }
        AudioManager.Play(Sfx.QuestAccepted);
        nextSummonTime = Time.time + summonCooldown;

        yield return new WaitForSeconds(0.4f);
        FinishMove();
    }

    private GameObject RandomMinionPrefab()
    {
        List<GameObject> valid = new List<GameObject>();
        foreach (GameObject p in minionPrefabs) if (p != null) valid.Add(p);
        return valid.Count == 0 ? null : valid[Random.Range(0, valid.Count)];
    }

    // ---------- ตัวช่วย ----------

    private void Warn(string text, Color color)
    {
        FloatingText.Spawn(transform.position + Vector3.up * (HealthBarHeight + 0.4f), text, color, 7f, 0.8f);
    }

    private static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }

    private float FlatDistance(Vector3 point) => Flat(point - transform.position).magnitude;

    private bool HasParam(string paramName, AnimatorControllerParameterType type)
    {
        Animator anim = EnemyAnimator;
        if (anim == null || string.IsNullOrEmpty(paramName)) return false;
        string key = paramName + (int)type;
        if (paramCache.TryGetValue(key, out bool found)) return found;
        found = false;
        foreach (AnimatorControllerParameter p in anim.parameters)
        {
            if (p.name == paramName && p.type == type) { found = true; break; }
        }
        paramCache[key] = found;
        return found;
    }

    private void PlayTrigger(string trigger)
    {
        Animator anim = EnemyAnimator;
        if (anim == null) return;
        if (HasParam(trigger, AnimatorControllerParameterType.Trigger)) anim.SetTrigger(trigger);
        else anim.SetTrigger("Attack"); // ยังไม่ได้ทำท่าแยก: ใช้ท่าตีธรรมดาแทน
    }

    private void SetCharging(bool value)
    {
        if (HasParam(chargingBool, AnimatorControllerParameterType.Bool)) EnemyAnimator.SetBool(chargingBool, value);
    }

    // ท่าพิเศษคิดดาเมจเอง → ปิด AttackHitbox ชั่วคราว กันโดนซ้อน (ท่าตีธรรมดาเปิดตามเดิม)
    private void SetHitboxesSuppressed(bool suppressed)
    {
        AttackHitbox[] boxes = Hitboxes;
        if (boxes == null) return;
        foreach (AttackHitbox hitbox in boxes)
        {
            if (hitbox == null) continue;
            if (suppressed) hitbox.End();
            hitbox.Suppressed = suppressed;
        }
    }

    private void RemoveObject(GameObject go)
    {
        activeObjects.Remove(go);
        if (go != null) Destroy(go);
    }

    private void ClearActiveObjects()
    {
        foreach (GameObject go in activeObjects) if (go != null) Destroy(go);
        activeObjects.Clear();
    }

    // ท่าถูกยกเลิก (บอสตาย): เก็บกวาดวงเตือน หยุดวิ่ง เปิด hitbox คืน
    protected override void OnAttackCancelled()
    {
        base.OnAttackCancelled();
        SetCharging(false);
        SetHitboxesSuppressed(false);
        foreach (GameObject go in activeObjects)
        {
            if (go != null && go.GetComponent<GroundMarker>() != null) Destroy(go); // หิน/คลื่นที่ปล่อยไปแล้วยังทำงานต่อ
        }
        activeObjects.RemoveAll(go => go == null || go.GetComponent<GroundMarker>() != null);
    }

    // ---------- Enrage / Death / Respawn ----------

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
        if (summonOnEnrage) pendingSummon = true;
        if (nextSpecialTime < float.MaxValue) nextSpecialTime = Mathf.Min(nextSpecialTime, Time.time + 1f);

        FloatingText.Spawn(transform.position + Vector3.up * 3.2f, "ENRAGED!", new Color(1f, 0.25f, 0.2f), 8f, 1.5f);
        CameraFollow.Shake(0.2f, 0.4f);
        Debug.Log($"{EnemyType} is enraged!");
    }

    public override void Die(Character attacker)
    {
        base.Die(attacker);
        ClearActiveObjects();

        if (killMinionsOnDeath) KillMinions();

        DropLoot();

        if (winOnDeath)
        {
            GameManager.Instance?.EnterWinZone();
        }
    }

    // ของรางวัล: ตกเป็นของบนพื้นรอบตัวบอส (กด E เก็บ) อยู่จนกว่าจะเปลี่ยนซีน
    private void DropLoot()
    {
        List<(ItemSO item, int amount)> drops = new List<(ItemSO, int)>();
        if (lootTable != null)
        {
            foreach (LootEntry entry in lootTable)
            {
                if (entry == null || entry.item == null || Random.value > entry.chance) continue;
                int amount = Random.Range(entry.minAmount, Mathf.Max(entry.minAmount, entry.maxAmount) + 1);
                drops.Add((entry.item, amount));
            }
        }
        if (bonusLootPool != null)
        {
            List<ItemSO> pool = new List<ItemSO>();
            foreach (ItemSO item in bonusLootPool) if (item != null) pool.Add(item);
            if (pool.Count > 0) drops.Add((pool[Random.Range(0, pool.Count)], 1));
        }

        int prefabCount = 0;
        if (deathDrops != null) foreach (GameObject p in deathDrops) if (p != null) prefabCount++;
        int total = drops.Count + prefabCount;
        if (total == 0) return;

        int index = 0;
        foreach (var drop in drops)
        {
            WorldItemDrop.Spawn(drop.item, drop.amount, LootPosition(index++, total), 0f);
        }
        if (deathDrops != null)
        {
            foreach (GameObject prefab in deathDrops)
            {
                if (prefab != null) Instantiate(prefab, LootPosition(index++, total) + Vector3.up * 0.3f, Quaternion.identity);
            }
        }

        PlayerProjectile.SpawnBurst(transform.position, lootScatterRadius + 0.5f, new Color(1f, 0.85f, 0.3f), 0.5f);
        FloatingText.Spawn(transform.position + Vector3.up * (HealthBarHeight + 0.8f), "LOOT!", new Color(1f, 0.85f, 0.3f), 7f, 1.6f);
        AudioManager.Play(Sfx.ChestOpen);
    }

    // วางเป็นวงรอบตัวบอส บนพื้นที่เดินได้ (NavMesh)
    private Vector3 LootPosition(int index, int total)
    {
        float angle = (index * 360f / Mathf.Max(1, total) + 15f) * Mathf.Deg2Rad;
        float radius = total == 1 ? 0.8f : lootScatterRadius;
        Vector3 p = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        if (NavMesh.SamplePosition(p, out NavMeshHit hit, 2f, NavMesh.AllAreas)) return hit.position;
        if (NavMesh.SamplePosition(transform.position, out hit, 2f, NavMesh.AllAreas)) return hit.position;
        return transform.position;
    }

    public override void Respawn()
    {
        enraged = false;
        engaged = false;
        pendingSummon = false;
        lastMove = null;
        nextSpecialTime = 0f;
        nextSummonTime = 0f;
        ClearActiveObjects();
        base.Respawn();
        SetHitboxesSuppressed(false);
    }

    private void KillMinions()
    {
        foreach (Enemy minion in minions)
        {
            if (minion != null && !minion.IsDead) minion.Die(null); // ไม่ให้รางวัล
        }
        minions.Clear();
    }

    // ---------- ผู้เล่นตาย → รีเซ็ตการต่อสู้ ----------

    private void OnEnable()
    {
        Player.Died += OnPlayerDied;
    }

    private void OnDisable()
    {
        Player.Died -= OnPlayerDied;
        ClearActiveObjects();
    }

    private void OnPlayerDied()
    {
        if (!resetOnPlayerDeath || IsDead || !gameObject.activeInHierarchy) return;

        StopAllCoroutines(); // หยุดท่าที่กำลังเล่น (ชาร์จ / ทุบ / เรียกลูกน้อง)
        SetCharging(false);
        KillMinions();
        Respawn();           // เลือดเต็ม กลับจุดเริ่ม ล้างโหมดโกรธและเวลาท่าพิเศษ

        FloatingText.Spawn(transform.position + Vector3.up * (HealthBarHeight + 0.6f), "HP restored", new Color(1f, 0.45f, 0.35f), 6f, 1.3f);
        Debug.Log($"{EnemyType} reset: player died");
    }
}
