#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// สร้างไฟล์วัสดุ URP ใน Resources ให้อัตโนมัติ (ครั้งเดียว ตอน Unity คอมไพล์สคริปต์เสร็จ)
// ใช้กับ RuntimeMaterials.cs: ของที่สร้างด้วยโค้ดจะไม่เป็นสีม่วงในไฟล์ Build
// สร้างใหม่ได้เองจากเมนู Tools > RPG > Create Runtime Materials
[InitializeOnLoad]
public static class RuntimeMaterialsCreator
{
    private const string Folder = "Assets/RPG Asset/Resources/RuntimeMaterials";

    static RuntimeMaterialsCreator()
    {
        EditorApplication.delayCall += () => CreateMissing(false);
    }

    [MenuItem("Tools/RPG/Create Runtime Materials")]
    private static void CreateFromMenu()
    {
        CreateMissing(true);
    }

    private static void CreateMissing(bool logAlways)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (litShader == null)
        {
            if (logAlways) Debug.LogWarning("[RuntimeMaterials] ไม่พบ Shader \"Universal Render Pipeline/Lit\" (โปรเจกต์ไม่ได้ใช้ URP?)");
            return;
        }

        if (!Directory.Exists(Folder)) Directory.CreateDirectory(Folder);

        int created = 0;
        created += Ensure(RuntimeMaterials.LitName, litShader, m =>
        {
            m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
        });

        // เปิด _EMISSION ไว้ในไฟล์ เพื่อให้ Unity เก็บ Shader แบบเรืองแสงไว้ในไฟล์ Build ด้วย (ไม่งั้นถูกตัดทิ้ง)
        created += Ensure(RuntimeMaterials.LitEmissiveName, litShader, m =>
        {
            m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.white);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        });

        if (particleShader != null)
        {
            created += Ensure(RuntimeMaterials.ParticleName, particleShader, m =>
            {
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            });
        }

        if (created > 0)
        {
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[RuntimeMaterials] สร้างวัสดุ {created} ไฟล์ที่ {Folder}");
        }
        else if (logAlways)
        {
            Debug.Log($"[RuntimeMaterials] มีวัสดุครบแล้วที่ {Folder}");
        }
    }

    private static int Ensure(string name, Shader shader, System.Action<Material> setup)
    {
        string path = $"{Folder}/{name}.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return 0;

        Material m = new Material(shader) { name = name };
        setup(m);
        AssetDatabase.CreateAsset(m, path);
        return 1;
    }
}
#endif
