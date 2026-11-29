using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ชุดสกิน UI ที่คุณกำหนด sprite/สี/ฟอนต์/ขนาดเองได้ทั้งหมด (ร้านค้า, กระเป๋า, บทสนทนา, เมนู)
// วิธีใช้: Assets > Create > Game > UI Skin แล้วตั้งชื่อไฟล์ว่า "UISkin" และวางไว้ในโฟลเดอร์ชื่อ "Resources" (เช่น Assets/Resources/UISkin.asset)
// ช่องไหนเว้นว่างไว้ = ใช้หน้าตาเรียบๆ ที่โค้ดสร้างให้ตามเดิม ใส่ทีละช่องได้ ไม่ต้องครบ
// เคล็ดลับ Sprite: ตั้ง Texture Type = Sprite (2D and UI) และตั้ง 9-slice Border ใน Sprite Editor
//                  กรอบ/ปุ่มจะยืดตามขนาดได้โดยขอบไม่เพี้ยน
[CreateAssetMenu(fileName = "UISkin", menuName = "Game/UI Skin")]
public class UISkin : ScriptableObject
{
    // ---------- โหลดอัตโนมัติจาก Resources ----------
    private static UISkin current;
    private static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        current = null;
        loaded = false;
    }

    public static UISkin Current
    {
        get
        {
            if (!loaded)
            {
                current = Resources.Load<UISkin>("UISkin");
                loaded = true;
            }
            return current;
        }
    }

    [Header("Font & Text")]
    [Tooltip("ฟอนต์ TMP ของ UI ทั้งหมด (ใส่ฟอนต์ที่รองรับไทยที่นี่ได้เลย)")]
    public TMP_FontAsset font;
    public Color textColor = Color.white;
    public Color accentColor = new Color(1f, 0.84f, 0.3f); // สีหัวข้อ/ราคา

    [Header("Window (กรอบหน้าต่างร้านค้า/กระเป๋า/บทสนทนา/เมนู)")]
    public Sprite windowSprite;
    public Color windowColor = new Color(0.09f, 0.11f, 0.16f, 0.96f);
    public Color dimColor = new Color(0f, 0f, 0f, 0.55f); // ฉากหลังมืดด้านหลังหน้าต่าง

    [Header("Inner Panel (กรอบช่องรายละเอียดไอเทมในกระเป๋า)")]
    public Sprite innerPanelSprite;
    public Color innerPanelColor = new Color(1f, 1f, 1f, 0.06f);

    [Header("Button (ปุ่มทั่วไป รวมปุ่มในร้านค้า)")]
    public Sprite buttonSprite;
    [Tooltip("ใส่อย่างใดอย่างหนึ่งต่อไปนี้ = ปุ่มจะสลับ sprite ตามสถานะ แทนการเปลี่ยนสี")]
    public Sprite buttonHighlightedSprite;
    public Sprite buttonPressedSprite;
    public Sprite buttonDisabledSprite;
    [Tooltip("สีกำกับปุ่ม (ใช้เมื่อมี Button Sprite แต่ไม่ได้ใส่ sprite สลับสถานะ)")]
    public Color buttonColor = Color.white;
    public Color buttonHighlightedColor = new Color(0.85f, 0.92f, 1f);
    public Color buttonPressedColor = new Color(0.7f, 0.7f, 0.8f);
    public Color buttonDisabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);

    [Header("Inventory Slot (ช่องไอเทมในกระเป๋า)")]
    public Sprite slotSprite;
    [Tooltip("ไม่ใส่ = ใช้ Slot Sprite เดิมแล้วย้อมด้วย Slot Selected Color")]
    public Sprite slotSelectedSprite;
    public Color slotColor = Color.white;
    public Color slotSelectedColor = new Color(1f, 0.9f, 0.5f);
    public Color slotEmptyColor = new Color(1f, 1f, 1f, 0.45f); // ช่องว่าง

    [Header("Layout (ขนาดหน้าต่าง/ช่อง ปรับให้พอดีกับ sprite ของคุณ)")]
    public Vector2 inventoryWindowSize = new Vector2(1100f, 640f);
    public Vector2 inventoryCellSize = new Vector2(150f, 64f);
    [Min(1)] public int inventoryColumns = 4;
    public Vector2 shopWindowSize = new Vector2(780f, 720f);
    [Min(40f)] public float shopRowHeight = 84f;

    // ---------- ค่าที่ใช้เมื่อไม่มีสกิน ----------
    public static Vector2 InventoryWindowSize => Current != null ? Current.inventoryWindowSize : new Vector2(1100f, 640f);
    public static Vector2 InventoryCellSize => Current != null ? Current.inventoryCellSize : new Vector2(150f, 64f);
    public static int InventoryColumns => Current != null ? Mathf.Max(1, Current.inventoryColumns) : 4;
    public static Vector2 ShopWindowSize => Current != null ? Current.shopWindowSize : new Vector2(780f, 720f);
    public static float ShopRowHeight => Current != null ? Mathf.Max(40f, Current.shopRowHeight) : 84f;

    // ตั้ง sprite ให้ Image: ถ้า sprite มี 9-slice border จะยืดแบบ Sliced ไม่งั้นแบบปกติ
    public static void ApplySprite(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = (sprite != null && sprite.border.sqrMagnitude > 0f) ? Image.Type.Sliced : Image.Type.Simple;
    }
}