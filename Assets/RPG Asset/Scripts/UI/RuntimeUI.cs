using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// เครื่องมือสร้าง UI ด้วยโค้ด (Canvas/Panel/Text/Button) ใช้กับ ร้านค้า, กระเป๋า, บทสนทนา, เมนู
// จะได้ไม่ต้องสร้าง Prefab/Hierarchy ใน Editor เอง
// หมายเหตุ: ถ้าจะใช้ภาษาไทยใน UI ให้ตั้ง Default Font Asset ใน TMP Settings เป็นฟอนต์ที่รองรับไทย
public static class RuntimeUI
{
    public static readonly Color PanelColor = new Color(0.09f, 0.11f, 0.16f, 0.96f);
    public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.55f);
    public static readonly Color Gold = new Color(1f, 0.84f, 0.3f);
    public static readonly Color ButtonNormal = new Color(0.22f, 0.27f, 0.38f);

    public static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();
        return canvas;
    }

    public static RectTransform CreateRect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static RectTransform CreateFullScreenPanel(Transform parent, string name, Color color)
    {
        RectTransform rt = CreateRect(parent, name, Vector2.zero, Vector2.one);
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    // แผงกลางจอ ขนาดคงที่
    public static RectTransform CreatePanel(Transform parent, string name, Vector2 size, Color color)
    {
        RectTransform rt = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    public static VerticalLayoutGroup AddVerticalLayout(RectTransform rt, float spacing, float padding)
    {
        VerticalLayoutGroup v = rt.gameObject.AddComponent<VerticalLayoutGroup>();
        v.spacing = spacing;
        v.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
        v.childAlignment = TextAnchor.UpperCenter;
        v.childControlWidth = true;
        v.childControlHeight = true;
        v.childForceExpandWidth = true;
        v.childForceExpandHeight = false;
        return v;
    }

    public static HorizontalLayoutGroup AddHorizontalLayout(RectTransform rt, float spacing, float padding)
    {
        HorizontalLayoutGroup h = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.spacing = spacing;
        h.padding = new RectOffset((int)padding, (int)padding, (int)padding, (int)padding);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = true;
        h.childForceExpandHeight = true;
        return h;
    }

    public static GridLayoutGroup AddGridLayout(RectTransform rt, Vector2 cellSize, float spacing, int columns)
    {
        GridLayoutGroup grid = rt.gameObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = cellSize;
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = columns;
        grid.childAlignment = TextAnchor.UpperLeft;
        return grid;
    }

    public static LayoutElement AddLayoutElement(GameObject go, float preferredHeight = -1f, float flexibleHeight = -1f)
    {
        LayoutElement le = go.GetComponent<LayoutElement>();
        if (le == null) le = go.AddComponent<LayoutElement>();
        if (preferredHeight > 0f) le.preferredHeight = preferredHeight;
        if (flexibleHeight >= 0f) le.flexibleHeight = flexibleHeight;
        return le;
    }

    public static TextMeshProUGUI CreateText(Transform parent, string text, float fontSize,
        TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null, float preferredHeight = -1f)
    {
        GameObject go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color ?? Color.white;
        tmp.raycastTarget = false;

        if (preferredHeight > 0f) AddLayoutElement(go, preferredHeight);
        return tmp;
    }

    // ข้อความที่ยืดเต็มพื้นที่ของ rect แม่
    public static TextMeshProUGUI CreateFilledText(RectTransform area, string text, float fontSize,
        TextAlignmentOptions align = TextAlignmentOptions.Left, Color? color = null)
    {
        TextMeshProUGUI tmp = CreateText(area, text, fontSize, align, color);
        Stretch(tmp.rectTransform);
        return tmp;
    }

    public static Button CreateButton(Transform parent, string label, UnityAction onClick, float height = 56f, float fontSize = 26f)
    {
        GameObject go = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        go.transform.SetParent(parent, false);

        Image image = go.GetComponent<Image>();
        image.color = Color.white;

        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        SetButtonBaseColor(button, ButtonNormal);

        go.GetComponent<LayoutElement>().preferredHeight = height;

        TextMeshProUGUI text = CreateText(go.transform, label, fontSize, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(8f, 4f);
        text.rectTransform.offsetMax = new Vector2(-8f, -4f);

        button.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick));
        if (onClick != null) button.onClick.AddListener(onClick);
        return button;
    }

    public static void SetButtonBaseColor(Button button, Color normal)
    {
        ColorBlock colors = button.colors;
        colors.normalColor = normal;
        colors.highlightedColor = Color.Lerp(normal, Color.white, 0.25f);
        colors.pressedColor = Color.Lerp(normal, Color.black, 0.3f);
        colors.selectedColor = normal;
        colors.disabledColor = new Color(0.25f, 0.25f, 0.3f, 0.5f);
        button.colors = colors;
    }

    public static void SetButtonLabel(Button button, string label)
    {
        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        if (text != null) text.text = label;
    }

    public static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Transform child = parent.GetChild(i);
            child.gameObject.SetActive(false); // ปิดก่อน เพื่อให้ Layout ไม่นับตัวที่รอถูกทำลาย
            Object.Destroy(child.gameObject);
        }
    }
}
