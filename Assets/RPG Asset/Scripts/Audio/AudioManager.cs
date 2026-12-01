using System.Collections.Generic;
using UnityEngine;

public enum Sfx
{
    Swing, Hit, PlayerHurt, EnemyDie, Dodge, Pickup, LevelUp, Buy,
    QuestAccepted, QuestComplete, ChestOpen, UiClick, EnemyWindup, Shoot, Slam
}

// ตัวเล่นเสียงกลาง: ใครอยากเล่นเสียงก็เรียก AudioManager.Play(Sfx.Hit);
// ถ้าไม่มี AudioManager ในซีน หรือยังไม่ใส่คลิป จะข้ามเงียบๆ ไม่ error
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [System.Serializable]
    public class SfxEntry
    {
        public Sfx type;
        public AudioClip[] clips;           // ใส่หลายคลิปได้ จะสุ่มเล่น
        [Range(0f, 1f)] public float volume = 1f;
    }

    [Header("Sound Effects")]
    [SerializeField] private SfxEntry[] sfx;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    [Header("Music")]
    [SerializeField] private AudioClip music;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.4f;

    private AudioSource sfxSource;
    private AudioSource musicSource;
    private readonly Dictionary<Sfx, SfxEntry> lookup = new Dictionary<Sfx, SfxEntry>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.playOnAwake = false;
        musicSource.loop = true;

        if (sfx != null)
        {
            foreach (SfxEntry entry in sfx)
            {
                if (entry != null) lookup[entry.type] = entry;
            }
        }
    }

    private void Start()
    {
        VolumeSettings.Changed += ApplyMusicVolume;

        if (music != null)
        {
            musicSource.clip = music;
            ApplyMusicVolume();
            musicSource.Play();
        }
    }

    private void OnDestroy()
    {
        VolumeSettings.Changed -= ApplyMusicVolume;
    }

    // ระดับเสียงเพลงจริง = ค่าที่ตั้งใน Inspector × Master × Music จากหน้าตั้งค่า
    private void ApplyMusicVolume()
    {
        if (musicSource != null)
        {
            musicSource.volume = musicVolume * VolumeSettings.MasterVolume * VolumeSettings.MusicVolume;
        }
    }

    public static void Play(Sfx type)
    {
        if (Instance != null) Instance.PlayInternal(type);
    }

    private void PlayInternal(Sfx type)
    {
        if (!lookup.TryGetValue(type, out SfxEntry entry)) return;
        if (entry.clips == null || entry.clips.Length == 0) return;

        AudioClip clip = entry.clips[Random.Range(0, entry.clips.Length)];
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip, entry.volume * sfxVolume * VolumeSettings.MasterVolume * VolumeSettings.SfxVolume);
        }
    }
}
