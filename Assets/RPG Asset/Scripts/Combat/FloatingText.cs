using TMPro;
using UnityEngine;

// ข้อความลอยในโลก (ตัวเลขดาเมจ, +HP, "!" ฯลฯ) หันหน้าหากล้อง ลอยขึ้นแล้วจางหาย
// ใช้งาน: FloatingText.Spawn(ตำแหน่ง, "25", Color.white);  ไม่ต้องมี Prefab
public class FloatingText : MonoBehaviour
{
    private TextMeshPro tmp;
    private Color baseColor;
    private float lifetime;
    private float age;
    private float riseSpeed = 1.2f;
    private Camera cam;

    public static void Spawn(Vector3 position, string text, Color color, float size = 4f, float lifetime = 0.9f)
    {
        GameObject go = new GameObject("FloatingText");
        go.transform.position = position + new Vector3(Random.Range(-0.25f, 0.25f), 0f, Random.Range(-0.25f, 0.25f));

        FloatingText ft = go.AddComponent<FloatingText>();
        ft.Init(text, color, size, lifetime);
    }

    private void Init(string text, Color color, float size, float life)
    {
        tmp = gameObject.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.fontStyle = FontStyles.Bold;

        baseColor = color;
        lifetime = Mathf.Max(0.1f, life);
    }

    private void LateUpdate()
    {
        if (tmp == null) return;

        age += Time.deltaTime;
        float t = Mathf.Clamp01(age / lifetime);

        transform.position += Vector3.up * riseSpeed * Time.deltaTime;

        if (cam == null) cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;

        // เด้งใหญ่นิดหน่อยตอนเริ่ม แล้วค่อยๆ จาง
        float pop = 1f + 0.35f * Mathf.Clamp01(1f - t * 6f);
        transform.localScale = Vector3.one * pop;
        tmp.color = new Color(baseColor.r, baseColor.g, baseColor.b, 1f - t * t);

        if (age >= lifetime) Destroy(gameObject);
    }
}
