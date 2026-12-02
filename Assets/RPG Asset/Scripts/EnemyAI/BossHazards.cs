using UnityEngine;

// ของประกอบท่าบอส (สร้างด้วยโค้ดทั้งหมด ไม่ต้องมี asset): วงเตือนบนพื้น, หินลาวาตกจากฟ้า, คลื่นกระแทกวงแหวน

// ---------- วงเตือน / แถบเตือนบนพื้น ----------
public class GroundMarker : MonoBehaviour
{
    private SpriteRenderer outer;
    private SpriteRenderer fill;
    private bool lane;
    private float size;   // วงกลม: รัศมี, แถบ: ความยาว
    private float width;  // แถบ: ความกว้าง

    // วงกลมนอนราบ รัศมี radius (fill ค่อยๆ ขยายตาม SetProgress)
    public static GroundMarker Circle(Vector3 center, float radius, Color color)
    {
        GroundMarker m = Create("GroundMarker", color, RuntimeSprites.Circle);
        m.transform.position = center + Vector3.up * 0.06f;
        m.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        m.size = radius;
        m.SetProgress(0f);
        return m;
    }

    // แถบสี่เหลี่ยมยาวจากจุดเริ่มไปตามทิศ (เตือนท่าพุ่งชาร์จ)
    public static GroundMarker Lane(Color color)
    {
        GroundMarker m = Create("LaneMarker", color, RuntimeSprites.Square);
        m.lane = true;
        return m;
    }

    private static GroundMarker Create(string name, Color color, Sprite sprite)
    {
        GameObject go = new GameObject(name);
        GroundMarker m = go.AddComponent<GroundMarker>();
        m.outer = m.AddSprite("Outer", sprite, new Color(color.r, color.g, color.b, 0.2f), 0);
        m.fill = m.AddSprite("Fill", sprite, new Color(color.r, color.g, color.b, 0.5f), 1);
        return m;
    }

    private SpriteRenderer AddSprite(string objectName, Sprite sprite, Color color, int order)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    public void SetLane(Vector3 start, Vector3 direction, float length, float laneWidth)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector3.forward;
        direction.Normalize();

        transform.position = start + Vector3.up * 0.06f;
        // Sprite แกน X → ทิศพุ่ง, แกน Z ของ sprite → ชี้ลงพื้น (นอนราบ)
        transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.Cross(direction, Vector3.up));
        size = length;
        width = laneWidth;
    }

    public void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        if (lane)
        {
            outer.transform.localScale = new Vector3(size, width, 1f);
            fill.transform.localScale = new Vector3(size * progress, width, 1f);
        }
        else
        {
            outer.transform.localScale = Vector3.one * size * 2f;
            fill.transform.localScale = Vector3.one * size * 2f * progress;
        }
    }
}

// ---------- หินลาวาตกจากฟ้า ----------
public class LavaRock : MonoBehaviour
{
    private const float DropHeight = 14f;

    private Vector3 target;
    private float radius;
    private float delay;
    private float fallTime;
    private int damage;
    private Character owner;
    private Player player;
    private Color color;

    private GroundMarker marker;
    private Transform rock;
    private float time;

    public static LavaRock Spawn(Vector3 target, float radius, float delay, float fallTime, int damage,
        Character owner, Player player, Color color)
    {
        LavaRock r = new GameObject("LavaRock").AddComponent<LavaRock>();
        r.target = target;
        r.radius = radius;
        r.delay = Mathf.Max(0f, delay);
        r.fallTime = Mathf.Max(0.1f, fallTime);
        r.damage = damage;
        r.owner = owner;
        r.player = player;
        r.color = color;
        r.marker = GroundMarker.Circle(target, radius, color);
        return r;
    }

    private void Update()
    {
        time += Time.deltaTime;
        float total = delay + fallTime;
        if (marker != null) marker.SetProgress(time / total);

        if (time >= delay)
        {
            if (rock == null) CreateRock();
            float t = Mathf.Clamp01((time - delay) / fallTime);
            rock.position = Vector3.Lerp(target + Vector3.up * DropHeight, target, t * t); // เร่งลงเหมือนตกจริง
            rock.Rotate(Vector3.one * 360f * Time.deltaTime, Space.Self);
        }

        if (time >= total) Impact();
    }

