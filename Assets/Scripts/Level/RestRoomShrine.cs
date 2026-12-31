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
    }

    protected override string Hint => Time.time < messageUntil
        ? "Đã hồi đầy máu và lưu game" : $"{Key} Hồi máu và lưu game";

    protected override void Use()
    {
        if (Time.time < nextUse || !Hero || !HubProgressionManager.Instance) return;
        Hero.Heal(Hero.MaxHealth);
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
