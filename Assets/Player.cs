using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using UnityEngine;
using UnityEngine.Serialization;

public class Player : MonoBehaviour
{
    private const int MaxSpeed = 5; // meters / sec
    private const int MoveAcceleration = 13; // 13 meter / sec^2
    private const int MoveDeceleration = 30; // 30 meter / sec^2
    
    private const int JumpPower = 5; 
    private const int JumpFloat = 300; // 300 ms 
    private const int CoyoteJumpGrace = 300; // 300 ms 
    
    
    
    private Player_Input _input;
    private Rigidbody _rb;
    [SerializeField] private CameraController camera;
    
    private Vector3 _targetVelocity =  Vector3.zero;
    private Vector3 _currentVelocity = Vector3.zero;
    private bool _isJumping = false;
    private bool _jumpQueued = false;
    private bool _isGrounded = false;
    
    
    
    ContactPoint[] _contacts;
    
    private HashSet<GameObject> _groundableObjects = new HashSet<GameObject>();
    private Vector3 _groundNormal = Vector3.up;
    
    // Input events
    private Vector2 _inputDir;
    void Start()
    {
        _input = new Player_Input();
        _input.Player.Enable();
        
        _rb = GetComponent<Rigidbody>();
    }
    
    private void _Jump()
    {
        // If not grounded then simply return 
        if (!_isGrounded) return;
        
        _isJumping = true;
        _rb.AddForce(Vector3.up * JumpPower, ForceMode.Impulse);
    }
    
    
    private void _Move()
    {
        // Horizontal Motion
        int moveAccel = _targetVelocity.x != 0 || _targetVelocity.z != 0 ? 
            MoveAcceleration : MoveDeceleration;
        
        Vector3 moveVel = 
            Vector3.MoveTowards(_currentVelocity, _targetVelocity,Time.deltaTime * moveAccel);

        // Slope momentum dampening
        float yVel = _rb.linearVelocity.y;
        if (_isGrounded && !_isJumping && _targetVelocity == Vector3.zero && yVel > 0)
        {
            yVel = 0f;
        }
        // Load Movement into RB
        _currentVelocity = new Vector3(moveVel.x, yVel, moveVel.z);
        _rb.linearVelocity = _currentVelocity;

    }
    
    // Physics Based updates
    void FixedUpdate()
    {
        if (_isJumping && _rb.linearVelocity.y <= 0.01f)
        {
            _isJumping = false;
        }
        
        // This Works, but I think i cna simplify it
        Vector2 cameraForward = 
            new Vector2(camera.transform.forward.x, camera.transform.forward.z);
        Vector3 cameraRight = 
            new Vector2(camera.transform.right.x, camera.transform.right.z);
        
        cameraForward.Normalize();
        cameraRight.Normalize();
        
        Vector2 adjustedForwardDir = 
            new Vector2(_inputDir.y * cameraForward.x, _inputDir.y * cameraForward.y);
        Vector2 adjustedRightDir = 
            new Vector2(_inputDir.x * cameraRight.x, _inputDir.x * cameraRight.y);
        
        Vector2 adjustedInputDir = 
            adjustedForwardDir + adjustedRightDir;
        
        Vector3 rawMove = 
            new Vector3(adjustedInputDir.x, 0f, adjustedInputDir.y);
        
        // Slope Correction (when grounded and not jumping)
        if (_isGrounded && !_isJumping && rawMove.magnitude > 0.001f) 
            rawMove = Vector3.ProjectOnPlane(rawMove, _groundNormal).normalized;
        

        // Ground Snap (when not jumping)
        if (_isGrounded && !_isJumping) 
            _rb.AddForce(Vector3.down * 5f, ForceMode.Acceleration);
        
        _targetVelocity = rawMove * MaxSpeed;


        if (_jumpQueued)
        {
            _Jump();
            _jumpQueued = false;
        }
        
        _Move();
   
    }

    
    private void Update()
    {
        _inputDir = _input.Player.Movement.ReadValue<Vector2>().normalized;
        bool isJumpPressed = _input.Player.Jump.WasPressedThisFrame();

        if (isJumpPressed)
        {
            _jumpQueued = true;
        }
        _isGrounded = _groundableObjects.Count > 0;
    }

    private void OnCollisionEnter(Collision collision)
    {
        _EvaluateCollision(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        _EvaluateCollision(collision);
    }

    private void _EvaluateCollision(Collision collision)
    {
        if(!collision.gameObject.CompareTag("Ground")) return;
        bool hasValidGroundContact = false;
        foreach (var contact in collision.contacts)
        {
            if (contact.normal.y >= 0.7f)
            {
                hasValidGroundContact = true;
                _groundNormal = contact.normal;
                break;
            }
        }

        if (hasValidGroundContact)
        {
            _groundableObjects.Add(collision.gameObject);
        }
        else
        {
            _groundableObjects.Remove(collision.gameObject);
        }
    }
    
    void OnCollisionExit(Collision collision)
    {
        _groundableObjects.Remove(collision.gameObject);
        if (_groundableObjects.Count == 0)
        {
            _groundNormal = Vector3.up;
        }
    }
}
