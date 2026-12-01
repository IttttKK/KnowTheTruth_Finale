using System.Collections.Generic;
using UnityEngine;

// เสาวาร์ป (แบบกองไฟ Dark Souls)
// - กด E ครั้งแรก: เปิดใช้งานเสา + ตั้งเป็นจุดเกิดใหม่ (Respawn Point) + เซฟเกม
// - กด E ครั้งต่อไป: ตั้งเป็นจุดเกิดใหม่ + เซฟ แล้วเปิดลิสต์ชื่อเสาที่เคยเปิดแล้ว คลิกชื่อเพื่อวาร์ป
// - วาร์ปแล้วจุดเกิดใหม่ย้ายไปที่เสาปลายทาง และมี VFX ขึ้นที่ตัวผู้เล่นทั้งตอนหายตัวและตอนโผล่
// - เสาที่เปิดแล้วถูกบันทึกในเซฟ (โหลดเซฟแล้วยังวาร์ปไปได้)
// วิธีวาง: ใส่สคริปต์นี้บนโมเดลเสาที่มี Collider (อยู่ใน Interactable Layer ของ Player) ตั้งชื่อใน Display Name
public class WarpPillar : Identity, IInteractable, IInteractPrompt
{
    // ---------- ข้อมูลรวม (static) ----------

