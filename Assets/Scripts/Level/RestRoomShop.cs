using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class RestRoomShop : HubStation
{
    float until;
    string message;
    protected override string Hint => Time.time < until ? message : RestHall.Power >= 10
        ? "Trượng đã đạt cấp tối đa" : $"{Key} Nâng trượng  ·  {RestHall.Price} vàng";

    protected override void Use()
    {
        if (!Hero || Time.time < until) return;
        message = RestHall.UpgradeStaff(Hero.GetComponent<PlayerInventory>());
        until = Time.time + 1.2f;
    }
}
