using UnityEngine;

// World pickup: กด E เพื่อเก็บเข้ากระเป๋า (implement IInteractable) แล้วไปกดใช้เองจากกระเป๋า
public class HealthPotion : Identity, IInteractable
{
    [SerializeField] private PotionSO potionData;

    public void Use(Player player)
    {
        if (potionData == null)
        {
            Debug.LogWarning($"{IdentityName} has no PotionSO assigned.");
            return;
        }

        if (player.Inventory.Add(potionData))
        {
            Destroy(gameObject);
        }
    }
}
