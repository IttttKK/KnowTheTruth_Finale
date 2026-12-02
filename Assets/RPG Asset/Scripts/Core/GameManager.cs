using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Singleton: สถานะรวมของเกม (Gold/Exp/Level/Life/Checkpoint/จบเกม) + ระบบเซฟ + ตัวจัดการหน้าต่าง UI ที่หยุดเกม
// การแสดงผล UI อยู่ที่ UIManager
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ระบบ Currency (Gold) ก็เป็นสถานะรวมของเกมเหมือน Exp/Level: enemy แค่ "ดรอป" ให้ ไม่ได้ถือเงินเป็นของตัวเอง
    private int gold;
    public int Gold => gold;

    // ระบบ Exp/Level ของผู้เล่นอยู่ที่นี่: มันคือสถานะความก้าวหน้ารวมของเกม ไม่ใช่สถานะเฉพาะตัวของ Character แต่ละตัว
    private int experiencePoints;
    private int level = 1;

    public int Level => level;
    public int Experience => experiencePoints;
    public int ExpToNextLevel => level * 100;

    [SerializeField] private int StartLife = 3;
    private int life;
    public int Life { get { return life; } set { life = value; } }

    public float respawnDelay = 5f;
    private Vector3 checkPoint;

    public Player player;

    [Header("Save System")]
    [Tooltip("ลาก GameDatabase (Create > Game > Database) ที่ใส่ไอเทม/ภารกิจทั้งหมดมาไว้ที่นี่ ใช้แปลงชื่อ <-> asset ตอนเซฟ/โหลด")]
    [SerializeField] private GameDatabase database;
    public GameDatabase Database => database;

    // เกมจบแล้ว (ชนะหรือแพ้) กัน OnPlayerDeath/EnterWinZone ทำงานซ้ำหรือสลับผลกันเอง
    private bool isGameEnded;
    public bool IsGameEnded => isGameEnded;

    // หน้าต่างที่เปิดอยู่ (ร้านค้า/กระเป๋า/บทสนทนา/พัก): เปิดแล้วหยุดเวลาและปิดการควบคุมผู้เล่น
    private int modalCount;
    public bool IsModalOpen => modalCount > 0;
    public int LastModalCloseFrame { get; private set; } = -1;

    private void Awake()
    {
        // กันไม่ให้มี GameManager ซ้ำสองตัวในซีนเดียวกัน ถ้ามีอยู่แล้วให้ทำลายตัวที่เพิ่งสร้างทิ้ง
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f; // กันค้างจากซีนก่อนหน้าที่หยุดเวลาไว้
    }

    private void Start()
    {
        player = FindAnyObjectByType<Player>();
        if (player != null)
        {
            checkPoint = player.transform.position;
        }
        else
        {
            Debug.LogWarning("GameManager: no Player found in the scene.");
        }
        life = StartLife;

        EnsureSystems();

        UIManager.Instance?.UpdateExpUI(experiencePoints, ExpToNextLevel);
        UIManager.Instance?.UpdateLevelUI(level);
        UIManager.Instance?.UpdateGoldUI(gold);
        UIManager.Instance?.UpdateLifeUI(life);

        if (SaveSystem.PendingLoad)
        {
            SaveSystem.PendingLoad = false;
            StartCoroutine(LoadRoutine());
        }
    }

    // ระบบที่ไม่ต้องตั้งค่าใน Inspector: สร้างให้เองถ้ายังไม่มีในซีน
    private void EnsureSystems()
    {
        if (FindFirstObjectByType<QuestManager>() == null) gameObject.AddComponent<QuestManager>();
        if (FindFirstObjectByType<InventoryUI>() == null) gameObject.AddComponent<InventoryUI>();
        if (FindFirstObjectByType<GameMenu>() == null) gameObject.AddComponent<GameMenu>();
    }

    // ---------- Gold / Exp ----------

    public void AddGold(int amount)
    {
        gold += amount;
        Debug.Log($"Gained {amount} gold. Total: {gold}");
        UIManager.Instance?.UpdateGoldUI(gold);
    }

    public bool TrySpendGold(int amount)
    {
        if (amount < 0 || gold < amount) return false;
        gold -= amount;
        UIManager.Instance?.UpdateGoldUI(gold);
        return true;
    }

    public void GainExperience(int exp)
    {
        int levelBefore = level;
        experiencePoints += exp;
        Debug.Log($"Player gained {exp} experience points.");
        CheckLevelUp();

        // เลเวลอัปแล้วต้องมีผลจริง: เพิ่มค่าพลังให้ Player
        if (level > levelBefore && player != null)
        {
            player.ApplyLevelUps(level);
        }

        UIManager.Instance?.UpdateExpUI(experiencePoints, ExpToNextLevel);
        UIManager.Instance?.UpdateLevelUI(level);
    }

    private void CheckLevelUp()
    {
        while (experiencePoints >= ExpToNextLevel)
        {
            experiencePoints -= ExpToNextLevel;
            level++;
            Debug.Log($"Leveled up to Level {level}!");
        }
    }

    // ---------- Life / Respawn / End game ----------

    public void OnPlayerDeath()
    {
        if (isGameEnded) return;

        life = Mathf.Max(life - 1, 0);
        if (life <= 0)
        {
            // GameOver
            isGameEnded = true;
            SetEnablePlayer(false);
            UIManager.Instance?.SetVisibleLosePenel(true);
            GameMenu.Instance?.ShowEndScreen(false);
        }
        else
        {
            StartCoroutine(Respawn());
        }
        UIManager.Instance?.UpdateLifeUI(life);
    }

    private IEnumerator Respawn()
    {
        yield return new WaitForSeconds(respawnDelay);

        if (isGameEnded || player == null) yield break;

        SetEnablePlayer(true);
        player.RespawnAt(checkPoint);
    }

    public void SetEnablePlayer(bool enable)
    {
        if (player != null)
        {
            player.enabled = enable;
        }
    }

    public void SetCheckPoint(Vector3 pos)
    {
        checkPoint = pos;
    }

    public Vector3 CheckpointPosition => checkPoint;

    // วาร์ปผู้เล่นกลับ checkpoint ล่าสุด (เช่น ตกแมพ) ไม่ฟื้นเลือด ไม่หัก Life
    public bool TeleportPlayerToCheckpoint()
    {
        if (isGameEnded || player == null || player.IsDead) return false;
        player.TeleportTo(checkPoint);
        return true;
    }

    public void EnterWinZone()
    {
        if (isGameEnded) return;

        // you Win!!
        isGameEnded = true;
        SetEnablePlayer(false);
        UIManager.Instance?.SetVisibleWinPenel(true);
        GameMenu.Instance?.ShowEndScreen(true);
    }

    // ---------- Modal windows ----------

    public void OpenModal()
    {
        modalCount++;
        ApplyModalState();
    }

    public void CloseModal()
    {
        modalCount = Mathf.Max(0, modalCount - 1);
        LastModalCloseFrame = Time.frameCount; // กัน Esc เดียวกันปิดหน้าต่างแล้วไปเปิดเมนูพักต่อ
        ApplyModalState();
    }

    private void ApplyModalState()
    {
        bool open = modalCount > 0;
        Time.timeScale = open ? 0f : 1f;

        // ผู้เล่นที่ตายอยู่หรือเกมจบแล้วต้องไม่ถูกเปิดควบคุมกลับมา
        if (!isGameEnded && player != null && !player.IsDead)
        {
            player.enabled = !open;
        }
    }

    // ---------- Save / Load ----------

    public bool SaveGame()
    {
        if (isGameEnded || player == null || player.IsDead) return false;

        SaveData data = new SaveData();
        data.sceneName = SceneManager.GetActiveScene().name;
        data.level = level;
        data.experience = experiencePoints;
        data.gold = gold;
        data.life = life;
        data.hp = player.Hp;
        data.checkpointX = checkPoint.x;
        data.checkpointY = checkPoint.y;
        data.checkpointZ = checkPoint.z;
        data.weaponId = player.EquippedWeapon != null ? player.EquippedWeapon.name : "";
        data.shieldId = player.EquippedShield != null ? player.EquippedShield.name : "";
        foreach (ArmorSO armor in player.EquippedArmor)
        {
            if (armor != null) data.armorIds.Add(armor.name);
        }
        data.savedAt = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm");

        foreach (InventorySlot slot in player.Inventory.Slots)
        {
            if (slot.item != null)
            {
                data.inventory.Add(new ItemSave { id = slot.item.name, count = slot.count });
            }
        }
        if (QuestManager.Instance != null)
        {
            data.quests = QuestManager.Instance.Export();
        }

        data.unlockedDoors = LockedDoor.ExportUnlocked();
        data.activatedWarps = WarpPillar.ExportActivated();
        data.collectedPickups = ItemPickup.ExportCollected();

        SaveSystem.Save(data);
        FloatingText.Spawn(player.transform.position + Vector3.up * 2.2f, "Game Saved", Color.cyan, 5f, 1.2f);
        return true;
    }

    // รอ 1 เฟรมให้ทุกอย่าง Start เสร็จก่อน (Player.Start ตั้งค่า controller/animator) แล้วค่อยใส่ข้อมูลที่เซฟไว้
    private IEnumerator LoadRoutine()
    {
        yield return null;

        SaveData data = SaveSystem.Load();
        if (data == null) yield break;

        level = Mathf.Max(1, data.level);
        experiencePoints = Mathf.Max(0, data.experience);
        gold = Mathf.Max(0, data.gold);
        life = data.life > 0 ? data.life : StartLife;
        checkPoint = new Vector3(data.checkpointX, data.checkpointY, data.checkpointZ);

        if (player != null)
        {
            player.ApplyLevelUps(level, false);

            if (database != null)
            {
                EquipmentSO weapon = database.FindItem(data.weaponId) as EquipmentSO;
                EquipmentSO shield = database.FindItem(data.shieldId) as EquipmentSO;
                if (weapon != null) player.Equip(weapon);
                if (shield != null) player.Equip(shield);
                if (data.armorIds != null)
                {
                    foreach (string armorId in data.armorIds)
                    {
                        ArmorSO armor = database.FindItem(armorId) as ArmorSO;
                        if (armor != null) player.EquipArmor(armor);
                    }
                }

                player.Inventory.Clear();
                foreach (ItemSave saved in data.inventory)
                {
                    ItemSO item = database.FindItem(saved.id);
                    if (item != null) player.Inventory.Add(item, saved.count, true);
                }
            }
            else
            {
                Debug.LogWarning("GameManager: assign a GameDatabase to restore equipment/inventory/quests.");
            }

            player.RespawnAt(checkPoint);
            player.Hp = Mathf.Clamp(data.hp, 1, player.MaxHp);
            UIManager.Instance?.UpdateHealthUI(player.Hp, player.MaxHp);
        }

        QuestManager.Instance?.Import(data.quests, database);
        LockedDoor.ImportUnlocked(data.unlockedDoors);
        WarpPillar.ImportActivated(data.activatedWarps);
        ItemPickup.ImportCollected(data.collectedPickups);

        UIManager.Instance?.UpdateExpUI(experiencePoints, ExpToNextLevel);
        UIManager.Instance?.UpdateLevelUI(level);
        UIManager.Instance?.UpdateGoldUI(gold);
        UIManager.Instance?.UpdateLifeUI(life);
        Debug.Log("Game loaded.");
    }
}