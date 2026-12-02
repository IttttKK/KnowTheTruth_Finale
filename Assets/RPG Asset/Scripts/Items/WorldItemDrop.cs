using UnityEngine;

// ไอเทมที่ทิ้งลงพื้น: ลอยขึ้นลงเบาๆ เดินไปใกล้แล้วกด E เก็บคืนได้ (มีป้าย "[E] Pick up ...")
// สร้างด้วยโค้ดผ่าน WorldItemDrop.Spawn(...) ไม่ต้องมี Prefab — ใช้รูป Icon ของ ItemSO ถ้ามี ไม่มีจะเป็นกล่องสีทอง
public class WorldItemDrop : MonoBehaviour, IInteractable, IInteractPrompt
{
    private ItemSO item;
    private int count;
    private float lifetime;
    private float spawnTime;
    private Transform visual;

    public string InteractPrompt => item == null ? null : (count > 1 ? $"[E] Pick up {item.itemName} x{count}" : $"[E] Pick up {item.itemName}");

    // lifetime <= 0 = อยู่ไปตลอด (หายเมื่อเปลี่ยนซีน)
    public static WorldItemDrop Spawn(ItemSO item, int count, Vector3 position, float lifetime = 0f)
    {
        if (item == null || count <= 0) return null;

        GameObject go = new GameObject("Drop_" + item.itemName);
        go.transform.position = position;

        SphereCollider col = go.AddComponent<SphereCollider>();
        col.isTrigger = true; // ผู้เล่นเดินทะลุได้ แต่ปุ่ม E ยังหาเจอ
        col.radius = 0.6f;
        col.center = new Vector3(0f, 0.5f, 0f);

        WorldItemDrop drop = go.AddComponent<WorldItemDrop>();
        drop.item = item;
        drop.count = count;
        drop.lifetime = lifetime;
        drop.spawnTime = Time.time;
        drop.BuildVisual();
        return drop;
    }

    private void BuildVisual()
    {
        if (item.icon != null)
        {
            GameObject sprite = new GameObject("Icon");
            sprite.transform.SetParent(transform, false);
            SpriteRenderer sr = sprite.AddComponent<SpriteRenderer>();
            sr.sprite = item.icon;
            float size = Mathf.Max(item.icon.bounds.size.x, item.icon.bounds.size.y);
            float scale = size > 0.0001f ? 0.7f / size : 1f; // ให้กว้างประมาณ 0.7 เมตร
            sprite.transform.localScale = Vector3.one * scale;
            visual = sprite.transform;
        }
        else
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(transform, false);
            cube.transform.localScale = Vector3.one * 0.35f;
            Renderer r = cube.GetComponent<Renderer>();
            RuntimeMaterials.Apply(r, new Color(1f, 0.8f, 0.3f));
            visual = cube.transform;
        }
        visual.localPosition = new Vector3(0f, 0.5f, 0f);
    }

    private void Update()
    {
        if (lifetime > 0f && Time.time - spawnTime > lifetime)
        {
            Destroy(gameObject);
            return;
        }
        if (visual == null) return;

        visual.localPosition = new Vector3(0f, 0.5f + Mathf.Sin((Time.time - spawnTime) * 2.5f) * 0.12f, 0f);

        Camera cam = Camera.main;
        if (item.icon != null && cam != null)
        {
            visual.rotation = cam.transform.rotation; // รูปหันหากล้องเสมอ
        }
        else
        {
            visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
        }
    }

    public void Use(Player player)
    {
        if (item == null || player == null) return;
        if (player.Inventory.Add(item, count)) Destroy(gameObject);
    }
}
