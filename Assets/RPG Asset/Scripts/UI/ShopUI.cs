using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าต่างร้านค้า (สร้างด้วยโค้ดเอง ไม่ต้องทำ UI ใน Editor)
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

    private GameObject root;
    private TMP_Text titleText;
    private TMP_Text goldText;
    private TMP_Text messageText;
    private RectTransform listArea;

    private List<ShopEntry> entries;
    private Player player;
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
        RectTransform panel = RuntimeUI.CreatePanel(root.transform, "Panel", new Vector2(780f, 720f), RuntimeUI.PanelColor);
        RuntimeUI.AddVerticalLayout(panel, 12f, 24f);

        titleText = RuntimeUI.CreateText(panel, "Shop", 46, TextAlignmentOptions.Center, RuntimeUI.Gold, 64f);
        goldText = RuntimeUI.CreateText(panel, "", 28, TextAlignmentOptions.Center, null, 40f);

        listArea = RuntimeUI.CreateRect(panel, "List", Vector2.zero, Vector2.one);
        RuntimeUI.AddVerticalLayout(listArea, 10f, 0f);
        RuntimeUI.AddLayoutElement(listArea.gameObject, -1f, 1f);

        messageText = RuntimeUI.CreateText(panel, "", 24, TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.5f), 36f);
        RuntimeUI.CreateButton(panel, "Close", Close, 56f);

        root.SetActive(false);
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    public void Open(string shopName, List<ShopEntry> shopEntries, Player buyer)
    {
        if (isOpen || buyer == null) return;
        if (GameManager.Instance != null && GameManager.Instance.IsModalOpen) return;

        entries = shopEntries;
        player = buyer;
        titleText.text = shopName;
        messageText.text = "";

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

    private void Refresh()
    {
        int gold = GameManager.Instance != null ? GameManager.Instance.Gold : 0;
        goldText.text = $"Gold: <color=#FFD54A>{gold}</color>";

        RuntimeUI.ClearChildren(listArea);
        if (entries == null) return;

        foreach (ShopEntry entry in entries)
        {
            if (entry == null || entry.item == null) continue;

            ShopEntry captured = entry;
            int price = entry.Price;
            string description = string.IsNullOrEmpty(entry.item.description) ? "" : entry.item.description.Replace("\n", " ");
            string label = $"{entry.item.itemName}    <color=#FFD54A>{price} G</color>\n<size=60%>{description}</size>";

            Button button = RuntimeUI.CreateButton(listArea, label, () => Buy(captured), 84f, 28f);
            button.interactable = gold >= price && player.Inventory.CanAdd(entry.item);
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
}
