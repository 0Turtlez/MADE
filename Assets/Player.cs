using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Metadata.Ecma335;
using UnityEngine;
using UnityEngine.Serialization;

public class Player : MonoBehaviour
{
    // Config
    private const float MaxSpeed = 5f; 
    private const float MoveAcceleration = 13f;
    private const float MoveDeceleration = 30f;
    private const float JumpPower = 5f;
    private const float CoyoteGraceDuration = 0.18f; // 100 ms
    [SerializeField] private float lowJumpGravityMultiplier = 3f; // Extra gravity applied when jump is released early
    [SerializeField] private float jumpBufferDuration = 0.15f; // 150 ms window
    
    [SerializeField] private CameraController camera;
    [SerializeField] private float groundSnapDistance = 0.4f;
    [SerializeField] private float groundSnapForce = 20f;
    
    private Player_Input _input;
    private Rigidbody _rb;
    
    
    

    private Vector2 _inputDir;
    private Vector3 _targetVelocity =  Vector3.zero;
    private Vector3 _currentVelocity = Vector3.zero;
    private Vector3 _groundNormal =  Vector3.up;
    
    private HashSet<GameObject> _groundableObjects = new HashSet<GameObject>();
    private float _lastGroundedTime = float.NegativeInfinity;
    private float _lastJumpPressedTime = float.NegativeInfinity;
    private bool _isJumping = false;
    
    private bool IsGrounded => _groundableObjects.Count > 0;
    private bool InCoyoteGrace => Time.time - _lastGroundedTime <= CoyoteGraceDuration;
    private bool IsMoving => _targetVelocity.sqrMagnitude > 0.001f;
    private bool HasBufferedJump => Time.time - _lastJumpPressedTime <= jumpBufferDuration;
    
    void Start()
    {
        _input = new Player_Input();
        _input.Player.Enable();
        _rb = GetComponent<Rigidbody>();
    }
    
    private void Update()
    {
        _inputDir = _input.Player.Movement.ReadValue<Vector2>().normalized;

        if (_input.Player.Jump.WasPressedThisFrame())
            _lastJumpPressedTime = Time.time;
        
        if (IsGrounded)
            _lastGroundedTime = Time.time;
       
    }
    
    // Physics Based updates
    void FixedUpdate()
    {
        if (_isJumping && _rb.linearVelocity.y <= 0.01f)
            _isJumping = false;
        
        Vector3 camForward = 
            Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up).normalized;
        Vector3 camRight =
            Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
        
        Vector3 rawMove = 
            (camForward * _inputDir.y) + (camRight * _inputDir.x);
        
        // Slope Correction (when grounded and not jumping)
        if (IsGrounded && !_isJumping && rawMove.magnitude > 0.001f) 
            rawMove = Vector3.ProjectOnPlane(rawMove, _groundNormal).normalized;
        
        
        _targetVelocity = rawMove * MaxSpeed;


        // Runs Jump
        if (HasBufferedJump)
            _Jump();
        
        // If moving upward and the jump button is NOT held, pull down faster
        if (_rb.linearVelocity.y > 0f && !_input.Player.Jump.IsPressed())
        {
            _rb.AddForce(Physics.gravity * (lowJumpGravityMultiplier - 1f), ForceMode.Acceleration);
        }
        
        // Cancel out slope momentum
        if (!_isJumping)
        {
            _HandleGroundSticking();
        }
        _Move();
    }

    private void _HandleGroundSticking()
    {
        bool hasGroundBelow = HasGroundBelow(out RaycastHit hit);
        if (IsGrounded || hasGroundBelow)
        {
            if (IsGrounded && !IsMoving)
            {
                _rb.useGravity = false;
                return;
            }
            
            Vector3 velocity = _rb.linearVelocity;
            if (velocity.y > 0f)
            {
                velocity.y = 0f;
                _rb.linearVelocity = velocity;
            }
            // Keep attached to descending/transitioning ground
            Vector3 snapDir = hasGroundBelow
                ? -hit.normal
                : -_groundNormal;
            _rb.AddForce(snapDir * groundSnapForce, ForceMode.Acceleration);
            _rb.useGravity = true;
        }
        else
        {
            _rb.useGravity = !InCoyoteGrace;
        }
    }
    private void _Move()
    {
        // When grounded, stationary, and not jumping: freeze velocity entirely
        if (IsGrounded && !_isJumping && !IsMoving)
        {
            _currentVelocity = Vector3.zero;
            _rb.linearVelocity = Vector3.zero;
            return;
        }
        
        // Horizontal Motion
        float accel = _targetVelocity.x != 0 || _targetVelocity.z != 0 
            ? MoveAcceleration 
            : MoveDeceleration;
        
        Vector3 moveVel = 
            Vector3.MoveTowards(_currentVelocity, _targetVelocity,Time.fixedDeltaTime * accel);

        // Slope momentum dampening
        float yVel = _rb.linearVelocity.y;
        if (!_isJumping && yVel > 0f)
            yVel = 0f;
        
        // Load Movement into RB
        _currentVelocity = new Vector3(moveVel.x, yVel, moveVel.z);
        _rb.linearVelocity = _currentVelocity;
    }
    
    
    private void _Jump()
    {
        if (!IsGrounded && !InCoyoteGrace)
            return;

        // Consume buffer
        _lastJumpPressedTime = float.NegativeInfinity; 
        _lastGroundedTime = float.NegativeInfinity;
        _isJumping = true;
        _rb.useGravity = true;

        Vector3 velocity = _rb.linearVelocity;
        velocity.y = 0f;
        _rb.linearVelocity = velocity;

        _rb.AddForce(Vector3.up * JumpPower, ForceMode.Impulse);
    }
    
    private bool HasGroundBelow(out RaycastHit hit)
    {
        return Physics.Raycast(
            transform.position,
            Vector3.down,
            out hit,
            groundSnapDistance
        ) && hit.normal.y >= 0.7f;
    }
    
    private void OnCollisionEnter(Collision collision)
        => _EvaluateCollision(collision);
    

    private void OnCollisionStay(Collision collision)
        => _EvaluateCollision(collision);
    
    void OnCollisionExit(Collision collision)
    {
        _groundableObjects.Remove(collision.gameObject);
        if (_groundableObjects.Count == 0)
            _groundNormal = Vector3.up;
    }
    
    private void _EvaluateCollision(Collision collision)
    {
        if (!collision.gameObject.CompareTag("Ground")) 
            return;
        
        bool hasValidGroundContact = false;
        
        foreach (ContactPoint contact in collision.contacts)
        {
            if (!(contact.normal.y >= 0.7f)) continue;
            
            hasValidGroundContact = true;
            _groundNormal = contact.normal;
            break;
        }

        if (hasValidGroundContact)
            _groundableObjects.Add(collision.gameObject);
        else
            _groundableObjects.Remove(collision.gameObject);
    }
}
