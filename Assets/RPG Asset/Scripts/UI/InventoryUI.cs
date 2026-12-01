using TMPro;
using UnityEngine;
using UnityEngine.UI;

// หน้าต่างกระเป๋า: กด I เปิด/ปิด (Esc ปิด) เลือกไอเทมทางซ้าย แล้วกด Use/Equip ทางขวา
// ปุ่ม Drop = ทิ้ง 1 ชิ้น, Drop All = ทิ้งทั้งกอง (กดซ้ำเพื่อยืนยัน) ของที่ทิ้งตกพื้นเก็บคืนได้
// GameManager สร้างให้เองอัตโนมัติ ไม่ต้องวางในซีน
// หน้าตา/ขนาดช่อง/ไอคอนไอเทม จัดการผ่าน UISkin (ไอคอนมาจากช่อง Icon ของ ItemSO)
public class InventoryUI : MonoBehaviour
{
    [SerializeField] private KeyCode toggleKey = KeyCode.I;

    private GameObject root;
    private RectTransform gridArea;
    private Image detailIcon;
    private TMP_Text detailText;
    private TMP_Text statsText;
    private Button unequipWeaponButton;
    private Button unequipOffHandButton;
    private readonly System.Collections.Generic.Dictionary<ArmorSlot, Button> armorButtons = new System.Collections.Generic.Dictionary<ArmorSlot, Button>();
    private Button actionButton;
    private Button dropButton;
    private Button dropAllButton;
    private bool confirmDropAll;

    private Player player;
    private ItemSO selected;
    private bool isOpen;

