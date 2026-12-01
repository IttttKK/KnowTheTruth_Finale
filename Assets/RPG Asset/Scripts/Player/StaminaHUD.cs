using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แถบ stamina บนหน้าจอ Player จะเพิ่มสคริปต์นี้ให้เองอัตโนมัติ ไม่ต้องตั้งค่าอะไร
// สองวิธีใช้:
//  1) ไม่ต้องทำอะไร  → สร้างแถบเรียบๆ กลางล่างจอด้วยโค้ด (ปรับตำแหน่ง/ขนาดได้ที่ช่องด้านล่าง ถ้าเพิ่มสคริปต์นี้เองบน GameObject ใดก็ได้)
//  2) ทำแถบเองใน Canvas (เหมือนแถบเลือดของ UIManager) → ลาก Image ที่ตั้ง Image Type = Filled ใส่ Fill Image
//     และ TMP_Text (ไม่บังคับ) ใส่ Value Text สคริปต์จะไม่สร้างแถบเองซ้ำ
// แถบเปลี่ยนสีตามปริมาณที่เหลือ และกะพริบแดงสั้นๆ ตอนกดกลิ้งแต่ stamina ไม่พอ (เฉพาะแถบที่สร้างเอง)
// ตอน stamina เต็ม แถบจะค่อยๆ จางหายไป (Hide When Full) และโผล่กลับมาทันทีเมื่อใช้ stamina หรือกดกลิ้งไม่ผ่าน
public class StaminaHud : MonoBehaviour
{
    [Header("ใช้ UI ของคุณเอง (ไม่ใส่ = สร้างแถบให้เอง)")]
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text valueText;
    [Tooltip("ก้อน UI ที่จะซ่อนตอน stamina เต็ม (เช่น พื้นหลังแถบ) ไม่ใส่ = ใช้ parent ของ Fill Image")]
    [SerializeField] private GameObject customRoot;

    [Header("ซ่อนตอนเต็ม")]
    [SerializeField] private bool hideWhenFull = true;
    [Tooltip("เต็มแล้วรอกี่วินาทีก่อนเริ่มจาง")]
    [SerializeField] private float hideDelay = 0.6f;
    [Tooltip("ความเร็วจาง/โผล่ (ต่อวินาที)")]
    [SerializeField] private float fadeSpeed = 4f;

    [Header("แถบที่สร้างให้เอง")]
    [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, 70f); // นับจากกลางล่างของจอ
    [SerializeField] private Vector2 size = new Vector2(420f, 18f);

    private Player player;
    private GameObject barRoot;
    private RectTransform fillRect;
    private Image autoFill;
    private Color customColor;
    private bool customColorSaved;
    private CanvasGroup group;
    private float fullSinceTime = -10f;

    private void Start()
    {
        player = GetComponent<Player>();
        if (player == null) player = FindFirstObjectByType<Player>();

        if (fillImage == null) BuildBar();
        SetupFade();
    }

    // ใช้ CanvasGroup ปรับความโปร่งใส แทนการปิด GameObject (สคริปต์ยังทำงานต่อได้ และจางได้นุ่มๆ)
    private void SetupFade()
    {
        GameObject root = barRoot;
        if (root == null) root = customRoot;
        if (root == null && fillImage != null)
        {
            root = fillImage.transform.parent != null ? fillImage.transform.parent.gameObject : fillImage.gameObject;
        }
        if (root == null) return;

        group = root.GetComponent<CanvasGroup>();
        if (group == null) group = root.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // เริ่มเกมด้วย stamina เต็ม → ซ่อนไว้ก่อนเลย
        if (hideWhenFull) group.alpha = 0f;
    }

    private void UpdateFade(float ratio)
    {
        if (group == null) return;
        if (!hideWhenFull)
        {
            group.alpha = 1f;
            return;
        }

        bool full = ratio >= 0.999f;
        bool denied = Time.time - player.LastStaminaDeniedTime < 0.6f;

        if (!full || denied) fullSinceTime = -10f;
        else if (fullSinceTime < 0f) fullSinceTime = Time.time;

        bool show = !full || denied || Time.time - fullSinceTime < hideDelay;
        if (show) group.alpha = 1f; // โผล่ทันทีเมื่อใช้ stamina
        else group.alpha = Mathf.MoveTowards(group.alpha, 0f, fadeSpeed * Time.unscaledDeltaTime);
    }

    private void BuildBar()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("StaminaHudCanvas", 5); // ต่ำกว่าหน้าต่างและเมนูทั้งหมด
        canvas.transform.SetParent(transform, false);

        RectTransform bar = RuntimeUI.CreateRect(canvas.transform, "StaminaBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = size;
        bar.anchoredPosition = anchoredPosition;
        bar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);
        barRoot = bar.gameObject;

        fillRect = RuntimeUI.CreateRect(bar, "Fill", Vector2.zero, Vector2.one);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        autoFill = fillRect.gameObject.AddComponent<Image>();
        autoFill.color = new Color(0.3f, 0.9f, 0.4f);
    }

    private void LateUpdate()
    {
        if (player == null) return;

        float max = Mathf.Max(1f, player.MaxStamina);
        float ratio = Mathf.Clamp01(player.Stamina / max);

        UpdateFade(ratio);

        if (valueText != null)
        {
            valueText.text = Mathf.CeilToInt(player.Stamina) + " / " + Mathf.CeilToInt(max);
        }

        if (fillImage != null)
        {
            fillImage.fillAmount = ratio;
            // แถบที่ทำเอง: หมดแรง = มืดลง (ใช้สีเดิมที่ตั้งไว้ใน Editor เป็นฐาน)
            if (!customColorSaved) { customColor = fillImage.color; customColorSaved = true; }
            fillImage.color = player.IsExhausted ? customColor * new Color(0.55f, 0.55f, 0.55f, 1f) : customColor;
            return;
        }
        if (fillRect == null) return;

        // แถบที่สร้างเอง: ลดขนาดตามสัดส่วน และเปลี่ยนสีเขียว → ส้ม ตามที่เหลือ
        fillRect.anchorMax = new Vector2(ratio, 1f);
        bool denied = Time.time - player.LastStaminaDeniedTime < 0.3f;
        if (denied) autoFill.color = new Color(1f, 0.2f, 0.2f);
        else if (player.IsExhausted) autoFill.color = new Color(0.55f, 0.55f, 0.6f); // หมดแรง: แถบสีเทาจนกว่าจะเต็ม
        else autoFill.color = Color.Lerp(new Color(1f, 0.6f, 0.15f), new Color(0.3f, 0.9f, 0.4f), ratio);
    }
}