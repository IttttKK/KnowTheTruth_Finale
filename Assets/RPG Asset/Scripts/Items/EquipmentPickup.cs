using UnityEngine;

// World pickup: กด E เพื่อเก็บเข้ากระเป๋า (implement IInteractable) แล้วไปกด Equip เองจากกระเป๋า
public class EquipmentPickup : Identity, IInteractable
{
    [SerializeField] private EquipmentSO equipmentData;

    public void Use(Player player)
    {
        if (equipmentData == null)
        {
            Debug.LogWarning($"{IdentityName} has no EquipmentSO assigned.");
            return;
        }

        if (player.Inventory.Add(equipmentData))
        {
            Destroy(gameObject);
        }
    }
}
