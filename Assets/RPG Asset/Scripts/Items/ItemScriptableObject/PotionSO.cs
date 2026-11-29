using UnityEngine;

[CreateAssetMenu(fileName = "NewPotion", menuName = "Item System/Potion")]
public class PotionSO : ItemSO
{
    [Header("Potion Settings")]
    [Tooltip("ฟื้นเลือดกี่เปอร์เซ็นต์ของ HP สูงสุด (25 = ฟื้น 1 ใน 4 ของหลอด)")]
    [Range(1, 100)] public int healPercent = 25;

    // จำนวน HP ที่จะฟื้นจริงของผู้เล่นคนนี้ (ปัดขึ้น และอย่างน้อย 1)
    public int GetHealAmount(Player player)
    {
        return Mathf.Max(1, Mathf.CeilToInt(player.MaxHp * healPercent / 100f));
    }

    public override bool CanUse(Player player) => player.Hp < player.MaxHp;

    public override void ApplyEffect(Player player)
    {
        int amount = GetHealAmount(player);
        player.Heal(amount);
        Debug.Log($"{player.IdentityName} used {itemName} and recovered {healPercent}% ({amount} HP).");
    }
}