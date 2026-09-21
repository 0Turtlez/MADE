using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;


public class CameraController : MonoBehaviour
{
    private Player_Input _input;
    private CinemachineCamera _vcam;
    private CinemachineOrbitalFollow _vcamFollow;

    // Higher number = higher sensitivity
    [SerializeField] private int _mouseXSensitivity = 1; 
    [SerializeField] private int _mouseYSensitivity = 1;
    
    [SerializeField] private int _stickXSensitivity = 1;
    [SerializeField] private int _stickYSensitivity = 1;
    
    private void Start()
    {
        _vcam = GetComponent<CinemachineCamera>();
        _vcamFollow = GetComponent<CinemachineOrbitalFollow>();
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
        StickMoved();
    }
    
    private void MouseMoved(InputAction.CallbackContext ctx)
    {
        Vector2 mouseDir = ctx.ReadValue<Vector2>() / 1000f;
        
        _vcamFollow.HorizontalAxis.Value += mouseDir.x * _mouseXSensitivity;
        _vcamFollow.VerticalAxis.Value -= mouseDir.y *  _mouseYSensitivity;
        
    }
    
    private void StickMoved()
    {
        Vector2 stickDir = _input.Player.CameraStick.ReadValue<Vector2>();

        if (stickDir == Vector2.zero) return;
        
        _vcamFollow.HorizontalAxis.Value += stickDir.x * _stickXSensitivity *  Time.deltaTime;
        _vcamFollow.VerticalAxis.Value -= stickDir.y *  _stickYSensitivity *   Time.deltaTime;
    }
}


// TODO:
// - Variable jump
// - Cyotoe time
// - Wall stickyness