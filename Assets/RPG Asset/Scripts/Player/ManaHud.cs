using TMPro;
using UnityEngine;
using UnityEngine.UI;

// แถบ Mana บนจอ (สีฟ้า เหนือแถบ stamina) Player เพิ่มให้เองอัตโนมัติ
// อยากใช้แถบที่ทำเอง: ลาก Image (Image Type = Filled) ใส่ Fill Image และ TMP_Text ใส่ Value Text
public class ManaHud : MonoBehaviour
{
    [Header("ใช้ UI ของคุณเอง (ไม่ใส่ = สร้างแถบให้เอง)")]
    [SerializeField] private Image fillImage;
    [SerializeField] private TMP_Text valueText;

    [Header("แถบที่สร้างให้เอง")]
    [SerializeField] private Vector2 anchoredPosition = new Vector2(0f, 96f); // นับจากกลางล่างของจอ
    [SerializeField] private Vector2 size = new Vector2(420f, 16f);

    private Player player;
    private RectTransform fillRect;
    private Image autoFill;
    private TMP_Text autoText;

    private void Start()
    {
        player = GetComponent<Player>();
        if (player == null) player = FindFirstObjectByType<Player>();
        if (fillImage == null) BuildBar();
    }

    private void BuildBar()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("ManaHudCanvas", 5);
        canvas.transform.SetParent(transform, false);

        RectTransform bar = RuntimeUI.CreateRect(canvas.transform, "ManaBar", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
        bar.pivot = new Vector2(0.5f, 0f);
        bar.sizeDelta = size;
        bar.anchoredPosition = anchoredPosition;
        bar.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

        fillRect = RuntimeUI.CreateRect(bar, "Fill", Vector2.zero, Vector2.one);
        fillRect.offsetMin = new Vector2(3f, 3f);
        fillRect.offsetMax = new Vector2(-3f, -3f);
        autoFill = fillRect.gameObject.AddComponent<Image>();
        autoFill.color = new Color(0.25f, 0.55f, 1f);

        RectTransform textArea = RuntimeUI.CreateRect(bar, "Text", Vector2.zero, Vector2.one);
        autoText = RuntimeUI.CreateFilledText(textArea, "", 14, TextAlignmentOptions.Center, Color.white);
    }

    private void LateUpdate()
    {
        if (player == null) return;

        float max = Mathf.Max(1f, player.MaxMana);
        float ratio = Mathf.Clamp01(player.Mana / max);
        string text = "MP " + Mathf.FloorToInt(player.Mana) + " / " + Mathf.CeilToInt(max);
        bool denied = Time.time - player.LastManaDeniedTime < 0.3f;

        if (valueText != null) valueText.text = text;
        if (fillImage != null)
        {
            fillImage.fillAmount = ratio;
            return;
        }
        if (fillRect == null) return;

        fillRect.anchorMax = new Vector2(ratio, 1f);
        autoFill.color = denied ? new Color(1f, 0.25f, 0.25f) : new Color(0.25f, 0.55f, 1f);
        if (autoText != null) autoText.text = text;
    }
}
