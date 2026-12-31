using DungeonDACN.Inventory;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class RestRoomShop : HubStation
{
    public enum Service { Items, Dash, Vitality }
    [Header("Loai nang cap")]
    public Service service;
    int choice;
    float until;
    string message;
    BagItemInstance Selected
    {
        get
        {
            var grid = GridInventoryManager.Instance;
            return grid && choice > 0 && choice <= grid.AllItems.Count ? grid.AllItems[choice - 1] : null;
        }
    }

    protected override string Hint
    {
        get
        {
            if (Time.time < until) return message;
            var hub = HubProgressionManager.Instance;
            if (!hub) return "";
            if (service != Service.Items)
            {
                bool dash = service == Service.Dash;
                int level = dash ? hub.DashLevel : hub.Vitality;
                int price = dash ? hub.DashPrice : hub.VitalityPrice;
                return level >= 5 ? "Tối đa  ·  5/5" : $"{Key} Cấp {level}/5  ·  {price} vàng";
            }
            var item = Selected;
            bool full = item != null ? item.Level >= BagItemInstance.MaxLevel : RestHall.Power >= 10;
            return "Q/R chọn  ·  " + (full ? "Tối đa" : $"{Key} {(item?.UpgradeCost ?? RestHall.Price)} vàng");
        }
    }

    protected override void Update()
    {
        if (service == Service.Items && Hero && Time.timeScale > 0 && !GridInventoryUI.BlocksInput)
        {
            var grid = GridInventoryManager.Instance;
            var kb = Keyboard.current;
            if (kb != null && grid)
            {
                int step = kb.qKey.wasPressedThisFrame ? -1 : kb.rKey.wasPressedThisFrame ? 1 : 0;
                if (step != 0)
                {
                    int n = grid.AllItems.Count + 1;
                    choice = (choice + step + n) % n;
                    until = 0;
                }
            }
        }
        base.Update();
        if (!title || service != Service.Items) return;
        var selected = Selected;
        title.text = !Hero ? "XƯỞNG VẬT PHẨM" : selected == null ? $"Trượng phép +{RestHall.Power}" :
            selected.Name + (selected.IsInBag ? "  ·  Đeo" : "  ·  Kho");
        title.color = Hero && selected != null ? InventoryBalance.ColorFor(selected.Def.Grade) : new Color32(255,209,128,255);
    }

    protected override void Use()
    {
        if (!Hero || Time.time < until) return;
        var wallet = Hero.GetComponent<PlayerInventory>();
        var hub = HubProgressionManager.Instance;
        if (!wallet || !hub) return;
        if (service != Service.Items) message = hub.Train(Hero, service == Service.Dash);
        else if (Selected is BagItemInstance item) message = GridInventoryManager.Instance.Upgrade(item, wallet);
        else message = RestHall.UpgradeStaff(wallet);
        until = Time.time + 1.2f;
    }
}