    private void Awake()
    {
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("InventoryCanvas", 50);
        canvas.transform.SetParent(transform, false);

        root = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Dim", RuntimeUI.DimColor).gameObject;
        RectTransform panel = RuntimeUI.CreateWindow(root.transform, "Panel", UISkin.InventoryWindowSize);

        RectTransform titleArea = RuntimeUI.CreateRect(panel, "Title", new Vector2(0.02f, 0.9f), new Vector2(0.7f, 0.99f));
        RuntimeUI.CreateFilledText(titleArea, "Inventory", 44, TextAlignmentOptions.Left, RuntimeUI.Gold);

        RectTransform closeArea = RuntimeUI.CreateRect(panel, "CloseArea", new Vector2(0.84f, 0.91f), new Vector2(0.98f, 0.99f));
        Button close = RuntimeUI.CreateButton(closeArea, "Close", Close, 40f, 24f);
        RuntimeUI.Stretch(close.GetComponent<RectTransform>());

        gridArea = RuntimeUI.CreateRect(panel, "Grid", new Vector2(0.02f, 0.33f), new Vector2(0.62f, 0.88f));
        RuntimeUI.AddGridLayout(gridArea, UISkin.InventoryCellSize, 10f, UISkin.InventoryColumns);

        RectTransform detail = RuntimeUI.CreateRect(panel, "Detail", new Vector2(0.64f, 0.2f), new Vector2(0.98f, 0.88f));
        RuntimeUI.StyleInnerPanel(detail.gameObject.AddComponent<Image>());
        RuntimeUI.AddVerticalLayout(detail, 12f, 14f);
        detailIcon = RuntimeUI.CreateIcon(detail, 96f);
        detailText = RuntimeUI.CreateText(detail, "", 24);
        RuntimeUI.AddLayoutElement(detailText.gameObject, -1f, 1f);
        actionButton = RuntimeUI.CreateButton(detail, "Use", OnActionClicked, 56f);

        RectTransform dropRow = RuntimeUI.CreateRect(detail, "DropRow", Vector2.zero, Vector2.one);
        RuntimeUI.AddHorizontalLayout(dropRow, 10f, 0f);
        RuntimeUI.AddLayoutElement(dropRow.gameObject, 48f);
        dropButton = RuntimeUI.CreateButton(dropRow, "Drop", OnDropClicked, 48f, 22f);
        dropAllButton = RuntimeUI.CreateButton(dropRow, "Drop All", OnDropAllClicked, 48f, 22f);

        // ช่องเกราะ หัว / ตัว / เท้า (คลิกช่องที่ใส่อยู่ = ถอด)
        RectTransform armorRow = RuntimeUI.CreateRect(panel, "ArmorSlots", new Vector2(0.02f, 0.21f), new Vector2(0.62f, 0.315f));
        RuntimeUI.AddHorizontalLayout(armorRow, 10f, 0f);
        foreach (ArmorSlot slot in System.Enum.GetValues(typeof(ArmorSlot)))
        {
            ArmorSlot captured = slot;
            armorButtons[slot] = RuntimeUI.CreateItemButton(armorRow, "", null, () => OnArmorSlotClicked(captured), 60f, 18f, true, false);
        }

        RectTransform statsArea = RuntimeUI.CreateRect(panel, "Stats", new Vector2(0.02f, 0.02f), new Vector2(0.7f, 0.19f));
        statsText = RuntimeUI.CreateFilledText(statsArea, "", 21, TextAlignmentOptions.Left);
        statsText.enableAutoSizing = true;
        statsText.fontSizeMin = 14f;
        statsText.fontSizeMax = 21f;

        // ปุ่มถอดอุปกรณ์ (ขวาล่าง)
        RectTransform unequipArea = RuntimeUI.CreateRect(panel, "Unequip", new Vector2(0.72f, 0.03f), new Vector2(0.98f, 0.17f));
        RuntimeUI.AddVerticalLayout(unequipArea, 6f, 0f);
        unequipWeaponButton = RuntimeUI.CreateButton(unequipArea, "Unequip Weapon", OnUnequipWeapon, 40f, 20f);
        unequipOffHandButton = RuntimeUI.CreateButton(unequipArea, "Unequip Off-hand", OnUnequipOffHand, 40f, 20f);

        root.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            if (isOpen) Close();
            else TryOpen();
        }
        else if (isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
        }
    }

    private void TryOpen()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsModalOpen || gm.IsGameEnded)) return;

        if (player == null) player = FindFirstObjectByType<Player>();
        if (player == null || player.IsDead) return;

        isOpen = true;
        root.SetActive(true);
        gm?.OpenModal();
        player.Inventory.Changed += Refresh;
        Refresh();
    }

    private void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        root.SetActive(false);
        if (player != null) player.Inventory.Changed -= Refresh;
        GameManager.Instance?.CloseModal();
    }

    private void OnDestroy()
    {
        if (player != null && isOpen) player.Inventory.Changed -= Refresh;
    }

    private void OnActionClicked()
    {
        if (player == null || selected == null) return;
        player.Inventory.Use(selected);
        Refresh(); // รีเฟรชซ้ำหลังใช้ เพราะผลของไอเทม (เช่น HP) เกิดหลังกระเป๋าเปลี่ยน
    }

    private void OnUnequipWeapon()
    {
        if (player == null) return;
        player.UnequipMainHand();
        Refresh();
    }

    private void OnUnequipOffHand()
    {
        if (player == null) return;
        player.UnequipOffHand();
        Refresh();
    }

    private void OnArmorSlotClicked(ArmorSlot slot)
    {
        if (player == null) return;
        player.UnequipArmor(slot);
        Refresh();
    }

    private void OnDropClicked()
    {
        if (player == null || selected == null) return;
        confirmDropAll = false;
        player.Inventory.Drop(selected, 1);
        Refresh();
    }

    private void OnDropAllClicked()
    {
        if (player == null || selected == null) return;

        if (!confirmDropAll)
        {
            confirmDropAll = true;
            RuntimeUI.SetButtonLabel(dropAllButton, "Sure?");
            return;
        }

        confirmDropAll = false;
        player.Inventory.Drop(selected, player.Inventory.Count(selected));
        Refresh();
    }

    private void Select(ItemSO item)
    {
        if (selected != item) confirmDropAll = false;
        selected = item;
        Refresh();
    }

    private void Refresh()
    {
        if (player == null) return;

        Inventory inventory = player.Inventory;
        if (selected != null && inventory.Count(selected) <= 0) selected = null;

        // ช่องไอเทม
        RuntimeUI.ClearChildren(gridArea);
        for (int i = 0; i < inventory.Capacity; i++)
        {
            if (i < inventory.Slots.Count)
            {
                InventorySlot slot = inventory.Slots[i];
                ItemSO captured = slot.item;
                string label = slot.count > 1 ? $"{slot.item.itemName} x{slot.count}" : slot.item.itemName;

                RuntimeUI.CreateItemButton(gridArea, label, captured.icon,
                    () => Select(captured),
                    UISkin.InventoryCellSize.y, 20f, true, captured == selected);
            }
            else
            {
                Button empty = RuntimeUI.CreateItemButton(gridArea, "", null, null,
                    UISkin.InventoryCellSize.y, 20f, true, false);
                empty.interactable = false;
            }
        }

        // รายละเอียด
        if (selected == null)
        {
            detailIcon.gameObject.SetActive(false);
            detailText.text = "<color=#9AA>Select an item</color>";
            actionButton.interactable = false;
            RuntimeUI.SetButtonLabel(actionButton, "Use");
            dropButton.interactable = false;
            dropAllButton.interactable = false;
            RuntimeUI.SetButtonLabel(dropAllButton, "Drop All");
            confirmDropAll = false;
        }
        else
        {
            detailIcon.gameObject.SetActive(selected.icon != null);
            detailIcon.sprite = selected.icon;

            string extra = "";
            EquipmentSO equipment = selected as EquipmentSO;
            PotionSO potion = selected as PotionSO;
            ArmorSO armorItem = selected as ArmorSO;
            if (armorItem != null)
            {
                extra = $"\n\n<color=#FFD54A>Armor - {armorItem.slot}</color>\n<color=#9CF>{armorItem.StatsText("\n")}</color>";
                ArmorSO current = player.GetArmor(armorItem.slot);
                if (current != null) extra += $"\n<color=#9AA>Replaces: {current.itemName}</color>";
            }
            else if (equipment != null)
            {
                extra = $"\n\n<color=#FFD54A>{equipment.slot}   +{equipment.bonusAttack} ATK   +{equipment.bonusDefense} DEF</color>";
                if (equipment.slot == EquipSlot.Weapon)
                {
                    // ประเภทอาวุธ + สกิล Q / R ที่จะได้
                    extra += $"\n<color=#9CF>{equipment.weaponType}{(equipment.dualWield ? "  (Dual Wield)" : "")}</color>";
                    if (equipment.dualWield)
                        extra += $"\n<color=#FC8>Equip 2 to dual wield: +{Mathf.RoundToInt(equipment.dualWieldAttackSpeedBonus * 100f)}% ATK SPD, heal {equipment.dualWieldLifeStealPercent}% HP per hit</color>";
                    SkillSO[] skills = DefaultSkills.For(equipment);
                    for (int si = 0; si < skills.Length && si < Player.SkillSlotCount; si++)
                    {
                        if (skills[si] != null) extra += $"\n<color=#BBB>[{Player.SkillKeyLabel(si)}] {skills[si].skillName} ({skills[si].manaCost} MP)</color>";
                    }
                }
            }
            else if (potion != null)
            {
                extra = $"\n\n<color=#7CFC7C>Restores {potion.healPercent}% HP ({potion.GetHealAmount(player)})</color>";
            }

            detailText.text = $"<size=34><b>{selected.itemName}</b></size>\n\n{selected.description}{extra}\n\n<color=#9AA>Value: {selected.value} G</color>";
            RuntimeUI.SetButtonLabel(actionButton, equipment != null || armorItem != null ? "Equip" : "Use");
            actionButton.interactable = selected.CanUse(player);

            int owned = inventory.Count(selected);
            dropButton.interactable = true;
            dropAllButton.interactable = owned > 1;
            if (owned <= 1) confirmDropAll = false;
            RuntimeUI.SetButtonLabel(dropAllButton, confirmDropAll ? "Sure?" : "Drop All");
        }

        // สเตตัสผู้เล่น
        GameManager gm = GameManager.Instance;
        string weapon = player.EquippedWeapon != null ? player.EquippedWeapon.itemName : "-";
        string shield = player.EquippedShield != null ? player.EquippedShield.itemName : "-"; // ช่องมือซ้าย: โล่ หรืออาวุธคู่
        string levelText = gm != null ? $"Lv {gm.Level}    " : "";
        string goldText = gm != null ? $"    Gold {gm.Gold}" : "";
        unequipWeaponButton.interactable = player.EquippedWeapon != null;
        unequipOffHandButton.interactable = player.EquippedShield != null;

        // ช่องเกราะ
        foreach (var pair in armorButtons)
        {
            ArmorSO worn = player.GetArmor(pair.Key);
            string label = worn != null
                ? $"<size=75%><color=#9AA>{pair.Key}</color></size>\n{worn.itemName}"
                : $"<size=75%><color=#9AA>{pair.Key}</color></size>\n<color=#666>empty</color>";
            RuntimeUI.SetButtonLabel(pair.Value, label);
            pair.Value.interactable = worn != null;
        }

        string bonusText = "";
        int atkSpd = Mathf.RoundToInt((player.AttackSpeedMultiplier - 1f) * 100f);
        int cdr = Mathf.RoundToInt(player.CooldownReduction * 100f);
        if (atkSpd != 0 || cdr != 0 || player.ArmorManaRegenBonus > 0f)
        {
            bonusText = $"\n<color=#9CF>ATK SPD +{atkSpd}%    Cooldown -{cdr}%    MP Regen {player.ManaRegenPerSecond:0.#}/s</color>";
        }

        statsText.text = $"{levelText}HP {player.Hp}/{player.MaxHp}    ATK {player.AttackPoints}    DEF {player.DefensePoints}{goldText}\n" +
                         $"Weapon: {weapon}    Off-hand: {shield}{(player.IsDualWielding ? "  <color=#FC8>(Dual Wield)</color>" : "")}" +
                         bonusText;
    }
}