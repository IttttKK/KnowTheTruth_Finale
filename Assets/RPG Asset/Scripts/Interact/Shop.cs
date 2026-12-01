using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class ShopEntry
{
    public ItemSO item;
    [Tooltip("-1 = ใช้ราคา Value ของไอเทม")]
    public int priceOverride = -1;

    public int Price => priceOverride >= 0 ? priceOverride : (item != null ? item.value : 0);
}

// พ่อค้า/ร้านค้า: วางบน NPC หรือวัตถุที่มี Collider แล้วอยู่บน interactableLayer
// ผู้เล่นกด E เพื่อเปิดหน้าต่างซื้อของด้วย Gold
public class Shop : Identity, IInteractable, IInteractPrompt
{
    [SerializeField] private string shopName = "Shop";
    [Tooltip("เว้นว่าง = \"[E] {ชื่อร้าน}\"")]
    [SerializeField] private string promptText = "";
    [Tooltip("สินค้าที่ขาย (ใส่กี่ชิ้นก็ได้ หน้าต่างเลื่อนได้)")]
    [SerializeField] private List<ShopEntry> stock = new List<ShopEntry>();
    [Tooltip("ผู้เล่นขายของให้ร้านได้กี่ส่วนของ Value (0.5 = ครึ่งราคา, 0 = รับซื้อฟรี)")]
    [SerializeField, Range(0f, 1f)] private float sellRatio = 0.5f;

    public string InteractPrompt => string.IsNullOrEmpty(promptText) ? $"[E] {shopName}" : promptText;

    public void Use(Player player)
    {
        if (ShopUI.Instance == null)
        {
            Debug.LogWarning("Shop: no ShopUI in the scene. Add the ShopUI script to your shop window's Canvas.");
            return;
        }
        ShopUI.Instance.Open(shopName, stock, player, sellRatio);
    }
}