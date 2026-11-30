using System.Collections.Generic;
using UnityEngine;

// Interactable (กด E) เหมือน Door/Switch เดิม: เปิดครั้งเดียวแล้วเก็บไอเทมทั้งหมดในหีบเข้ากระเป๋า
public class TreasureChest : Identity, IInteractable, IInteractPrompt
{
    [SerializeField] private bool isOpen = false;
    [SerializeField] private string promptText = "[E] Open Chest";
    [SerializeField] private List<ItemSO> lootItems = new List<ItemSO>();
    private Animator animator;

    // เปิดแล้ว (หีบว่าง) ไม่ต้องโชว์ป้าย
    public string InteractPrompt => isOpen ? null : promptText;

    private void Awake()
    {
        animator = GetComponent<Animator>();
    }

    public void Use(Player player)
    {
        if (isOpen)
        {
            Debug.Log($"{IdentityName} is already empty.");
            return;
        }

        // กระเป๋าไม่พอสำหรับของทั้งหมด: ยังไม่เปิด (ไม่ให้ของหาย) ให้ผู้เล่นไปเคลียร์ที่ก่อน
        if (!player.Inventory.CanAddAll(lootItems))
        {
            FloatingText.Spawn(player.transform.position + Vector3.up * 2.2f, "Inventory full", new Color(1f, 0.5f, 0.4f), 4.5f, 1.1f);
            return;
        }

        isOpen = true;

        if (animator != null)
        {
            animator.SetBool("isOpen", true);
        }
        AudioManager.Play(Sfx.ChestOpen);

        foreach (ItemSO item in lootItems)
        {
            if (item != null)
            {
                player.Inventory.Add(item);
            }
        }
        Debug.Log($"Opened {IdentityName} and received {lootItems.Count} item(s).");
    }
}
