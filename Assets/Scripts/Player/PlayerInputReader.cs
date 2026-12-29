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
        bool pressed = GameSettings.WasPressedThisFrame(GameSettings.Interact) ||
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
        BuildActions();
    }

    void BuildActions()
    {
        _move?.Dispose(); _jump?.Dispose(); _attack?.Dispose(); _dash?.Dispose(); _interact?.Dispose();

        _move = new InputAction("Move", InputActionType.Value);
        _move.AddCompositeBinding("1DAxis")
             .With("Negative", GameSettings.GetBindingPath(GameSettings.MoveLeft))
             .With("Positive", GameSettings.GetBindingPath(GameSettings.MoveRight));
        _move.AddCompositeBinding("1DAxis")
             .With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
        _move.AddBinding("<Gamepad>/leftStick/x");

        _jump = new InputAction("Jump", InputActionType.Button, GameSettings.GetBindingPath(GameSettings.Jump));
        _jump.AddBinding("<Gamepad>/buttonSouth");

        _attack = new InputAction("Attack", InputActionType.Button, GameSettings.GetBindingPath(GameSettings.Attack));
        _attack.AddBinding("<Mouse>/leftButton");
        _attack.AddBinding("<Gamepad>/buttonWest");

        _dash = new InputAction("Dash", InputActionType.Button, GameSettings.GetBindingPath(GameSettings.Dash));
        _dash.AddBinding("<Keyboard>/k");
        _dash.AddBinding("<Keyboard>/l");
        _dash.AddBinding("<Mouse>/rightButton");
        _dash.AddBinding("<Gamepad>/buttonEast");

        _interact = new InputAction("Interact", InputActionType.Button, GameSettings.GetBindingPath(GameSettings.Interact));
        _interact.AddBinding("<Gamepad>/buttonNorth");
    }

    void OnSettingsChanged()
    {
        bool wasEnabled = enabled;
        if (wasEnabled) UnbindActions();
        BuildActions();
        if (wasEnabled) BindActions();
    }

    void BindActions()
    {
        _move.Enable(); _jump.Enable(); _attack.Enable(); _dash.Enable(); _interact.Enable();
        _jump.performed += OnJumpPerformed;
        _jump.canceled += OnJumpCanceled;
        _attack.performed += OnAttackPerformed;
        _dash.performed += OnDashPerformed;
        _interact.performed += OnInteractPerformed;
    }

    void UnbindActions()
    {
        if (_jump != null) { _jump.performed -= OnJumpPerformed; _jump.canceled -= OnJumpCanceled; }
        if (_attack != null) _attack.performed -= OnAttackPerformed;
        if (_dash != null) _dash.performed -= OnDashPerformed;
        if (_interact != null) _interact.performed -= OnInteractPerformed;
        _move?.Disable(); _jump?.Disable(); _attack?.Disable(); _dash?.Disable(); _interact?.Disable();
    }

    void OnEnable()
    {
        GameSettings.SettingsChanged += OnSettingsChanged;
        BindActions();
    }

    void OnDisable()
    {
        GameSettings.SettingsChanged -= OnSettingsChanged;
        UnbindActions();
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
        // Nhan phim tan cong ca khi thiet bi tro choi dang chiem quyen dieu khien hanh dong.
        if (GameSettings.WasPressedThisFrame(GameSettings.Attack) &&
            (gameObject.scene.name == "Level_01_GOTY" || gameObject.scene.name == MainMenuManager.Tower)) RequestAttack();
    }
}
