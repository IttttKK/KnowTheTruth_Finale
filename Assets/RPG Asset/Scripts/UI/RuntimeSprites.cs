using UnityEngine;

// สร้าง Sprite ง่ายๆ ด้วยโค้ด (สี่เหลี่ยม/วงกลม) ใช้กับแถบเลือดและวงเตือนโจมตี ไม่ต้องมีไฟล์รูป
public static class RuntimeSprites
{
    private static Sprite square;
    private static Sprite circle;

    // กว้าง 1 หน่วย pivot ซ้าย-กลาง: ปรับ scale.x เพื่อย่อแถบจากขวาไปซ้ายได้
    public static Sprite Square
    {
        get
        {
            if (square == null)
            {
                Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                tex.SetPixel(0, 0, Color.white);
                tex.Apply();
                tex.filterMode = FilterMode.Point;
                square = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0f, 0.5f), 1f);
            }
            return square;
        }
    }

    // เส้นผ่านศูนย์กลาง 1 หน่วย pivot กลาง: ตั้ง localScale = เส้นผ่านศูนย์กลางที่ต้องการ
    public static Sprite Circle
    {
        get
        {
            if (circle == null)
            {
                const int size = 128;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                tex.wrapMode = TextureWrapMode.Clamp;
                float radius = size * 0.5f;
                Color[] pixels = new Color[size * size];
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + 0.5f - radius;
                        float dy = y + 0.5f - radius;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        pixels[y * size + x] = new Color(1f, 1f, 1f, Mathf.Clamp01(radius - dist));
                    }
                }
                tex.SetPixels(pixels);
                tex.Apply();
                circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            }
            return circle;
        }
    }
}
