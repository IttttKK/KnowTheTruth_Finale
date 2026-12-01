using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// เครื่องมือสร้าง UI ด้วยโค้ด (Canvas/Panel/Text/Button) ใช้กับ ร้านค้า, กระเป๋า, บทสนทนา, เมนู
// หน้าตา (sprite/สี/ฟอนต์) ควบคุมผ่าน UISkin (Assets/Resources/UISkin.asset) ถ้าไม่มีจะใช้หน้าตาเรียบๆ
public static class RuntimeUI
{
    public static Color PanelColor => UISkin.Current != null ? UISkin.Current.windowColor : new Color(0.09f, 0.11f, 0.16f, 0.96f);
    public static Color DimColor => UISkin.Current != null ? UISkin.Current.dimColor : new Color(0f, 0f, 0f, 0.55f);
    public static Color Gold => UISkin.Current != null ? UISkin.Current.accentColor : new Color(1f, 0.84f, 0.3f);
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

    // แผงกลางจอ ขนาดคงที่ สีเรียบ
    public static RectTransform CreatePanel(Transform parent, string name, Vector2 size, Color color)
    {
        RectTransform rt = CreateRect(parent, name, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        rt.gameObject.AddComponent<Image>().color = color;
        return rt;
    }

    // หน้าต่างกลางจอ: ใช้ sprite/สีจาก UISkin ถ้ามี
    public static RectTransform CreateWindow(Transform parent, string name, Vector2 size)
    {
        RectTransform rt = CreatePanel(parent, name, size, PanelColor);
        UISkin skin = UISkin.Current;
        if (skin != null && skin.windowSprite != null)
        {
            Image image = rt.GetComponent<Image>();
            UISkin.ApplySprite(image, skin.windowSprite);
            image.color = skin.windowColor;
        }
        return rt;
    }

    // กรอบย่อยในหน้าต่าง (เช่น ช่องรายละเอียดไอเทม)
    public static void StyleInnerPanel(Image image)
    {
        UISkin skin = UISkin.Current;
        if (skin != null)
        {
            UISkin.ApplySprite(image, skin.innerPanelSprite);
            image.color = skin.innerPanelColor;
        }
        else
        {
            image.color = new Color(1f, 1f, 1f, 0.06f);
        }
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

        UISkin skin = UISkin.Current;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        if (skin != null && skin.font != null) tmp.font = skin.font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = color ?? (skin != null ? skin.textColor : Color.white);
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
        Button button = go.GetComponent<Button>();
        button.targetGraphic = image;
        StyleButton(image, button);

        go.GetComponent<LayoutElement>().preferredHeight = height;

        TextMeshProUGUI text = CreateText(go.transform, label, fontSize, TextAlignmentOptions.Center);
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(8f, 4f);
        text.rectTransform.offsetMax = new Vector2(-8f, -4f);

        button.onClick.AddListener(() => AudioManager.Play(Sfx.UiClick));
        if (onClick != null) button.onClick.AddListener(onClick);
        return button;
    }

    // ปุ่มพร้อมไอคอนไอเทมด้านซ้าย (ใช้กับช่องกระเป๋า slotStyle = true และแถวสินค้าในร้าน)
    public static Button CreateItemButton(Transform parent, string label, Sprite icon, UnityAction onClick,
        float height, float fontSize, bool slotStyle = false, bool selected = false)
    {
        Button button = CreateButton(parent, label, onClick, height, fontSize);
        Image background = button.GetComponent<Image>();
        if (slotStyle) StyleSlot(background, button, selected);

        TMP_Text text = button.GetComponentInChildren<TMP_Text>();
        text.enableAutoSizing = true;
        text.fontSizeMax = fontSize;
        text.fontSizeMin = Mathf.Max(10f, fontSize * 0.55f);

        if (icon != null)
        {
            float iconSize = height - 12f;
            GameObject go = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(button.transform, false);

            RectTransform rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.sizeDelta = new Vector2(iconSize, iconSize);
            rt.anchoredPosition = new Vector2(8f, 0f);

            Image iconImage = go.GetComponent<Image>();
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            text.rectTransform.offsetMin = new Vector2(iconSize + 16f, 4f);
            text.alignment = TextAlignmentOptions.Left;
        }
        return button;
    }

    // ไอคอนใหญ่ใน layout แนวตั้ง (ใช้แสดงไอเทมที่เลือกในกระเป๋า)
    public static Image CreateIcon(Transform parent, float size)
    {
        GameObject go = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = size;

        Image image = go.GetComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    // สไลเดอร์ 0-1 สร้างด้วยโค้ด: รางพื้น + แถบเติม + ปุ่มลาก (ตั้งค่าเริ่มต้นโดยไม่ยิง callback)
    public static Slider CreateSlider(Transform parent, float height, float value, UnityAction<float> onChanged)
    {
        GameObject go = new GameObject("Slider", typeof(RectTransform), typeof(Slider), typeof(LayoutElement));
        go.transform.SetParent(parent, false);
        go.GetComponent<LayoutElement>().preferredHeight = height;

        RectTransform background = CreateRect(go.transform, "Background", new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
        background.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.18f);

        RectTransform fillArea = CreateRect(go.transform, "Fill Area", new Vector2(0f, 0.3f), new Vector2(1f, 0.7f));
        fillArea.offsetMin = new Vector2(5f, 0f);
        fillArea.offsetMax = new Vector2(-15f, 0f);
        RectTransform fill = CreateRect(fillArea, "Fill", Vector2.zero, Vector2.one);
        fill.gameObject.AddComponent<Image>().color = Gold;
        fill.sizeDelta = new Vector2(10f, 0f);

        RectTransform slideArea = CreateRect(go.transform, "Handle Slide Area", Vector2.zero, Vector2.one);
        slideArea.offsetMin = new Vector2(10f, 0f);
        slideArea.offsetMax = new Vector2(-10f, 0f);
        RectTransform handle = CreateRect(slideArea, "Handle", Vector2.zero, Vector2.one);
        Image handleImage = handle.gameObject.AddComponent<Image>();
        handleImage.color = Color.white;
        handle.sizeDelta = new Vector2(20f, 0f);

        Slider slider = go.GetComponent<Slider>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = handleImage;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);
        if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
        return slider;
    }

    // ---------- Styling (อ่านจาก UISkin) ----------

    private static void StyleButton(Image image, Button button)
    {
        UISkin skin = UISkin.Current;
        if (skin == null || skin.buttonSprite == null)
        {
            // หน้าตาเรียบ (ไม่มีสกิน หรือยังไม่ได้ใส่ Button Sprite)
            UISkin.ApplySprite(image, null);
            image.color = Color.white;
            SetButtonBaseColor(button, ButtonNormal);
            return;
        }

        UISkin.ApplySprite(image, skin.buttonSprite);
        image.color = Color.white;

        bool spriteSwap = skin.buttonHighlightedSprite != null || skin.buttonPressedSprite != null || skin.buttonDisabledSprite != null;
        if (spriteSwap)
        {
            button.transition = Selectable.Transition.SpriteSwap;
            SpriteState state = new SpriteState();
            state.highlightedSprite = skin.buttonHighlightedSprite != null ? skin.buttonHighlightedSprite : skin.buttonSprite;
            state.pressedSprite = skin.buttonPressedSprite != null ? skin.buttonPressedSprite : skin.buttonSprite;
            state.selectedSprite = skin.buttonSprite;
            state.disabledSprite = skin.buttonDisabledSprite != null ? skin.buttonDisabledSprite : skin.buttonSprite;
            button.spriteState = state;
        }
        else
        {
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = skin.buttonColor;
            colors.highlightedColor = skin.buttonHighlightedColor;
            colors.pressedColor = skin.buttonPressedColor;
            colors.selectedColor = skin.buttonColor;
            colors.disabledColor = skin.buttonDisabledColor;
            button.colors = colors;
        }
    }

    // ช่องไอเทมในกระเป๋า (ปกติ / ถูกเลือก / ว่าง = ปุ่มที่ interactable = false)
    private static void StyleSlot(Image image, Button button, bool selected)
    {
        UISkin skin = UISkin.Current;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;

        if (skin != null && skin.slotSprite != null)
        {
            bool hasSelectedSprite = skin.slotSelectedSprite != null;
            UISkin.ApplySprite(image, (selected && hasSelectedSprite) ? skin.slotSelectedSprite : skin.slotSprite);
            image.color = Color.white;

            Color normal = (selected && !hasSelectedSprite) ? skin.slotSelectedColor : skin.slotColor;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Color.white, 0.3f);
            colors.pressedColor = Color.Lerp(normal, Color.black, 0.25f);
            colors.selectedColor = normal;
            colors.disabledColor = skin.slotEmptyColor;
        }
        else
        {
            UISkin.ApplySprite(image, null);
            image.color = Color.white;

            Color normal = selected ? new Color(0.55f, 0.45f, 0.15f) : ButtonNormal;
            colors.normalColor = normal;
            colors.highlightedColor = Color.Lerp(normal, Color.white, 0.25f);
            colors.pressedColor = Color.Lerp(normal, Color.black, 0.3f);
            colors.selectedColor = normal;
            colors.disabledColor = new Color(ButtonNormal.r, ButtonNormal.g, ButtonNormal.b, 0.35f);
        }
        button.colors = colors;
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
