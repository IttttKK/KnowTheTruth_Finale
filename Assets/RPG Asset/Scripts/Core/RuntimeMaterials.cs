using UnityEngine;

// วัสดุ (Material) สำหรับของที่สร้างด้วยโค้ดตอนเล่น (กระสุน, วงพลังสกิล, เอฟเฟกต์วาร์ป, หินลาวาบอส ฯลฯ)
//
// ทำไมต้องมี: GameObject.CreatePrimitive() ใน Editor ได้วัสดุ URP ให้อัตโนมัติ แต่ในไฟล์ Build จะได้วัสดุ Built-in
// ที่ URP วาดไม่ได้ → ขึ้นสีม่วง/ชมพู และ Shader.Find() จะหา Shader ไม่เจอถ้าไม่มีวัสดุใดในเกมใช้ Shader นั้น
//
// วิธีแก้: ใช้วัสดุจริงที่อยู่ในโฟลเดอร์ Resources (Unity ใส่ลงไฟล์ Build ให้เสมอ พร้อม Shader)
// ไฟล์วัสดุถูกสร้างให้อัตโนมัติโดย Editor/RuntimeMaterialsCreator.cs ที่
//   Assets/RPG Asset/Resources/RuntimeMaterials/  (RuntimeLit, RuntimeLitEmissive, RuntimeParticle)
public static class RuntimeMaterials
{
    public const string ResourceFolder = "RuntimeMaterials/";
    public const string LitName = "RuntimeLit";
    public const string LitEmissiveName = "RuntimeLitEmissive";
    public const string ParticleName = "RuntimeParticle";

    private static Material lit;
    private static Material litEmissive;
    private static Material particle;
    private static bool warned;

    public static Material Lit => lit != null ? lit : (lit = Load(LitName));
    public static Material LitEmissive => litEmissive != null ? litEmissive : (litEmissive = Load(LitEmissiveName));
    public static Material Particle => particle != null ? particle : (particle = Load(ParticleName));

    private static Material Load(string name)
    {
        Material m = Resources.Load<Material>(ResourceFolder + name);
        if (m == null && !warned)
        {
            warned = true;
            Debug.LogWarning($"[RuntimeMaterials] ไม่พบ Resources/{ResourceFolder}{name} — เปิดโปรเจกต์ใน Unity Editor ให้สคริปต์สร้างไฟล์ให้ " +
                             "หรือใช้เมนู Tools > RPG > Create Runtime Materials (ถ้าไม่มี ของที่สร้างด้วยโค้ดจะเป็นสีม่วงในไฟล์ Build)");
        }
        return m;
    }

    // ใส่วัสดุ URP ให้ Renderer (เช่น จาก CreatePrimitive) พร้อมสี / แสงเรืองในตัว
    // คืนค่าวัสดุที่ใส่ (เป็นสำเนาของ Renderer นี้ แก้สีต่อได้)
    public static Material Apply(Renderer renderer, Color color, bool emissive = false, float emissionIntensity = 2f)
    {
        if (renderer == null) return null;

        Material template = emissive ? LitEmissive : Lit;
        if (template == null && emissive) template = Lit;
        if (template != null) renderer.sharedMaterial = template;

        Material mat = renderer.material; // สำเนาเฉพาะตัว (ไม่แก้ไฟล์วัสดุต้นฉบับ)
        SetColor(mat, color);
        if (emissive && mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emissionIntensity);
        }
        return mat;
    }

    public static void SetColor(Material mat, Color color)
    {
        if (mat == null) return;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color); // URP
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);         // Built-in / Sprite
    }
}
