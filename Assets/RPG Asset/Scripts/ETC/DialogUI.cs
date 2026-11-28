using TMPro;
using UnityEngine;

// หน้าต่างบทสนทนา/ข้อความพร้อมปุ่มเลือก (สร้างเองด้วยโค้ด)
// ใช้งาน: DialogUI.Show("ชื่อ", "ข้อความ", ("Accept", () => ...), ("Later", null));
public class DialogUI : MonoBehaviour
{
    private static DialogUI instance;
    public static DialogUI Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new GameObject("DialogUI").AddComponent<DialogUI>();
            }
            return instance;
        }
    }

    private GameObject root;
    private TMP_Text titleText;
    private TMP_Text bodyText;
    private RectTransform buttonRow;
    private bool isOpen;

    public static void Show(string title, string body, params (string label, System.Action onClick)[] options)
    {
        Instance.Open(title, body, options);
    }

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("DialogCanvas", 70);
        canvas.transform.SetParent(transform, false);

        root = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Dim", RuntimeUI.DimColor).gameObject;
        RectTransform panel = RuntimeUI.CreatePanel(root.transform, "Panel", new Vector2(780f, 440f), RuntimeUI.PanelColor);
        RuntimeUI.AddVerticalLayout(panel, 14f, 26f);

        titleText = RuntimeUI.CreateText(panel, "", 40, TextAlignmentOptions.Left, RuntimeUI.Gold, 56f);
        bodyText = RuntimeUI.CreateText(panel, "", 28, TextAlignmentOptions.TopLeft);
        RuntimeUI.AddLayoutElement(bodyText.gameObject, -1f, 1f);

        buttonRow = RuntimeUI.CreateRect(panel, "Buttons", Vector2.zero, Vector2.one);
        RuntimeUI.AddHorizontalLayout(buttonRow, 16f, 0f);
        RuntimeUI.AddLayoutElement(buttonRow.gameObject, 64f);

        root.SetActive(false);
    }

    private void Open(string title, string body, (string label, System.Action onClick)[] options)
    {
        if (isOpen) return;
        if (GameManager.Instance != null && GameManager.Instance.IsModalOpen) return;

        titleText.text = title;
        bodyText.text = body;

        RuntimeUI.ClearChildren(buttonRow);
        if (options == null || options.Length == 0)
        {
            options = new (string, System.Action)[] { ("OK", null) };
        }
        foreach (var option in options)
        {
            System.Action action = option.onClick;
            RuntimeUI.CreateButton(buttonRow, option.label, () =>
            {
                Close();             // ปิดก่อน เพื่อให้ action เปิดหน้าต่างอื่นต่อได้
                action?.Invoke();
            }, 64f);
        }

        isOpen = true;
        root.SetActive(true);
        GameManager.Instance?.OpenModal();
    }

    private void Close()
    {
        if (!isOpen) return;
        isOpen = false;
        root.SetActive(false);
        GameManager.Instance?.CloseModal();
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}
