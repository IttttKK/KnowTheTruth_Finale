using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ช่องสกิล Q / R กลางล่างจอ: แสดงชื่อ/ไอคอนสกิลของอาวุธที่ถืออยู่, Mana ที่ใช้, คูลดาวน์ (วงมืดหมุน + วินาที)
// Mana ไม่พอ = ช่องเป็นสีฟ้าหม่น  Player เพิ่มสคริปต์นี้ให้เองอัตโนมัติ
public class SkillBarUI : MonoBehaviour
{
    [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, 122f);
    [SerializeField] private float slotSize = 76f;
    [SerializeField] private float spacing = 14f;

    private class Slot
    {
        public Image background;
        public Image icon;
        public TMP_Text nameText;
        public TMP_Text keyText;
        public TMP_Text costText;
        public Image cooldownOverlay;
        public TMP_Text cooldownText;
    }

    private Player player;
    private Slot[] slots;
    private TMP_Text buffText;

    private void Start()
    {
        player = GetComponent<Player>();
        if (player == null) player = FindFirstObjectByType<Player>();
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("SkillBarCanvas", 5);
        canvas.transform.SetParent(transform, false);

        // แถวสถานะบัฟ (ถือสองมือ / Blood Rage) เหนือช่องสกิล
        RectTransform buffRect = RuntimeUI.CreateRect(canvas.transform, "BuffStatus", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        buffRect.pivot = new Vector2(0.5f, 0f);
        buffRect.sizeDelta = new Vector2(700f, 30f);
        buffRect.anchoredPosition = anchoredPosition + new Vector2(0f, slotSize + 6f);
        buffText = RuntimeUI.CreateFilledText(buffRect, "", 20, TextAlignmentOptions.Center, new Color(1f, 0.8f, 0.4f));

        int count = Player.SkillSlotCount;
        slots = new Slot[count];
        float totalWidth = count * slotSize + (count - 1) * spacing;

        for (int i = 0; i < count; i++)
        {
            RectTransform rt = RuntimeUI.CreateRect(canvas.transform, "SkillSlot" + i, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            rt.pivot = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(slotSize, slotSize);
            rt.anchoredPosition = anchoredPosition + new Vector2(-totalWidth * 0.5f + i * (slotSize + spacing), 0f);

            Slot slot = new Slot();
            slot.background = rt.gameObject.AddComponent<Image>();
            slot.background.color = new Color(0.08f, 0.1f, 0.15f, 0.85f);

            RectTransform iconRect = RuntimeUI.CreateRect(rt, "Icon", Vector2.zero, Vector2.one);
            iconRect.offsetMin = new Vector2(6f, 6f);
            iconRect.offsetMax = new Vector2(-6f, -6f);
            slot.icon = iconRect.gameObject.AddComponent<Image>();
            slot.icon.preserveAspect = true;
            slot.icon.raycastTarget = false;

            RectTransform nameRect = RuntimeUI.CreateRect(rt, "Name", new Vector2(0f, 0.2f), new Vector2(1f, 0.8f));
            slot.nameText = RuntimeUI.CreateFilledText(nameRect, "", 15, TextAlignmentOptions.Center, Color.white);

            RectTransform keyRect = RuntimeUI.CreateRect(rt, "Key", new Vector2(0f, 0.72f), new Vector2(0.4f, 1f));
            slot.keyText = RuntimeUI.CreateFilledText(keyRect, Player.SkillKeyLabel(i), 18, TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.35f));

            RectTransform costRect = RuntimeUI.CreateRect(rt, "Cost", new Vector2(0f, 0f), new Vector2(1f, 0.26f));
            slot.costText = RuntimeUI.CreateFilledText(costRect, "", 14, TextAlignmentOptions.Center, new Color(0.55f, 0.75f, 1f));

            RectTransform cdRect = RuntimeUI.CreateRect(rt, "Cooldown", Vector2.zero, Vector2.one);
            slot.cooldownOverlay = cdRect.gameObject.AddComponent<Image>();
            slot.cooldownOverlay.sprite = RuntimeSprites.Square;
            slot.cooldownOverlay.color = new Color(0f, 0f, 0f, 0.65f);
            slot.cooldownOverlay.type = Image.Type.Filled;
            slot.cooldownOverlay.fillMethod = Image.FillMethod.Radial360;
            slot.cooldownOverlay.fillOrigin = (int)Image.Origin360.Top;
            slot.cooldownOverlay.fillClockwise = false;
            slot.cooldownOverlay.raycastTarget = false;

            RectTransform cdTextRect = RuntimeUI.CreateRect(rt, "CooldownText", Vector2.zero, Vector2.one);
            slot.cooldownText = RuntimeUI.CreateFilledText(cdTextRect, "", 28, TextAlignmentOptions.Center, Color.white);

            slots[i] = slot;
        }
    }

    private void LateUpdate()
    {
        if (player == null || slots == null) return;
        if (buffText != null) buffText.text = player.BuffStatusText;

        for (int i = 0; i < slots.Length; i++)
        {
            Slot slot = slots[i];
            SkillSO skill = player.GetSkill(i);

            bool hasSkill = skill != null;
            slot.icon.enabled = hasSkill && skill.icon != null;
            if (slot.icon.enabled) slot.icon.sprite = skill.icon;
            slot.nameText.text = hasSkill && skill.icon == null ? skill.skillName : "";
            slot.costText.text = hasSkill && skill.manaCost > 0 ? skill.manaCost + " MP" : "";

            float remaining = hasSkill ? player.GetSkillCooldownRemaining(i) : 0f;
            float total = hasSkill ? Mathf.Max(0.01f, player.GetSkillCooldownDuration(skill)) : 1f;
            slot.cooldownOverlay.fillAmount = remaining > 0f ? remaining / total : 0f;
            slot.cooldownText.text = remaining > 0f ? Mathf.CeilToInt(remaining).ToString() : "";

            bool enoughMana = !hasSkill || player.Mana >= skill.manaCost;
            slot.background.color = !hasSkill ? new Color(0.08f, 0.1f, 0.15f, 0.5f)
                : enoughMana ? new Color(0.08f, 0.1f, 0.15f, 0.85f)
                : new Color(0.1f, 0.15f, 0.35f, 0.85f);
            slot.nameText.color = enoughMana ? Color.white : new Color(0.6f, 0.7f, 0.9f);
        }
    }
}
