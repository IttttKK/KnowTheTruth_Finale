using System.Collections;
using UnityEngine;

// Singleton: มี instance เดียวในเกม ให้ Player/Enemy/ระบบอื่นเรียกได้จาก GameManager.Instance
// ส่วนการแสดงผล UI ทั้งหมดอยู่ที่ UIManager
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    // ระบบ Currency (Gold) ก็เป็นสถานะรวมของเกมเหมือน Exp/Level: enemy แค่ "ดรอป" ให้ ไม่ได้ถือเงินเป็นของตัวเอง
    private int gold;
    public int Gold => gold;

    // ระบบ Exp/Level ของผู้เล่นย้ายมาอยู่ที่นี่: มันคือสถานะความก้าวหน้ารวมของเกม ไม่ใช่สถานะเฉพาะตัวของ Character แต่ละตัว
    // (enemy ไม่มีเลเวลเป็นของตัวเอง มันแค่ "ให้" exp เวลาตาย) จึงเหมาะกับ Singleton ตัวเดียวที่ทุกคนเรียกเข้ามาได้ มากกว่าผูกไว้กับ Character
    private int experiencePoints;
    private int level = 1;

    public int Level => level;
    public int ExpToNextLevel => level * 100;

    [SerializeField] private int StartLife = 3;
    private int life;
    public int Life { get { return life; } set { life = value; } }

    public float respawnDelay = 5f;
    private Vector3 checkPoint;

    public Player player;

    // เกมจบแล้ว (ชนะหรือแพ้) กัน OnPlayerDeath/EnterWinZone ทำงานซ้ำหรือสลับผลกันเอง
    private bool isGameEnded;
    public bool IsGameEnded => isGameEnded;

    private void Awake()
    {
        // กันไม่ให้มี GameManager ซ้ำสองตัวในซีนเดียวกัน ถ้ามีอยู่แล้วให้ทำลายตัวที่เพิ่งสร้างทิ้ง
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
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

        UIManager.Instance?.UpdateExpUI(experiencePoints, ExpToNextLevel);
        UIManager.Instance?.UpdateLevelUI(level);
        UIManager.Instance?.UpdateGoldUI(gold);
        UIManager.Instance?.UpdateLifeUI(life);
    }

    public void AddGold(int amount)
    {
        gold += amount;
        Debug.Log($"Gained {amount} gold. Total: {gold}");
        UIManager.Instance?.UpdateGoldUI(gold);
    }

    public void GainExperience(int exp)
    {
        experiencePoints += exp;
        Debug.Log($"Player gained {exp} experience points.");
        CheckLevelUp();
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

    public void EnterWinZone()
    {
        if (isGameEnded) return;

        // you Win!!
        isGameEnded = true;
        SetEnablePlayer(false);
        UIManager.Instance?.SetVisibleWinPenel(true);
    }
}