    private void CreateRock()
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "Rock";
        Destroy(go.GetComponent<Collider>());
        go.transform.localScale = new Vector3(1.1f, 0.9f, 1f) * Mathf.Clamp(radius * 0.7f, 0.6f, 1.4f);
        Renderer rend = go.GetComponent<Renderer>();
        if (rend != null)
        {
            Material mat = RuntimeMaterials.Apply(rend, Color.Lerp(color, Color.black, 0.35f), true, 2f);
            if (mat != null && mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", color * 2f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }
        rock = go.transform;
        rock.SetParent(transform, true);
    }

    private void Impact()
    {
        PlayerProjectile.SpawnBurst(target, radius, color, 0.3f);
        CameraFollow.Shake(0.12f, 0.15f);
        AudioManager.Play(Sfx.Hit);

        if (player != null && !player.IsDead)
        {
            Vector3 offset = player.transform.position - target;
            float vertical = offset.y;
            offset.y = 0f;
            if (offset.magnitude <= radius && vertical < 3f && vertical > -1.5f)
            {
                player.TakeDamage(damage, owner); // กลิ้งหลบ (i-frame) ได้
            }
        }

        if (marker != null) Destroy(marker.gameObject);
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (marker != null) Destroy(marker.gameObject);
    }
}

// ---------- คลื่นกระแทกวงแหวน (ต้องกระโดดหลบ กลิ้งหลบไม่ได้) ----------
public class ShockwaveRing : MonoBehaviour
{
    private const int Segments = 72;

    private static Material lineMaterial;

    private float speed;
    private float maxRadius;
    private float thickness;
    private int damage;
    private Character owner;
    private Player player;
    private Color color;

    private float radius;
    private bool hasHit;
    private LineRenderer line;
    private LineRenderer glow;

    public static ShockwaveRing Spawn(Vector3 center, float speed, float maxRadius, float thickness, int damage,
        Character owner, Player player, Color color)
    {
        ShockwaveRing ring = new GameObject("ShockwaveRing").AddComponent<ShockwaveRing>();
        ring.transform.position = center;
        ring.speed = speed;
        ring.maxRadius = maxRadius;
        ring.thickness = thickness;
        ring.damage = damage;
        ring.owner = owner;
        ring.player = player;
        ring.color = color;
        ring.radius = 0.5f;
        ring.line = ring.CreateLine("Ring", thickness, 0.15f, 1f);
        ring.glow = ring.CreateLine("Glow", thickness * 0.35f, 0.55f, 0.6f);
        return ring;
    }

    // ใช้ Material เดียวกับ SpriteRenderer (มีในทุกโปรเจกต์ ไม่ขึ้นสีชมพูใน URP)
    private static Material LineMaterial
    {
        get
        {
            if (lineMaterial == null)
            {
                GameObject temp = new GameObject("TempSprite");
                SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
                lineMaterial = sr.sharedMaterial;
                Destroy(temp);
            }
            return lineMaterial;
        }
    }

    private LineRenderer CreateLine(string objectName, float width, float height, float alpha)
    {
        GameObject go = new GameObject(objectName);
        go.transform.SetParent(transform, false);
        go.transform.localPosition = Vector3.up * height;
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = false;
        lr.loop = true;
        lr.positionCount = Segments;
        lr.widthMultiplier = width;
        lr.material = LineMaterial;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        Color c = new Color(color.r, color.g, color.b, alpha);
        lr.startColor = c;
        lr.endColor = c;
        return lr;
    }

    private void Update()
    {
        radius += speed * Time.deltaTime;
        if (radius >= maxRadius)
        {
            Destroy(gameObject);
            return;
        }

        float fade = 1f - Mathf.Clamp01((radius - maxRadius * 0.7f) / (maxRadius * 0.3f));
        UpdateLine(line, radius, fade);
        UpdateLine(glow, radius, fade * 0.6f);

        CheckHit();
    }

    private void UpdateLine(LineRenderer lr, float r, float alpha)
    {
        for (int i = 0; i < Segments; i++)
        {
            float a = i * Mathf.PI * 2f / Segments;
            lr.SetPosition(i, new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r));
        }
        Color c = lr.startColor;
        c.a = alpha;
        lr.startColor = c;
        lr.endColor = c;
    }

    private void CheckHit()
    {
        if (hasHit || player == null || player.IsDead) return;

        Vector3 offset = player.transform.position - transform.position;
        if (Mathf.Abs(offset.y) > 1.5f) return; // อยู่บนที่สูง/ต่ำกว่ามาก คลื่นไม่ถึง
        offset.y = 0f;

        // คลื่นกำลังผ่านตัวผู้เล่น และผู้เล่นยืนอยู่บนพื้น = โดน (ลอยตัวอยู่ = หลบได้)
        if (Mathf.Abs(offset.magnitude - radius) <= thickness * 0.5f + 0.35f && player.IsGrounded)
        {
            hasHit = true;
            player.TakeUnblockableDamage(damage, owner);
            CameraFollow.Shake(0.15f, 0.2f);
        }
    }
}
