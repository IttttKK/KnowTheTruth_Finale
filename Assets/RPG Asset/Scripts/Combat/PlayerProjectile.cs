using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// กระสุนของผู้เล่น (ลูกธนู / ลูกเวท): บินตรงไปข้างหน้า โดนศัตรูหรือของที่ตีได้ = ทำดาเมจ, ชนกำแพง = หาย
// ทะลุได้ (Pierce) และระเบิดเป็นวงได้ (Explode Radius) ไม่ต้องมี Prefab: สร้างรูปทรงง่ายๆ ให้เอง
public class PlayerProjectile : MonoBehaviour
{
    public enum Shape { Arrow, Orb }

    private Player owner;
    private int damage;
    private Vector3 direction;
    private float speed;
    private float maxDistance;
    private float travelled;
    private bool pierce;
    private float explodeRadius;
    private float knockback;
    private float radius;
    private Color color;
    private readonly HashSet<IDamageable> hitTargets = new HashSet<IDamageable>();

    public static PlayerProjectile Spawn(Player owner, GameObject prefab, Vector3 position, Vector3 direction,
        int damage, float speed, float range, Color color, Shape shape,
        bool pierce = false, float explodeRadius = 0f, float knockback = 3f, float size = 1f)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.0001f) direction = owner != null ? owner.transform.forward : Vector3.forward;
        direction.Normalize();

        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position, Quaternion.LookRotation(direction));
        }
        else
        {
            go = new GameObject(shape == Shape.Arrow ? "Arrow" : "MagicOrb");
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));

            GameObject body = GameObject.CreatePrimitive(shape == Shape.Arrow ? PrimitiveType.Cube : PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>()); // ตรวจชนเองใน Update
            body.transform.SetParent(go.transform, false);
            body.transform.localScale = shape == Shape.Arrow
                ? new Vector3(0.07f, 0.07f, 0.75f) * size
                : Vector3.one * 0.35f * size;
            Renderer rend = body.GetComponent<Renderer>();
            RuntimeMaterials.Apply(rend, color, true, 1.5f); // วัสดุ URP (ไม่เป็นสีม่วงในไฟล์ Build)
        }

        PlayerProjectile projectile = go.GetComponent<PlayerProjectile>();
        if (projectile == null) projectile = go.AddComponent<PlayerProjectile>();
        projectile.owner = owner;
        projectile.damage = damage;
        projectile.direction = direction;
        projectile.speed = Mathf.Max(1f, speed);
        projectile.maxDistance = Mathf.Max(1f, range);
        projectile.pierce = pierce;
        projectile.explodeRadius = explodeRadius;
        projectile.knockback = knockback;
        projectile.radius = (shape == Shape.Arrow ? 0.25f : 0.3f) * Mathf.Max(0.5f, size);
        projectile.color = color;
        return projectile;
    }

    private void Update()
    {
        float step = speed * Time.deltaTime;
        transform.position += direction * step;
        travelled += step;

        Collider[] hits = Physics.OverlapSphere(transform.position, radius, ~0, QueryTriggerInteraction.Ignore);
        foreach (Collider col in hits)
        {
            if (col.transform.IsChildOf(transform)) continue;
            if (owner != null && col.transform.IsChildOf(owner.transform)) continue;

            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target is Player) continue;

            if (target == null)
            {
                // ชนกำแพง/พื้น/สิ่งของ
                Finish();
                return;
            }

            if (hitTargets.Contains(target)) continue;

            if (explodeRadius > 0f)
            {
                Finish();
                return;
            }

            hitTargets.Add(target);
            DealDamage(owner, target, damage, direction, knockback);
            AudioManager.Play(Sfx.Hit);

            if (!pierce)
            {
                Destroy(gameObject);
                return;
            }
        }

        if (travelled >= maxDistance)
        {
            Finish();
        }
    }

    private void Finish()
    {
        if (explodeRadius > 0f)
        {
            int count = DamageArea(owner, transform.position, explodeRadius, damage, knockback);
            SpawnBurst(transform.position, explodeRadius, color);
            if (count > 0) AudioManager.Play(Sfx.Hit);
        }
        Destroy(gameObject);
    }

    // ---------- ตัวช่วยใช้ร่วมกับสกิล ----------

    public static void DealDamage(Player owner, IDamageable target, int amount, Vector3 pushDirection, float pushForce)
    {
        target.TakeDamage(amount, owner);
        Character character = target as Character;
        if (character != null && pushForce > 0f)
        {
            pushDirection.y = 0f;
            character.ApplyKnockback(pushDirection.sqrMagnitude > 0.0001f ? pushDirection.normalized : Vector3.forward, pushForce);
        }
    }

    // ทำดาเมจทุกเป้าหมายในวงกลม (เป้าหมายละครั้ง ไม่โดนผู้เล่น) คืนจำนวนที่โดน
    public static int DamageArea(Player owner, Vector3 center, float radius, int amount, float pushForce, HashSet<IDamageable> alreadyHit = null)
    {
        int count = 0;
        HashSet<IDamageable> hit = alreadyHit ?? new HashSet<IDamageable>();
        foreach (Collider col in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (owner != null && col.transform.IsChildOf(owner.transform)) continue;
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || target is Player || !hit.Add(target)) continue;

            Vector3 push = col.transform.position - center;
            DealDamage(owner, target, amount, push, pushForce);
            count++;
        }
        return count;
    }

    // วงพลังขยายตัวแล้วจางหาย (ใช้แสดงระเบิด / สกิลวงกว้าง / ฮีล)
    public static void SpawnBurst(Vector3 position, float radius, Color color, float duration = 0.35f)
    {
        GameObject fx = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        fx.name = "SkillBurst";
        Destroy(fx.GetComponent<Collider>());
        fx.transform.position = position + Vector3.up * 0.3f;
        Renderer rend = fx.GetComponent<Renderer>();
        if (rend != null)
        {
            RuntimeMaterials.Apply(rend, color, true, 1.5f);
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        fx.AddComponent<SkillBurstFx>().Play(radius, duration);
    }
}

// เอฟเฟกต์วงพลัง (สร้างจาก PlayerProjectile.SpawnBurst)
public class SkillBurstFx : MonoBehaviour
{
    private float radius;
    private float duration;
    private float time;

    public void Play(float r, float d)
    {
        radius = r;
        duration = Mathf.Max(0.05f, d);
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration);
        float size = Mathf.Lerp(0.2f, radius * 2f, Mathf.Sqrt(t));
        transform.localScale = new Vector3(size, size * 0.25f, size); // แบนๆ เป็นวงบนพื้น
        if (t >= 1f) Destroy(gameObject);
    }
}
