using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;


public class CameraController : MonoBehaviour
{
    private Player_Input _input;
    private CinemachineCamera _vcam;
    private CinemachineOrbitalFollow _vcamFollow;

    // Higher number = higher sensitivity
    [SerializeField] private int mouseXSensitivity = 300; 
    [SerializeField] private int mouseYSensitivity = 200;
    
    [SerializeField] private int stickXSensitivity = 300;
    [SerializeField] private int stickYSensitivity = 200;
    
    private bool IsInFocus => Application.isFocused && Cursor.lockState == CursorLockMode.Locked;
    
    private void Start()
    {
        _vcam = GetComponent<CinemachineCamera>();
        _vcamFollow = GetComponent<CinemachineOrbitalFollow>();

        SetFocusState(true);
    }
    private void OnEnable()
    {
        _input = new Player_Input();
        _input.Player.Enable();
        _input.Player.CameraMouse.performed += MouseMoved;
    }

    private void OnDisable()
    {
        _input.Player.CameraMouse.performed -= MouseMoved;
        _input.Player.Disable();
        
    }

    private void Update()
    {
        HandleCursorLockToggle();
        StickMoved();
    }
    private void OnApplicationFocus(bool hasFocus)
    {
        SetFocusState(hasFocus);
    }
    
    private void MouseMoved(InputAction.CallbackContext ctx)
    {
        if (!IsInFocus) return;
        
        Vector2 mouseDir = ctx.ReadValue<Vector2>() / 1000f;
        
        _vcamFollow.HorizontalAxis.Value += mouseDir.x * mouseXSensitivity;
        _vcamFollow.VerticalAxis.Value -= mouseDir.y *  mouseYSensitivity;
        
    }
    
    private void StickMoved()
    {
        Vector2 stickDir = _input.Player.CameraStick.ReadValue<Vector2>();

        if (stickDir == Vector2.zero) return;
        
        _vcamFollow.HorizontalAxis.Value += stickDir.x * stickXSensitivity *  Time.deltaTime;
        _vcamFollow.VerticalAxis.Value -= stickDir.y *  stickYSensitivity *   Time.deltaTime;
    }
    
    private void HandleCursorLockToggle()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            SetFocusState(false);
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            SetFocusState(true);
    }

    private void SetFocusState(bool focused)
    {
        Cursor.lockState = focused 
            ? CursorLockMode.Locked 
            : CursorLockMode.None;
        
        Cursor.visible = false;
        
        // Allows for some pretty interesting 
        // if (_vcam)
        //     _vcam.enabled = focused;
    }
}