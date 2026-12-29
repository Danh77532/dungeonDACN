using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInputReader : MonoBehaviour
{
    static int interactionFrame = -1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetInteraction() => interactionFrame = -1;

    internal static bool TryInteract(bool inHall = false)
    {
        if (interactionFrame == Time.frameCount || inHall != RestHall.Active ||
            DungeonDACN.Inventory.GridInventoryUI.BlocksInput ||
            DungeonDACN.UI.MainMenuUI.Instance?.IsOpen == true ||
            GameManager.Instance?.IsPausedOrEnded == true) return false;
        bool pressed = Keyboard.current?.eKey.wasPressedThisFrame == true ||
                       Gamepad.current?.buttonNorth.wasPressedThisFrame == true;
        if (pressed) interactionFrame = Time.frameCount;
        return pressed;
    }

    public float Move { get; private set; }
    public event Action JumpPressed;
    public event Action JumpReleased;
    public event Action AttackPressed;
    public event Action DashPressed;
    public event Action InteractPressed;

    InputAction _move, _jump, _attack, _dash, _interact;

    void Awake()
    {
        _move = new InputAction("Move", InputActionType.Value);
        _move.AddCompositeBinding("1DAxis")
             .With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
        _move.AddCompositeBinding("1DAxis")
             .With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
        _move.AddBinding("<Gamepad>/leftStick/x");

        _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
        _jump.AddBinding("<Gamepad>/buttonSouth");

        _attack = new InputAction("Attack", InputActionType.Button, "<Keyboard>/j");
        _attack.AddBinding("<Mouse>/leftButton");
        _attack.AddBinding("<Gamepad>/buttonWest");

        _dash = new InputAction("Dash", InputActionType.Button, "<Keyboard>/leftShift");
        _dash.AddBinding("<Keyboard>/k");
        _dash.AddBinding("<Keyboard>/l");
        _dash.AddBinding("<Mouse>/rightButton");
        _dash.AddBinding("<Gamepad>/buttonEast");

        _interact = new InputAction("Interact", InputActionType.Button, "<Keyboard>/e");
        _interact.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnEnable()
    {
        _move.Enable(); _jump.Enable(); _attack.Enable(); _dash.Enable(); _interact.Enable();
        _jump.performed += OnJumpPerformed;
        _jump.canceled += OnJumpCanceled;
        _attack.performed += OnAttackPerformed;
        _dash.performed += OnDashPerformed;
        _interact.performed += OnInteractPerformed;
    }

    void OnDisable()
    {
        _jump.performed -= OnJumpPerformed;
        _jump.canceled -= OnJumpCanceled;
        _attack.performed -= OnAttackPerformed;
        _dash.performed -= OnDashPerformed;
        _interact.performed -= OnInteractPerformed;
        _move.Disable(); _jump.Disable(); _attack.Disable(); _dash.Disable(); _interact.Disable();
    }
    void OnJumpCanceled(InputAction.CallbackContext _) => JumpReleased?.Invoke();
    int attackFrame = -1;
    void OnAttackPerformed(InputAction.CallbackContext _) => RequestAttack();

    void OnJumpPerformed(InputAction.CallbackContext _)
    {
        // Xu ly tut san truoc khi gui lenh nhay cho PlayerMovement.
        if (TryGetComponent(out OneWayDropThrough drop) && drop.TryConsumeJump()) return;
        JumpPressed?.Invoke();
    }
    void OnJumpCanceled(InputAction.CallbackContext _) => JumpReleased?.Invoke();
    int attackFrame = -1;
    void OnAttackPerformed(InputAction.CallbackContext _) => RequestAttack();

    void RequestAttack()
    {
        if (attackFrame == Time.frameCount) return;
        attackFrame = Time.frameCount;
        AttackPressed?.Invoke();
    }
    void OnDashPerformed(InputAction.CallbackContext _) => DashPressed?.Invoke();
    void OnInteractPerformed(InputAction.CallbackContext _) => InteractPressed?.Invoke();

    void Update()
    {
        Move = _move.ReadValue<float>();
        // Nhan phim J ca khi thiet bi tro choi dang chiem quyen dieu khien hanh dong.
        if (Keyboard.current != null && Keyboard.current.jKey.wasPressedThisFrame &&
            (gameObject.scene.name == "Level_01_GOTY" || gameObject.scene.name == MainMenuManager.Tower)) RequestAttack();
    }
}
