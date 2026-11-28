using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class InventorySlot
{
    public ItemSO item;
    public int count;
}

// กระเป๋าของผู้เล่น (Player สร้างให้เองอัตโนมัติผ่าน player.Inventory)
// ไอเทมที่ Stackable (ยา) ซ้อนกองเดียวกัน, ไม่ Stackable (อุปกรณ์) กินช่องละชิ้น
public class Inventory : MonoBehaviour
{
    [SerializeField, Min(1)] private int capacity = 16;

    private readonly List<InventorySlot> slots = new List<InventorySlot>();
    private Player player;

    public event System.Action Changed;
    public IReadOnlyList<InventorySlot> Slots => slots;
    public int Capacity => capacity;

    private void Awake()
    {
        player = GetComponent<Player>();
    }

    public int Count(ItemSO item)
    {
        int total = 0;
        foreach (InventorySlot slot in slots)
        {
            if (slot.item == item) total += slot.count;
        }
        return total;
    }

    private InventorySlot FindSlot(ItemSO item)
    {
        foreach (InventorySlot slot in slots)
        {
            if (slot.item == item) return slot;
        }
        return null;
    }

    public bool CanAdd(ItemSO item, int amount = 1)
    {
        if (item == null || amount <= 0) return false;
        if (item.Stackable && FindSlot(item) != null) return true;

        int needed = item.Stackable ? 1 : amount;
        return slots.Count + needed <= capacity;
    }

    // เช็คว่าใส่ของทั้งชุดได้ครบไหม (ใช้กับหีบสมบัติ จะได้ไม่ทำของหาย)
    public bool CanAddAll(IEnumerable<ItemSO> items)
    {
        int newSlots = 0;
        List<ItemSO> counted = new List<ItemSO>();
        foreach (ItemSO item in items)
        {
            if (item == null) continue;
            if (item.Stackable)
            {
                if (FindSlot(item) != null || counted.Contains(item)) continue;
                counted.Add(item);
            }
            newSlots++;
        }
        return slots.Count + newSlots <= capacity;
    }

    public bool Add(ItemSO item, int amount = 1, bool silent = false)
    {
        if (!CanAdd(item, amount))
        {
            if (!silent && player != null)
            {
                FloatingText.Spawn(player.transform.position + Vector3.up * 2.2f, "Inventory full", new Color(1f, 0.5f, 0.4f), 4.5f, 1.1f);
            }
            return false;
        }

        if (item.Stackable)
        {
            InventorySlot slot = FindSlot(item);
            if (slot != null) slot.count += amount;
            else slots.Add(new InventorySlot { item = item, count = amount });
        }
        else
        {
            for (int i = 0; i < amount; i++)
            {
                slots.Add(new InventorySlot { item = item, count = 1 });
            }
        }

        if (!silent && player != null)
        {
            FloatingText.Spawn(player.transform.position + Vector3.up * (2f + Random.Range(0f, 0.5f)),
                "+ " + item.itemName, new Color(0.8f, 0.95f, 1f), 4f, 1.1f);
            AudioManager.Play(Sfx.Pickup);
        }

        Changed?.Invoke();
        return true;
    }

    public bool Remove(ItemSO item, int amount = 1)
    {
        if (item == null || amount <= 0 || Count(item) < amount) return false;

        for (int i = slots.Count - 1; i >= 0 && amount > 0; i--)
        {
            if (slots[i].item != item) continue;

            int take = Mathf.Min(slots[i].count, amount);
            slots[i].count -= take;
            amount -= take;
            if (slots[i].count <= 0) slots.RemoveAt(i);
        }

        Changed?.Invoke();
        return true;
    }

    // ใช้ไอเทม 1 ชิ้นจากกระเป๋า (ยา = กินแล้วหมดไป, อุปกรณ์ = สวมใส่ และของเดิมที่ใส่อยู่ย้ายกลับเข้ากระเป๋า)
    public bool Use(ItemSO item)
    {
        if (player == null || item == null || Count(item) <= 0) return false;

        if (!item.CanUse(player))
        {
            FloatingText.Spawn(player.transform.position + Vector3.up * 2.2f, "Can't use now", new Color(1f, 0.8f, 0.4f), 4f, 0.9f);
            return false;
        }

        // เอาออกก่อน เพื่อให้ Equip คืนของเดิมเข้าช่องที่ว่างขึ้นได้
        Remove(item, 1);
        item.ApplyEffect(player);
        return true;
    }

    public void Clear()
    {
        slots.Clear();
        Changed?.Invoke();
    }
}
