using UnityEngine;

// Abstract class + ScriptableObject: เก็บข้อมูลพื้นฐานของไอเทมทุกชนิด
// และบังคับให้แต่ละชนิดกำหนดผลลัพธ์ตอนถูกใช้งานเอง (polymorphism ผ่าน ApplyEffect)
public abstract class ItemSO : ScriptableObject
{
    [Header("Basic Item Info")]
    public string itemName = "New Item";
    public Sprite icon;
    [TextArea(2, 3)] public string description;
    [Min(0)] public int value = 10; // ราคาตั้งต้นในร้านค้า (ร้านจะกำหนดราคาเองทับได้)

    // ซ้อนกองเดียวกันในกระเป๋าได้ไหม (ยา = ได้, อุปกรณ์ = ไม่ได้)
    public virtual bool Stackable => true;

    // ใช้ได้ตอนนี้ไหม (เช่น ยาฟื้นเลือดใช้ไม่ได้ตอนเลือดเต็ม จะได้ไม่เสียของเปล่า)
    public virtual bool CanUse(Player player) => true;

    public abstract void ApplyEffect(Player player);
}
