using UnityEngine;

// กระสุนของศัตรูยิงไกล: บินตรงไปข้างหน้า ชน Player = ทำดาเมจ, ชนกำแพง = หาย, ไม่ยิงโดนศัตรูด้วยกัน
// ผู้เล่นที่กำลังกลิ้ง (i-frame) จะให้กระสุนทะลุผ่านไป
// ไม่ต้องมี Prefab: ถ้าไม่ได้ใส่ projectilePrefab จะสร้างลูกกลมสีส้มให้เอง
public class Projectile : MonoBehaviour
{
    private Character owner;
    private int damage;
    private Vector3 direction;
    private float speed;
    private float timeLeft;
    private const float Radius = 0.25f;

    public static Projectile Spawn(GameObject prefab, Vector3 position, Vector3 direction, Character owner,
        int damage, float speed, float lifetime, Color color)
    {
        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.LookRotation(direction));
        }
        else
        {
            go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Projectile";
            go.transform.position = position;
            go.transform.localScale = Vector3.one * 0.35f;
            Destroy(go.GetComponent<Collider>()); // ตรวจชนเองใน Update

            Renderer rend = go.GetComponent<Renderer>();
            RuntimeMaterials.Apply(rend, color, true, 1.5f); // วัสดุ URP (ไม่เป็นสีม่วงในไฟล์ Build)
        }

        Projectile projectile = go.GetComponent<Projectile>();
        if (projectile == null) projectile = go.AddComponent<Projectile>();

        projectile.owner = owner;
        projectile.damage = damage;
        projectile.direction = direction.normalized;
        projectile.speed = speed;
        projectile.timeLeft = lifetime;
        return projectile;
    }

    private void Update()
    {
        float deltaTime = Time.deltaTime;
        transform.position += direction * speed * deltaTime;

        timeLeft -= deltaTime;
        if (timeLeft <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, Radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider col in hits)
        {
            if (col.transform.IsChildOf(transform)) continue;
            if (owner != null && col.transform.IsChildOf(owner.transform)) continue;

            Character target = col.GetComponentInParent<Character>();
            if (target is Enemy) continue; // ไม่ยิงกันเอง

            Player hitPlayer = target as Player;
            if (hitPlayer != null)
            {
                if (hitPlayer.IsInvincible) continue; // กลิ้งหลบ: กระสุนทะลุผ่าน
                hitPlayer.TakeDamage(damage, owner);
            }

            // โดนผู้เล่น หรือชนอย่างอื่น (กำแพง ฯลฯ) = กระสุนหาย
            Destroy(gameObject);
            return;
        }
    }
}
