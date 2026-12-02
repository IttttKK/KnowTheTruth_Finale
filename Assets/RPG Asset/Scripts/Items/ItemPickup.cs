using System.Collections.Generic;
using UnityEngine;

// ของวางในฉาก เก็บเข้ากระเป๋าได้ทุกชนิด (กุญแจ, ยา, อุปกรณ์, เกราะ ฯลฯ) ใช้แทน EquipmentPickup / HealthPotion ได้
// วิธีใช้: วางโมเดลอะไรก็ได้ ใส่ Collider (Is Trigger ก็ได้) และตั้ง Layer ให้ตรงกับ Interactable Layer ของ Player
//          ใส่สคริปต์นี้ แล้วลากไฟล์ไอเทม (เช่น KeyItemSO) ใส่ช่อง Item
// - เดินเข้าใกล้มีป้าย "[E] Pick up ..." กด E เก็บ (หรือติ๊ก Pick Up On Touch = เดินชนแล้วเก็บเลย)
// - Remember Collected: เก็บแล้วจำลงเซฟ โหลดเซฟแล้วของชิ้นนี้ไม่กลับมาอีก (กันกุญแจซ้ำ) แนะนำให้เปิดไว้กับกุญแจ/ของสำคัญ
public class ItemPickup : Identity, IInteractable, IInteractPrompt
{
    // ---------- จำของที่เก็บแล้ว (static + เซฟ) ----------

    private static readonly List<ItemPickup> all = new List<ItemPickup>();
    private static readonly HashSet<string> collectedIds = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        all.Clear();
        collectedIds.Clear();
    }

    [Header("Item")]
    [SerializeField] private ItemSO item;
    [SerializeField, Min(1)] private int amount = 1;

    [Header("การเก็บ")]
    [Tooltip("เดินชนแล้วเก็บเลยโดยไม่ต้องกด E (Collider ต้องเป็น Is Trigger และผู้เล่นมี Tag \"Player\")")]
    [SerializeField] private bool pickUpOnTouch = false;
    [Tooltip("เก็บแล้วจำลงเซฟ โหลดเซฟแล้วไม่เกิดซ้ำ (แนะนำสำหรับกุญแจ)")]
    [SerializeField] private bool rememberCollected = true;
    [Tooltip("ID สำหรับเซฟ ห้ามซ้ำ เว้นว่าง = ใช้ชื่อซีน + ชื่อ + ตำแหน่ง (ถ้าย้ายของทีหลัง เซฟเก่าจะจำไม่ได้)")]
    [SerializeField] private string saveId;

    [Header("ลูกเล่น")]
    [Tooltip("(ไม่บังคับ) โมเดลที่จะหมุน/ลอย ไม่ใส่ = ใช้ลูกตัวแรก (ถ้ามี)")]
    [SerializeField] private Transform visual;
    [SerializeField] private float spinSpeed = 90f;
    [SerializeField] private float bobHeight = 0.12f;
    [SerializeField] private float bobSpeed = 2.5f;

    private Vector3 visualBasePos;
    private bool collected;

    public ItemSO Item => item;

    private string Id => !string.IsNullOrEmpty(saveId) ? saveId
        : $"{gameObject.scene.name}/{name}/{Mathf.RoundToInt(transform.position.x)}_{Mathf.RoundToInt(transform.position.y)}_{Mathf.RoundToInt(transform.position.z)}";

    public string InteractPrompt
    {
        get
        {
            if (item == null || collected) return null;
            string label = amount > 1 ? $"{item.itemName} x{amount}" : item.itemName;
            return $"[E] Pick up {label}";
        }
    }

    private void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
    }

    private void OnDisable()
    {
        all.Remove(this);
    }

    private void Start()
    {
        if (rememberCollected && collectedIds.Contains(Id))
        {
            Destroy(gameObject);
            return;
        }

        if (visual == null && transform.childCount > 0) visual = transform.GetChild(0);
        if (visual != null) visualBasePos = visual.localPosition;
    }

    private void Update()
    {
        if (visual == null) return;
        if (spinSpeed != 0f) visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        if (bobHeight > 0f) visual.localPosition = visualBasePos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    public void Use(Player player)
    {
        if (collected || player == null || player.IsDead) return;
        if (item == null)
        {
            Debug.LogWarning($"{IdentityName} has no Item assigned.");
            return;
        }

        // Inventory ขึ้นข้อความ "+ ชื่อไอเทม" กับเสียงเก็บของให้เอง / กระเป๋าเต็มก็แจ้งเตือนเอง
        if (!player.Inventory.Add(item, amount)) return;

        collected = true;
        if (rememberCollected) collectedIds.Add(Id);
        Destroy(gameObject);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!pickUpOnTouch || collected) return;
        Player player = other.GetComponentInParent<Player>();
        if (player != null) Use(player);
    }

    // ---------- เซฟ / โหลด ----------

    public static List<string> ExportCollected()
    {
        return new List<string>(collectedIds);
    }

    // New Game: ล้างของที่เคยเก็บ (MainMenu เรียก)
    public static void ClearCollected()
    {
        collectedIds.Clear();
    }

    public static void ImportCollected(List<string> ids)
    {
        collectedIds.Clear();
        if (ids != null)
        {
            foreach (string id in ids)
            {
                if (!string.IsNullOrEmpty(id)) collectedIds.Add(id);
            }
        }

        // ของที่อยู่ในฉากตอนนี้แต่เคยเก็บไปแล้วในเซฟ → เอาออก
        foreach (ItemPickup pickup in new List<ItemPickup>(all))
        {
            if (pickup != null && pickup.rememberCollected && collectedIds.Contains(pickup.Id))
            {
                Destroy(pickup.gameObject);
            }
        }
    }
}