    private static readonly List<WarpPillar> all = new List<WarpPillar>();
    private static readonly HashSet<string> activatedIds = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        all.Clear();
        activatedIds.Clear();
    }

    [Header("Warp Pillar")]
    [Tooltip("ชื่อที่ขึ้นในลิสต์วาร์ป")]
    [SerializeField] private string displayName = "Warp Pillar";
    [Tooltip("(ไม่บังคับ) คำอธิบายสั้นๆ ใต้ชื่อในลิสต์ เช่น ชื่อพื้นที่")]
    [SerializeField] private string areaDescription = "";
    [Tooltip("ลำดับในลิสต์ (น้อยขึ้นก่อน)")]
    [SerializeField] private int sortOrder = 0;
    [Tooltip("เปิดใช้งานไว้ตั้งแต่เริ่มเกม (เช่น เสาที่จุดเริ่มต้น)")]
    [SerializeField] private bool activeFromStart = false;
    [Tooltip("ID สำหรับเซฟ ห้ามซ้ำกับเสาอื่น เว้นว่าง = ใช้ชื่อซีน + ชื่อ + ตำแหน่ง (ถ้าย้ายเสาทีหลัง เซฟเก่าจะจำไม่ได้)")]
    [SerializeField] private string saveId;

    [Header("จุดที่ผู้เล่นโผล่")]
    [Tooltip("(ไม่บังคับ) จุดที่ผู้เล่นจะโผล่/เกิดใหม่ ไม่ใส่ = หน้าเสาตามระยะ Spawn Distance")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private float spawnDistance = 1.8f;

    [Header("หน้าตา")]
    [Tooltip("(ไม่บังคับ) ของที่จะเปิดเมื่อเสาถูกเปิดใช้งาน เช่น คริสตัลเรืองแสง / Particle / Light")]
    [SerializeField] private GameObject activeVisual;
    [Tooltip("(ไม่บังคับ) ของที่จะโชว์ตอนยังไม่เปิดใช้งาน")]
    [SerializeField] private GameObject inactiveVisual;
    [SerializeField] private Color warpColor = new Color(0.35f, 0.75f, 1f);
    [Tooltip("(ไม่บังคับ) Prefab VFX ของคุณเอง (เช่น จาก Asset Store) จะเล่นที่ตัวผู้เล่นแทนเอฟเฟกต์ที่สร้างให้")]
    [SerializeField] private GameObject warpEffectPrefab;

    [Header("ป้าย")]
    [SerializeField] private string activatePrompt = "[E] Activate {0}";
    [SerializeField] private string usePrompt = "[E] {0} - Warp";

    private bool activated;

    public string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public string AreaDescription => areaDescription;
    public int SortOrder => sortOrder;
    public bool IsActivated => activated;
    public Color WarpColor => warpColor;
    public GameObject WarpEffectPrefab => warpEffectPrefab;

    private string Id => !string.IsNullOrEmpty(saveId) ? saveId
        : $"{gameObject.scene.name}/{name}/{Mathf.RoundToInt(transform.position.x)}_{Mathf.RoundToInt(transform.position.y)}_{Mathf.RoundToInt(transform.position.z)}";

    public string InteractPrompt => string.Format(activated ? usePrompt : activatePrompt, DisplayName);

    // ---------- Lifecycle ----------

    private void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
    }

    private void OnDisable()
    {
        all.Remove(this);
    }

    private void Awake()
    {
        if (activeFromStart) activatedIds.Add(Id);
        activated = activatedIds.Contains(Id);
        RefreshVisual();
    }

    private void RefreshVisual()
    {
        if (activeVisual != null) activeVisual.SetActive(activated);
        if (inactiveVisual != null) inactiveVisual.SetActive(!activated);
    }

    // ---------- Interact ----------

    public void Use(Player player)
    {
        if (player == null || player.IsDead) return;

        if (!activated)
        {
            Activate();
            WarpVfx.Spawn(transform.position, warpColor, null, 1.2f);
            AudioManager.Play(Sfx.QuestComplete);
            SetAsRespawn(player, $"{DisplayName} activated");
            return;
        }

        SetAsRespawn(player, null);
        WarpUI.Instance.Open(this, player);
    }

    private void Activate()
    {
        activated = true;
        activatedIds.Add(Id);
        RefreshVisual();
    }

    // ตั้งเป็นจุดเกิดใหม่ + เซฟ (ใช้ทั้งตอนกดเสา และตอนวาร์ปมาถึง)
    public void SetAsRespawn(Player player, string message)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        gm.SetCheckPoint(SpawnPosition);
        gm.SaveGame();

        if (!string.IsNullOrEmpty(message) && player != null)
        {
            FloatingText.Spawn(player.transform.position + Vector3.up * 2.6f, message, warpColor, 5f, 1.4f);
        }
    }

    // จุดที่ผู้เล่นโผล่: spawnPoint หรือหน้าเสา แล้ววางลงบนพื้น
    public Vector3 SpawnPosition
    {
        get
        {
            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position + transform.forward * spawnDistance;
            return SnapToGround(pos);
        }
    }

    // หันหน้าออกจากเสา
    public Quaternion SpawnRotation
    {
        get
        {
            Vector3 forward = spawnPoint != null ? spawnPoint.forward : transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(forward) : Quaternion.identity;
        }
    }

    private Vector3 SnapToGround(Vector3 pos)
    {
        RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 3f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Vector3 result = pos;
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.collider.GetComponentInParent<Player>() != null) continue;
            if (hit.distance < best)
            {
                best = hit.distance;
                result = hit.point + Vector3.up * 0.05f;
            }
        }
        return result;
    }

    // ---------- ลิสต์ / เซฟ ----------

    // เสาที่เปิดแล้วในซีนนี้ เรียงตาม Sort Order แล้วตามชื่อ
    public static List<WarpPillar> GetActivated()
    {
        List<WarpPillar> list = new List<WarpPillar>();
        foreach (WarpPillar p in all)
        {
            if (p != null && p.activated) list.Add(p);
        }
        list.Sort((a, b) => a.sortOrder != b.sortOrder ? a.sortOrder.CompareTo(b.sortOrder)
            : string.Compare(a.DisplayName, b.DisplayName, System.StringComparison.Ordinal));
        return list;
    }

    public static List<string> ExportActivated()
    {
        return new List<string>(activatedIds);
    }

    // เริ่มเกมใหม่: ล้างเสาที่เปิดไว้ทั้งหมด (MainMenu เรียกตอนกด New Game)
    public static void ClearActivated()
    {
        activatedIds.Clear();
    }

    public static void ImportActivated(List<string> ids)
    {
        activatedIds.Clear();
        foreach (WarpPillar p in all)
        {
            if (p != null && p.activeFromStart) activatedIds.Add(p.Id);
        }
        if (ids != null)
        {
            foreach (string id in ids)
            {
                if (!string.IsNullOrEmpty(id)) activatedIds.Add(id);
            }
        }

        foreach (WarpPillar p in all)
        {
            if (p == null) continue;
            p.activated = activatedIds.Contains(p.Id);
            p.RefreshVisual();
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position + transform.forward * spawnDistance;
        Gizmos.color = warpColor;
        Gizmos.DrawWireSphere(pos, 0.4f);
        Gizmos.DrawLine(pos, pos + (spawnPoint != null ? spawnPoint.forward : transform.forward));
    }
#endif
}
