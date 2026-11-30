using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ป้าย "[E] ..." ลอยเหนือสิ่งที่ผู้เล่นกด Interact ได้ในตอนนี้
// Player เพิ่มสคริปต์นี้ให้เองอัตโนมัติ ไม่ต้องตั้งค่าอะไร
// โชว์เฉพาะของที่ทำ IInteractPrompt (เช่น CheckPoint) และใช้วิธีหาเป้าเดียวกับปุ่ม E จริง ป้ายขึ้น = กดได้แน่นอน
public class InteractPromptUI : MonoBehaviour
{
    [SerializeField] private float heightAboveTarget = 0.4f; // เหนือขอบบนของ collider (เมตร)
    [SerializeField] private Vector2 boxSize = new Vector2(380f, 54f);
    [SerializeField] private float fontSize = 26f;

    private Player player;
    private RectTransform box;
    private TextMeshProUGUI label;
    private CanvasGroup group;

    private void Start()
    {
        player = GetComponent<Player>();
        if (player == null) player = FindFirstObjectByType<Player>();
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("InteractPromptCanvas", 4); // ต่ำกว่าหน้าต่างและเมนู
        canvas.transform.SetParent(transform, false);

        box = RuntimeUI.CreateRect(canvas.transform, "Prompt", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        box.pivot = new Vector2(0.5f, 0f);
        box.sizeDelta = boxSize;
        box.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);
        group = box.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        label = RuntimeUI.CreateFilledText(box, "", fontSize, TextAlignmentOptions.Center, Color.white);
        box.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (box == null) return;

        string text = null;
        Vector3 worldPoint = Vector3.zero;

        // เกมหยุด (เปิดหน้าต่าง/เมนู) หรือผู้เล่นตาย → ไม่โชว์
        if (player != null && !player.IsDead && Time.timeScale > 0f)
        {
            IInteractable target = player.FindInteractable(out Collider hitCollider);
            if (target is IInteractPrompt prompt && hitCollider != null)
            {
                text = prompt.InteractPrompt;
                Bounds b = hitCollider.bounds;
                worldPoint = new Vector3(b.center.x, b.max.y + heightAboveTarget, b.center.z);
            }
        }

        Camera cam = Camera.main;
        bool show = !string.IsNullOrEmpty(text) && cam != null;
        Vector3 screen = Vector3.zero;
        if (show)
        {
            screen = cam.WorldToScreenPoint(worldPoint);
            show = screen.z > 0f; // อยู่หลังกล้อง → ไม่โชว์
        }

        if (box.gameObject.activeSelf != show) box.gameObject.SetActive(show);
        if (!show) return;

        if (label.text != text) label.text = text;
        box.position = screen;
        group.alpha = 0.85f + Mathf.Sin(Time.unscaledTime * 4f) * 0.15f; // กะพริบเบาๆ ให้สังเกตง่าย
    }
}
