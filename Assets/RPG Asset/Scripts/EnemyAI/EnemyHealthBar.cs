using UnityEngine;

// แถบเลือดลอยเหนือหัวศัตรู (สร้างเองด้วยโค้ด ไม่ต้องมี Canvas/Prefab)
// Enemy จะเพิ่มคอมโพเนนต์นี้ให้เองอัตโนมัติ แสดงเมื่อเลือดไม่เต็ม และซ่อนเมื่อตาย
public class EnemyHealthBar : MonoBehaviour
{
    [SerializeField] private float width = 1.2f;
    [SerializeField] private float height = 0.12f;
    [SerializeField] private float heightOffset = 2.2f;
    [SerializeField] private bool hideWhenFull = true;

    private Character owner;
    private Transform root;
    private Transform fillTransform;
    private SpriteRenderer fillRenderer;
    private Camera cam;

    public void Configure(float barWidth, float barHeightOffset)
    {
        width = barWidth;
        heightOffset = barHeightOffset;
    }

    private void Start()
    {
        owner = GetComponent<Character>();
        root = new GameObject(name + "_HealthBar").transform;

        const float border = 0.03f;

        SpriteRenderer background = CreateRenderer("Background", new Color(0f, 0f, 0f, 0.65f), 100);
        background.transform.SetParent(root, false);
        background.transform.localPosition = new Vector3(-(width + border * 2f) * 0.5f, 0f, 0f);
        background.transform.localScale = new Vector3(width + border * 2f, height + border * 2f, 1f);

        fillRenderer = CreateRenderer("Fill", Color.green, 101);
        fillRenderer.transform.SetParent(root, false);
        fillRenderer.transform.localPosition = new Vector3(-width * 0.5f, 0f, -0.01f);
        fillTransform = fillRenderer.transform;

        root.gameObject.SetActive(false);
    }

    private SpriteRenderer CreateRenderer(string objectName, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(objectName);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSprites.Square;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return sr;
    }

    private void LateUpdate()
    {
        if (owner == null || root == null) return;

        bool visible = !owner.IsDead && owner.MaxHp > 0 && (!hideWhenFull || owner.Hp < owner.MaxHp);
        if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
        if (!visible) return;

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        root.position = transform.position + Vector3.up * heightOffset;
        root.rotation = cam.transform.rotation; // หันหน้าหากล้องเสมอ

        float ratio = Mathf.Clamp01((float)owner.Hp / owner.MaxHp);
        fillTransform.localScale = new Vector3(width * ratio, height, 1f);
        fillRenderer.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.2f, 0.85f, 0.25f), ratio);
    }

    private void OnDestroy()
    {
        if (root != null) Destroy(root.gameObject);
    }
}
