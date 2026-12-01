using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// หน้าต่างตั้งค่าเสียง (Master / Music / SFX) สร้างด้วยโค้ด ใช้ได้ทั้งในเมนูหลักและเมนูพักระหว่างเล่น
// เรียกใช้: SettingsPanel.Show();  กด Esc หรือปุ่ม Back เพื่อปิด
public class SettingsPanel : MonoBehaviour
{
    private static SettingsPanel instance;

    public static bool IsOpen => instance != null && instance.isOpen;
    public static int LastCloseFrame { get; private set; } = -1; // ให้เมนูพักรู้ว่า Esc ครั้งนี้ปิดหน้าตั้งค่าไปแล้ว

    public static void Show()
    {
        if (instance == null)
        {
            instance = new GameObject("SettingsPanel").AddComponent<SettingsPanel>();
        }
        instance.Open();
    }

    private GameObject root;
    private Slider masterSlider, musicSlider, sfxSlider;
    private TMP_Text masterValue, musicValue, sfxValue;
    private bool isOpen;
    private float lastPreviewTime;

    private void Awake()
    {
        instance = this;
        Build();
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Build()
    {
        Canvas canvas = RuntimeUI.CreateCanvas("SettingsCanvas", 300); // สูงกว่าเมนูพัก (200) เพื่อทับอยู่ด้านบน
        canvas.transform.SetParent(transform, false);

        root = RuntimeUI.CreateFullScreenPanel(canvas.transform, "Dim", RuntimeUI.DimColor).gameObject;
        RectTransform panel = RuntimeUI.CreateWindow(root.transform, "Panel", new Vector2(780f, 600f));
        RuntimeUI.AddVerticalLayout(panel, 18f, 30f);

        RuntimeUI.CreateText(panel, "SETTINGS", 48, TextAlignmentOptions.Center, RuntimeUI.Gold, 76f);

        masterSlider = CreateRow(panel, "Master", VolumeSettings.MasterVolume, out masterValue, v =>
        {
            VolumeSettings.SetMaster(v);
            PlayPreview();
        });
        musicSlider = CreateRow(panel, "Music", VolumeSettings.MusicVolume, out musicValue, v =>
        {
            VolumeSettings.SetMusic(v); // ได้ยินผลจากเพลงที่เล่นอยู่ทันที
        });
        sfxSlider = CreateRow(panel, "Sound FX", VolumeSettings.SfxVolume, out sfxValue, v =>
        {
            VolumeSettings.SetSfx(v);
            PlayPreview();
        });

        RuntimeUI.CreateButton(panel, "Reset to Default", ResetDefaults);
        RuntimeUI.CreateButton(panel, "Back", Close);

        root.SetActive(false);
    }

    // แถว: ชื่อ | สไลเดอร์ | เปอร์เซ็นต์
    private Slider CreateRow(Transform parent, string label, float value, out TMP_Text valueText, UnityAction<float> onChanged)
    {
        RectTransform row = RuntimeUI.CreateRect(parent, label + "Row", Vector2.zero, Vector2.one);
        RuntimeUI.AddHorizontalLayout(row, 16f, 0f);
        RuntimeUI.AddLayoutElement(row.gameObject, 60f);

        TMP_Text nameText = RuntimeUI.CreateText(row, label, 30, TextAlignmentOptions.Left);
        RuntimeUI.AddLayoutElement(nameText.gameObject).preferredWidth = 190f;

        Slider slider = RuntimeUI.CreateSlider(row, 44f, value, null);
        slider.GetComponent<LayoutElement>().flexibleWidth = 20f; // ให้สไลเดอร์กินที่ว่างส่วนใหญ่

        TMP_Text valueLabel = RuntimeUI.CreateText(row, Percent(value), 30, TextAlignmentOptions.Right);
        RuntimeUI.AddLayoutElement(valueLabel.gameObject).preferredWidth = 100f;
        valueText = valueLabel;

        slider.onValueChanged.AddListener(v =>
        {
            valueLabel.text = Percent(v);
            onChanged?.Invoke(v);
        });
        return slider;
    }

    private static string Percent(float value)
    {
        return Mathf.RoundToInt(value * 100f) + "%";
    }

    // เล่นเสียงตัวอย่างตอนลากสไลเดอร์ (จำกัดความถี่ ไม่ให้รัวเป็นเสียงติดๆ กัน)
    private void PlayPreview()
    {
        if (Time.unscaledTime - lastPreviewTime < 0.12f) return;
        lastPreviewTime = Time.unscaledTime;
        AudioManager.Play(Sfx.UiClick);
    }

    private void RefreshSliders()
    {
        masterSlider.SetValueWithoutNotify(VolumeSettings.MasterVolume);
        musicSlider.SetValueWithoutNotify(VolumeSettings.MusicVolume);
        sfxSlider.SetValueWithoutNotify(VolumeSettings.SfxVolume);

        masterValue.text = Percent(VolumeSettings.MasterVolume);
        musicValue.text = Percent(VolumeSettings.MusicVolume);
        sfxValue.text = Percent(VolumeSettings.SfxVolume);
    }

    private void ResetDefaults()
    {
        VolumeSettings.ResetToDefaults();
        RefreshSliders();
    }

    private void Open()
    {
        if (isOpen) return;
        RefreshSliders();
        isOpen = true;
        root.SetActive(true);
    }

    private void Close()
    {
        if (!isOpen) return;
        VolumeSettings.Save();
        isOpen = false;
        root.SetActive(false);
        LastCloseFrame = Time.frameCount;
    }

    private void Update()
    {
        if (isOpen && Input.GetKeyDown(KeyCode.Escape)) Close();
    }
}
