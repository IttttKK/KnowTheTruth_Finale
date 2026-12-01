using TMPro;
using UnityEngine;
using UnityEngine.UI;

// ผูก Slider ที่จัดวางเองใน Editor เข้ากับระบบเสียง (VolumeSettings)
// วางสคริปต์นี้บนหน้าต่าง Settings ของคุณ แล้วลาก Slider / Text ใส่ช่อง (ช่องไหนไม่ใส่ = ไม่มีแถวนั้น)
// ไม่ต้องตั้ง OnValueChanged ของ Slider เอง สคริปต์ผูกให้ / ค่าจะถูกเซฟและค้างข้ามซีนอัตโนมัติ
public class VolumeSliders : MonoBehaviour
{
    [Header("Sliders (ค่า 0-1)")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("(ไม่บังคับ) ข้อความเปอร์เซ็นต์")]
    [SerializeField] private TMP_Text masterValueText;
    [SerializeField] private TMP_Text musicValueText;
    [SerializeField] private TMP_Text sfxValueText;

    [Header("(ไม่บังคับ) ปุ่มคืนค่าเริ่มต้น")]
    [SerializeField] private Button resetButton;

    private float lastPreviewTime;

    private void Awake()
    {
        Setup(masterSlider, v => { VolumeSettings.SetMaster(v); PlayPreview(); });
        Setup(musicSlider, v => VolumeSettings.SetMusic(v)); // ได้ยินจากเพลงที่เล่นอยู่ทันที
        Setup(sfxSlider, v => { VolumeSettings.SetSfx(v); PlayPreview(); });

        if (resetButton != null)
        {
            resetButton.onClick.AddListener(() =>
            {
                VolumeSettings.ResetToDefaults();
                Refresh();
            });
        }
    }

    private void Setup(Slider slider, UnityEngine.Events.UnityAction<float> apply)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.onValueChanged.AddListener(v =>
        {
            apply(v);
            RefreshTexts();
        });
    }

    // เปิดหน้าต่างทุกครั้ง: ดึงค่าล่าสุดมาแสดง
    private void OnEnable()
    {
        Refresh();
    }

    // ปิดหน้าต่าง: เขียนค่าลงดิสก์
    private void OnDisable()
    {
        VolumeSettings.Save();
    }

    public void Refresh()
    {
        if (masterSlider != null) masterSlider.SetValueWithoutNotify(VolumeSettings.MasterVolume);
        if (musicSlider != null) musicSlider.SetValueWithoutNotify(VolumeSettings.MusicVolume);
        if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(VolumeSettings.SfxVolume);
        RefreshTexts();
    }

    private void RefreshTexts()
    {
        if (masterValueText != null) masterValueText.text = Percent(VolumeSettings.MasterVolume);
        if (musicValueText != null) musicValueText.text = Percent(VolumeSettings.MusicVolume);
        if (sfxValueText != null) sfxValueText.text = Percent(VolumeSettings.SfxVolume);
    }

    private static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";

    private void PlayPreview()
    {
        if (Time.unscaledTime - lastPreviewTime < 0.12f) return;
        lastPreviewTime = Time.unscaledTime;
        AudioManager.Play(Sfx.UiClick);
    }

#if UNITY_EDITOR
    // ใช้ตอน MainMenu > Create Editable UI สร้างหน้าต่างให้
    public void EditorAssign(Slider master, Slider music, Slider sfx, TMP_Text masterText, TMP_Text musicText, TMP_Text sfxText, Button reset)
    {
        masterSlider = master; musicSlider = music; sfxSlider = sfx;
        masterValueText = masterText; musicValueText = musicText; sfxValueText = sfxText;
        resetButton = reset;
    }
#endif
}
