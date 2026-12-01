using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าต่างร้านค้า (สร้างด้วยโค้ดเอง ไม่ต้องทำ UI ใน Editor)
// แท็บ Buy = ซื้อของในร้าน, แท็บ Sell = ขายของในกระเป๋า (ได้ราคา Value × Sell Ratio ของร้าน)
// รายการเลื่อนด้วยลูกกลิ้งเมาส์ได้ ใส่ของกี่ชิ้นก็ได้
public class ShopUI : MonoBehaviour
{
    private static ShopUI instance;
    public static ShopUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new GameObject("ShopUI").AddComponent<ShopUI>();
            }
            return instance;
        }
    }

    private static readonly Color TabActive = new Color(0.85f, 0.62f, 0.2f);

    private GameObject root;
    private TMP_Text titleText;
    private TMP_Text goldText;
    private TMP_Text messageText;
    private RectTransform listContent;
    private ScrollRect scroll;
    private Button buyTab;
    private Button sellTab;

    private List<ShopEntry> entries;
    private Player player;
    private float sellRatio = 0.5f;
    private bool sellMode;
    private bool isOpen;

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("ShopCanvas", 60);
        canvas.transform.SetParent(transform, false);

        root = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Dim", RuntimeUI.DimColor).gameObject;
        RectTransform panel = RuntimeUI.CreatePanel(root.transform, "Panel", new Vector2(780f, 820f), RuntimeUI.PanelColor);
        RuntimeUI.AddVerticalLayout(panel, 12f, 24f);

        titleText = RuntimeUI.CreateText(panel, "Shop", 46, TextAlignmentOptions.Center, RuntimeUI.Gold, 64f);
        goldText = RuntimeUI.CreateText(panel, "", 28, TextAlignmentOptions.Center, null, 40f);

        // แท็บ Buy / Sell
        RectTransform tabs = RuntimeUI.CreateRect(panel, "Tabs", Vector2.zero, Vector2.one);
        RuntimeUI.AddHorizontalLayout(tabs, 12f, 0f);
        RuntimeUI.AddLayoutElement(tabs.gameObject, 56f);
        buyTab = RuntimeUI.CreateButton(tabs, "Buy", () => SetMode(false), 56f, 28f);
        sellTab = RuntimeUI.CreateButton(tabs, "Sell", () => SetMode(true), 56f, 28f);

        listContent = CreateScrollList(panel);

        messageText = RuntimeUI.CreateText(panel, "", 24, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.5f), 36f);
        RuntimeUI.CreateButton(panel, "Close", Close, 56f);

        root.SetActive(false);
    }

    // รายการแบบเลื่อนได้: Viewport (ตัดขอบ) + Content (เรียงแนวตั้ง สูงตามจำนวนของ)
    private RectTransform CreateScrollList(Transform parent)
    {
        RectTransform viewport = RuntimeUI.CreateRect(parent, "ListViewport", Vector2.zero, Vector2.one);
        RuntimeUI.AddLayoutElement(viewport.gameObject, -1f, 1f);
        viewport.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.15f); // ต้องมี Image ไว้รับการลาก/ลูกกลิ้ง
        viewport.gameObject.AddComponent<RectMask2D>();

        RectTransform content = RuntimeUI.CreateRect(viewport, "Content", new Vector2(0f, 1f), new Vector2(1f, 1f));
        content.pivot = new Vector2(0.5f, 1f);
        content.sizeDelta = Vector2.zero;
        VerticalLayoutGroup layout = RuntimeUI.AddVerticalLayout(content, 10f, 8f);
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;
        return content;
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Open(string shopName, List<ShopEntry> shopEntries, Player buyer)
    {
        Open(shopName, shopEntries, buyer, 0.5f);
    }

    public void Open(string shopName, List<ShopEntry> shopEntries, Player buyer, float shopSellRatio)
    {
        if (isOpen || buyer == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsModalOpen) return;

        entries = shopEntries;
        player = buyer;
        sellRatio = Mathf.Max(0f, shopSellRatio);
        titleText.text = shopName;
        messageText.text = "";
        sellMode = false;

        isOpen = true;
        root.SetActive(true);
        GameManager.Instance?.OpenModal();
        Refresh();
    }

    public void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        root.SetActive(false);
        GameManager.Instance?.CloseModal();
    }

    private void SetMode(bool sell)
    {
        if (sellMode == sell) return;
        sellMode = sell;
        messageText.text = "";
        scroll.verticalNormalizedPosition = 1f;
        Refresh();
    }

    public int SellPrice(ItemSO item)
    {
        return item == null ? 0 : Mathf.FloorToInt(item.value * sellRatio);
    }

    private void Refresh()
    {
        int gold = GameManager.Instance != null ? GameManager.Instance.Gold : 0;
        goldText.text = $"Gold: <color=#FFD54A>{gold}</color>";

        RuntimeUI.SetButtonBaseColor(buyTab, sellMode ? RuntimeUI.ButtonNormal : TabActive);
        RuntimeUI.SetButtonBaseColor(sellTab, sellMode ? TabActive : RuntimeUI.ButtonNormal);

        RuntimeUI.ClearChildren(listContent);
        if (sellMode) BuildSellList();
        else BuildBuyList(gold);
    }

    private void BuildBuyList(int gold)
    {
        if (entries == null) return;

        foreach (ShopEntry entry in entries)
        {
            if (entry == null || entry.item == null) continue;

            ShopEntry captured = entry;
            int price = entry.Price;
            string description = string.IsNullOrEmpty(entry.item.description) ? "" : entry.item.description.Replace("\n", " ");
            if (entry.item is ArmorSO armor) description = $"<color=#9CF>[{armor.slot}] {armor.StatsText("  ")}</color>";
            string label = $"{entry.item.itemName}    <color=#FFD54A>{price} G</color>\n<size=60%>{description}</size>";

            Button button = RuntimeUI.CreateItemButton(listContent, label, entry.item.icon, () => Buy(captured), 84f, 28f);
            button.interactable = gold >= price && player.Inventory.CanAdd(entry.item);
        }
    }

    private void BuildSellList()
    {
        Inventory inventory = player.Inventory;
        if (inventory.Slots.Count == 0)
        {
            RuntimeUI.CreateText(listContent, "<color=#9AA>Your inventory is empty</color>", 26, TextAlignmentOptions.Center, null, 60f);
            return;
        }

        // คัดลอกก่อน เพราะขายแล้วรายการในกระเป๋าเปลี่ยน
        List<InventorySlot> slots = new List<InventorySlot>(inventory.Slots);
        foreach (InventorySlot slot in slots)
        {
            if (slot.item == null) continue;

            ItemSO captured = slot.item;
            int price = SellPrice(slot.item);
            string countText = slot.count > 1 ? $" x{slot.count}" : "";
            string label = $"{slot.item.itemName}{countText}    <color=#FFD54A>+{price} G</color>\n<size=60%>Click to sell 1</size>";

            RuntimeUI.CreateItemButton(listContent, label, slot.item.icon, () => Sell(captured), 72f, 26f);
        }
    }

    private void Buy(ShopEntry entry)
    {
        if (player == null || GameManager.Instance == null) return;

        if (!player.Inventory.CanAdd(entry.item))
        {
            messageText.text = "Inventory full";
            return;
        }
        if (!GameManager.Instance.TrySpendGold(entry.Price))
        {
            messageText.text = "Not enough gold";
            return;
        }

        player.Inventory.Add(entry.item, 1, true);
        AudioManager.Play(Sfx.Buy);
        messageText.text = $"Bought {entry.item.itemName}";
        Refresh();
    }

    private void Sell(ItemSO item)
    {
        if (player == null || item == null) return;
        if (!player.Inventory.Remove(item, 1)) return;

        int price = SellPrice(item);
        GameManager.Instance?.AddGold(price);
        AudioManager.Play(Sfx.Buy);
        messageText.text = $"Sold {item.itemName} for {price} G";
        Refresh();
    }
}
