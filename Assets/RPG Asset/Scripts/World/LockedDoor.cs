using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// ประตูล็อค: ต้องมีกุญแจ (Required Key) ในกระเป๋าก่อน กด E ถึงจะปลดล็อคและเปิดได้
// - มีกุญแจ: ป้าย "[E] Unlock (ชื่อกุญแจ)"  ไม่มี: ป้าย "Locked — Need ..." และกด E แล้วขึ้นข้อความเตือน
// - ปลดล็อคแล้วกด E เปิด/ปิดได้ตามปกติ (ปิด Can Close = เปิดค้างไว้เลย)
// - เปิดประตูได้ 2 แบบ: มี Animator ที่มี Bool "isOpen" (เหมือน Door เดิม) หรือหมุนบานประตู (Door Panel) เองด้วยโค้ด
// - ประตูที่ปลดล็อคแล้วถูกบันทึกในเซฟ (โหลดเซฟแล้วไม่ต้องใช้กุญแจซ้ำ กันกุญแจหายแต่ประตูกลับมาล็อค)
// วิธีวาง: ใส่สคริปต์นี้บนประตูที่มี Collider (อยู่ใน Interactable Layer ของ Player) แล้วลากไฟล์กุญแจใส่ Required Key
public class LockedDoor : Identity, IInteractable, IInteractPrompt
{
    private static readonly HashSet<string> unlockedIds = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        unlockedIds.Clear();
    }

    [Header("Lock")]
    [Tooltip("กุญแจที่ต้องมีในกระเป๋า (ไอเทมชนิดไหนก็ได้ แนะนำ KeyItemSO)")]
    [SerializeField] private ItemSO requiredKey;
    [Tooltip("ปลดล็อคแล้วกุญแจหายไปจากกระเป๋า")]
    [SerializeField] private bool consumeKey = true;
    [SerializeField] private bool startLocked = true;
    [Tooltip("ปลดล็อคแล้วเปิดประตูทันที")]
    [SerializeField] private bool openOnUnlock = true;
    [Header("หายไปหลังปลดล็อค")]
    [Tooltip("ปลดล็อคแล้วประตูหายไปเลย (SetActive false) แทนการเปิด/ปิด และโหลดเซฟแล้วก็ยังหายอยู่")]
    [SerializeField] private bool disableOnUnlock = false;
    [Tooltip("(ไม่บังคับ) GameObject ที่จะปิด ไม่ใส่ = ปิดประตูนี้ทั้งก้อน")]
    [SerializeField] private GameObject disableTarget;
    [Tooltip("รอกี่วินาทีหลังปลดล็อคก่อนหายไป (ให้ข้อความ Unlocked! / เสียง ทันเล่น)")]
    [SerializeField, Min(0f)] private float disableDelay = 0.3f;
    [Tooltip("(ไม่บังคับ) เอฟเฟกต์ตอนหายไป เช่น ฝุ่น/ประกาย (Prefab)")]
    [SerializeField] private GameObject disableEffect;

    [Tooltip("ID สำหรับเซฟ ห้ามซ้ำกับประตูอื่น เว้นว่าง = ใช้ชื่อซีน + ชื่อ + ตำแหน่ง (ถ้าย้ายประตูทีหลัง เซฟเก่าจะจำไม่ได้)")]
    [SerializeField] private string saveId;

    [Header("Open / Close")]
    [SerializeField] private bool canClose = true;
    [Tooltip("(ไม่บังคับ) บานประตูที่จะหมุนเปิด ถ้าไม่มี Animator ที่มี Bool \"isOpen\"")]
    [SerializeField] private Transform doorPanel;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float openSpeed = 240f; // องศาต่อวินาที
    [Tooltip("(ไม่บังคับ) Collider ที่ขวางทาง จะถูกปิดตอนประตูเปิด (เช่น Collider ของบานประตู)")]
    [SerializeField] private Collider blockingCollider;

    [Header("Prompt")]
    [SerializeField] private string unlockPrompt = "[E] Unlock ({0})";
    [SerializeField] private string lockedPrompt = "Locked - Need {0}";
    [SerializeField] private string openPrompt = "[E] Open";
    [SerializeField] private string closePrompt = "[E] Close";

    private bool isLocked;
    private bool isOpen;
    private Animator animator;
    private bool hasAnimatorParam;
    private Quaternion closedRotation;
    private Coroutine rotateRoutine;
    private Player cachedPlayer;

    public bool IsLocked => isLocked;
    public bool IsOpen => isOpen;
    private string KeyName => requiredKey != null ? requiredKey.itemName : "a key";
    private string Id => !string.IsNullOrEmpty(saveId) ? saveId
        : $"{gameObject.scene.name}/{name}/{Mathf.RoundToInt(transform.position.x)}_{Mathf.RoundToInt(transform.position.y)}_{Mathf.RoundToInt(transform.position.z)}";

    private void Awake()
    {
        animator = GetComponentInChildren<Animator>();
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "isOpen" && p.type == AnimatorControllerParameterType.Bool) hasAnimatorParam = true;
            }
        }
        if (doorPanel != null) closedRotation = doorPanel.localRotation;

        isLocked = startLocked && requiredKey != null && !unlockedIds.Contains(Id);
    }

    private void Start()
    {
        // โหลดเซฟ/กลับเข้าซีน: ประตูที่เคยปลดแล้ว → หายไปเลย
        if (disableOnUnlock && requiredKey != null && unlockedIds.Contains(Id)) DisableNow(false);
    }

    private GameObject DisableTargetObject => disableTarget != null ? disableTarget : gameObject;

    private void DisableNow(bool playEffect)
    {
        GameObject target = DisableTargetObject;
        if (playEffect && disableEffect != null)
        {
            Destroy(Instantiate(disableEffect, target.transform.position, target.transform.rotation), 5f);
        }
        target.SetActive(false);
    }

    private IEnumerator DisableAfterDelay()
    {
        if (disableDelay > 0f) yield return new WaitForSeconds(disableDelay);
        DisableNow(true);
    }

    // ---------- ป้าย ----------

    public string InteractPrompt
    {
        get
        {
            if (isLocked)
            {
                if (cachedPlayer == null) cachedPlayer = FindFirstObjectByType<Player>();
                bool hasKey = cachedPlayer != null && cachedPlayer.Inventory.Count(requiredKey) > 0;
                return string.Format(hasKey ? unlockPrompt : lockedPrompt, KeyName);
            }
            if (disableOnUnlock) return null; // กำลังจะหายไป
            if (isOpen && !canClose) return null;
            return isOpen ? closePrompt : openPrompt;
        }
    }

    // ---------- กด E ----------

    public void Use(Player player)
    {
        if (player == null) return;

        if (isLocked)
        {
            if (player.Inventory.Count(requiredKey) <= 0)
            {
                FloatingText.Spawn(transform.position + Vector3.up * 2.2f, $"Need {KeyName}", new Color(1f, 0.6f, 0.3f), 4.5f, 1.2f);
                return;
            }

            if (consumeKey) player.Inventory.Remove(requiredKey, 1);
            isLocked = false;
            unlockedIds.Add(Id);
            FloatingText.Spawn(transform.position + Vector3.up * 2.2f, "Unlocked!", new Color(1f, 0.9f, 0.4f), 5f, 1.2f);
            AudioManager.Play(Sfx.ChestOpen);

            if (disableOnUnlock)
            {
                if (blockingCollider != null) blockingCollider.enabled = false; // เดินผ่านได้ทันทีระหว่างรอหาย
                StartCoroutine(DisableAfterDelay());
                return;
            }
            if (openOnUnlock) SetOpen(true);
            return;
        }

        if (disableOnUnlock) return;
        if (isOpen && !canClose) return;
        SetOpen(!isOpen);
    }

    private void SetOpen(bool open)
    {
        isOpen = open;
        if (hasAnimatorParam) animator.SetBool("isOpen", open);

        if (doorPanel != null)
        {
            if (rotateRoutine != null) StopCoroutine(rotateRoutine);
            Quaternion target = open ? closedRotation * Quaternion.Euler(0f, openAngle, 0f) : closedRotation;
            rotateRoutine = StartCoroutine(RotateTo(target));
        }

        if (blockingCollider != null) blockingCollider.enabled = !open;
    }

    private IEnumerator RotateTo(Quaternion target)
    {
        while (Quaternion.Angle(doorPanel.localRotation, target) > 0.1f)
        {
            doorPanel.localRotation = Quaternion.RotateTowards(doorPanel.localRotation, target, openSpeed * Time.deltaTime);
            yield return null;
        }
        doorPanel.localRotation = target;
        rotateRoutine = null;
    }

    // ---------- เซฟ / โหลด (GameManager เรียก) ----------

    public static List<string> ExportUnlocked()
    {
        return new List<string>(unlockedIds);
    }

    // เริ่มเกมใหม่: ล้างประตูที่ปลดล็อคไว้ทั้งหมด (MainMenu เรียกตอนกด New Game)
    public static void ClearUnlocked()
    {
        unlockedIds.Clear();
    }

    public static void ImportUnlocked(List<string> ids)
    {
        unlockedIds.Clear();
        if (ids == null) return;
        foreach (string id in ids)
        {
            if (!string.IsNullOrEmpty(id)) unlockedIds.Add(id);
        }

        // ประตูในซีนที่ถูกสร้างไปแล้ว: ปลดล็อคตามเซฟ (ไม่เปิดเอง ให้ผู้เล่นกดเปิด)
        foreach (LockedDoor door in FindObjectsByType<LockedDoor>(FindObjectsSortMode.None))
        {
            if (door.isLocked && unlockedIds.Contains(door.Id)) door.isLocked = false;
            if (door.disableOnUnlock && door.requiredKey != null && unlockedIds.Contains(door.Id)) door.DisableNow(false);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (doorPanel == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(doorPanel.position, doorPanel.position + Quaternion.Euler(0f, openAngle, 0f) * doorPanel.forward * 1.5f);
    }
}
