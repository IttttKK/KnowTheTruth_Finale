using UnityEngine;

// ค่าระดับเสียงของเกม (Master / Music / SFX) 0-1
// เก็บเป็น static + PlayerPrefs: จึงค้างอยู่ข้ามซีน (MainMenu <-> เกม) และข้ามการเปิดเกมใหม่ ไม่ต้องใช้ DontDestroyOnLoad
// AudioManager อ่านค่าจากที่นี่ตอนเล่นเสียง และฟังเหตุการณ์ Changed เพื่อปรับระดับเสียงเพลงทันทีตอนลากสไลเดอร์
public static class VolumeSettings
{
    private const string MasterKey = "Volume_Master";
    private const string MusicKey = "Volume_Music";
    private const string SfxKey = "Volume_Sfx";

    public const float DefaultMaster = 1f;
    public const float DefaultMusic = 0.7f;
    public const float DefaultSfx = 1f;

    private static bool loaded;
    private static float master;
    private static float music;
    private static float sfx;

    public static event System.Action Changed;

    // กันค่าค้างเมื่อปิด Domain Reload ใน Editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        Changed = null;
    }

    private static void EnsureLoaded()
    {
        if (loaded) return;
        master = PlayerPrefs.GetFloat(MasterKey, DefaultMaster);
        music = PlayerPrefs.GetFloat(MusicKey, DefaultMusic);
        sfx = PlayerPrefs.GetFloat(SfxKey, DefaultSfx);
        loaded = true;
    }

    public static float MasterVolume { get { EnsureLoaded(); return master; } }
    public static float MusicVolume { get { EnsureLoaded(); return music; } }
    public static float SfxVolume { get { EnsureLoaded(); return sfx; } }

    public static void SetMaster(float value)
    {
        EnsureLoaded();
        master = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterKey, master);
        Changed?.Invoke();
    }

    public static void SetMusic(float value)
    {
        EnsureLoaded();
        music = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, music);
        Changed?.Invoke();
    }

    public static void SetSfx(float value)
    {
        EnsureLoaded();
        sfx = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, sfx);
        Changed?.Invoke();
    }

    public static void ResetToDefaults()
    {
        SetMaster(DefaultMaster);
        SetMusic(DefaultMusic);
        SetSfx(DefaultSfx);
    }

    // เขียนลงดิสก์ทันที (เรียกตอนปิดหน้าตั้งค่า)
    public static void Save()
    {
        PlayerPrefs.Save();
    }
}
