using UnityEngine;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(BoxCollider2D))]
public sealed class RestRoomShrine : HubStation
{
    [Header("Anh sang hoi phuc")]
    public Light2D shrineLight;
    public ParticleSystem burst;
    float nextUse, messageUntil, normalIntensity;

    protected override void Start()
    {
        base.Start();
        if (shrineLight) normalIntensity = shrineLight.intensity;
        var hub = HubProgressionManager.Instance;
        if (hub && title && transform.Find("Bang ten"))
        {
            int next = hub.NextObjective;
            var guide = Instantiate(title, transform);
            guide.name = "Huong dan tu diem xuat phat";
            guide.transform.localPosition = new Vector3(0, 5.96f);
            guide.rectTransform.sizeDelta = new Vector2(4.85f, .68f);
            guide.fontSizeMax = 3.1f;
            string side = next <= 2 ? "Trái" : "Phải";
            guide.text = hub.Finished ? "← Lượt mới   ·   Vượt Tháp →" :
                $"{side}  ·  Màn {hub.Step}/{hub.Total}  ·  {hub.PortalTarget(next).displayName}";
        }
    }

    protected override string Hint => Time.time < messageUntil
        ? "Da nghi ngoi va luu tien do" : $"{Key} Hoi mau va luu";

    protected override void Use()
    {
        if (Time.time < nextUse || !Hero || !HubProgressionManager.Instance) return;
        Hero.Heal(Hero.MaxHealth);
        PlayerPotions.Refill(Hero);
        if (!HubProgressionManager.Instance.SaveRoom(Hero)) return;
        nextUse = Time.time + 1f;
        messageUntil = Time.time + 2f;
        if (burst) burst.Play();
        if (shrineLight)
        {
            shrineLight.enabled = true;
            shrineLight.intensity = normalIntensity + 2.5f;
        }
    }

    protected override void Update()
    {
        base.Update();
        if (shrineLight && shrineLight.intensity > normalIntensity)
            shrineLight.intensity = Mathf.MoveTowards(shrineLight.intensity, normalIntensity, 3 * Time.deltaTime);
    }
}
