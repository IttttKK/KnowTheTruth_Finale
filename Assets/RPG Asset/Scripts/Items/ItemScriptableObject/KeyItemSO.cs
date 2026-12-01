using UnityEngine;

// ไอเทมกุญแจ: เก็บไว้ในกระเป๋า ใช้กับ LockedDoor ที่ตั้ง Required Key เป็นไฟล์นี้
// สร้างจาก Create > Item System > Key แล้วใส่ในหีบ/ร้านค้า/ดรอปจากบอส ได้เหมือนไอเทมอื่น
// อย่าลืมกด Auto Fill ใน GameDatabase เพื่อให้เซฟ/โหลดกุญแจได้
[CreateAssetMenu(fileName = "NewKey", menuName = "Item System/Key")]
public class KeyItemSO : ItemSO
{
    [Tooltip("ซ้อนในช่องเดียวกันได้ไหม (กุญแจชนิดเดียวกันหลายดอก)")]
    [SerializeField] private bool stackable = true;

    public override bool Stackable => stackable;

    // กดใช้จากกระเป๋าไม่ได้ (ใช้โดยการเดินไปกด E ที่ประตู)
    public override bool CanUse(Player player) => false;

    public override void ApplyEffect(Player player) { }
}
