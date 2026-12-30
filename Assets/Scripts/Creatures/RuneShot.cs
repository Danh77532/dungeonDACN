using UnityEngine;
using UnityEngine.InputSystem;
using DungeonDACN.Inventory;

[DisallowMultipleComponent,RequireComponent(typeof(PlayerMovement))]
public sealed class RuneShot : MonoBehaviour
{
    [Min(1)] public int damage=16;
    [Min(.12f)] public float cooldown=.65f;
    public Key key=Key.F;
    PlayerMovement motor;
    Health hp;
    float ready;
    internal CreatureArt art;

    void Awake()
    {
        motor=GetComponent<PlayerMovement>();
        hp=GetComponent<Health>();
    }

    void Update()
    {
        if(Keyboard.current?[key].wasPressedThisFrame==true ||
            Gamepad.current?.rightShoulder.wasPressedThisFrame==true) Cast();
    }

    public bool Cast()
    {
        if(!art || Time.time<ready || !motor || !motor.isActiveAndEnabled || motor.IsDashing ||
           !hp || hp.Current<=0 || Time.timeScale==0 || GridInventoryUI.BlocksInput ||
           DungeonDACN.UI.MainMenuUI.Instance?.IsOpen==true || GameManager.Instance?.IsPausedOrEnded==true) return false;

        ready=Time.time+cooldown;
        Vector2 p=transform.position;
        int face=motor.FacingDirection;
        Vector2 aim=Vector2.right*face;
        float best=11.5f;
        foreach(var col in Physics2D.OverlapCircleAll(p,11,LayerMask.GetMask("Enemy")))
        {
            if(col.isTrigger || !col.TryGetComponent(out Health h) || h.Current<=0)continue;
            Vector2 v=(Vector2)col.bounds.center-p;
            float distance=v.magnitude;
            if(v.x*face<0 || Mathf.Abs(v.y)>3 || distance>=best || CreatureEnemy.Blocked(p,v))continue;
            best=distance;
            aim=v.normalized;
        }
        CreatureEffect.Shot(art,CreatureFx.Bolt,p,aim*16,null,damage,.22f,.78f);
        CreatureEffect.Flash(art,p+aim*.5f,Color.cyan,.64f);
        return true;
    }
}
