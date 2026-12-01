using UnityEngine;

// เอฟเฟกต์วาร์ป (สร้างด้วยโค้ด ไม่ต้องมี asset): ลำแสงพุ่งขึ้น + วงพลังบนพื้น + ประกายลอยขึ้น
// ใส่ Prefab ของคุณเอง (ช่อง Warp Effect Prefab ของ WarpPillar) เพื่อใช้ VFX จาก Asset Store แทนได้
public class WarpVfx : MonoBehaviour
{
    private Transform beam;
    private float duration;
    private float time;
    private float width;
    private Transform follow;

    // follow = ให้เอฟเฟกต์เกาะตามตัว (เช่น ตัวผู้เล่น) ไม่ใส่ = อยู่กับที่
    public static void Spawn(Vector3 position, Color color, GameObject customPrefab = null, float scale = 1f, Transform follow = null)
    {
        if (customPrefab != null)
        {
            GameObject custom = Instantiate(customPrefab, position, Quaternion.identity);
            if (follow != null) custom.transform.SetParent(follow, true);
            Destroy(custom, 4f);
            return;
        }

        GameObject root = new GameObject("WarpVfx");
        root.transform.position = position;
        WarpVfx fx = root.AddComponent<WarpVfx>();
        fx.Build(color, scale, follow);

        PlayerProjectile.SpawnBurst(position, 1.6f * scale, color, 0.45f);
    }

    private void Build(Color color, float scale, Transform followTarget)
    {
        follow = followTarget;
        duration = 0.9f;
        width = 1.1f * scale;

        // ลำแสง
        GameObject cylinder = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cylinder.name = "Beam";
        Destroy(cylinder.GetComponent<Collider>());
        cylinder.transform.SetParent(transform, false);
        float height = 5f * scale;
        cylinder.transform.localPosition = Vector3.up * height * 0.5f;
        cylinder.transform.localScale = new Vector3(0f, height * 0.5f, 0f);
        Renderer rend = cylinder.GetComponent<Renderer>();
        if (rend != null)
        {
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Material mat = rend.material;
            mat.color = color;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * 2.5f);
        }
        beam = cylinder.transform;

        BuildSparks(color, scale);
    }

    private void BuildSparks(Color color, float scale)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) return; // หา shader ไม่เจอ (บาง build) ก็ข้ามประกายไป ยังมีลำแสงกับวงพลัง

        GameObject go = new GameObject("Sparks");
        go.transform.SetParent(transform, false);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // ให้วงกลมของ shape นอนราบกับพื้น

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // ต้องหยุดก่อนถึงตั้ง duration ได้

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.1f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f * scale, 0.2f * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(color, Color.white);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45), new ParticleSystem.Burst(0.2f, 25) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.7f * scale;

        // ลอยขึ้น (แกน z ของตัว particle = ขึ้นฟ้า เพราะหมุน -90 ไว้)
        ParticleSystem.VelocityOverLifetimeModule velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(2.5f * scale, 5f * scale);

        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.material = new Material(shader);
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        ps.Play();
    }

    private void Update()
    {
        if (follow != null) transform.position = follow.position;

        time += Time.deltaTime;
        float t = Mathf.Clamp01(time / duration);

        // กว้างขึ้นเร็วๆ แล้วค่อยๆ หดเป็นเส้นบาง
        float w = t < 0.2f ? Mathf.Lerp(0f, width, t / 0.2f) : Mathf.Lerp(width, 0f, (t - 0.2f) / 0.8f);
        if (beam != null) beam.localScale = new Vector3(w, beam.localScale.y, w);

        if (time >= duration + 1.2f) Destroy(gameObject); // รอประกายหายหมดก่อน
        else if (t >= 1f && beam != null) { Destroy(beam.gameObject); beam = null; }
    }
}
