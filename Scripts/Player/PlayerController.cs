// ============================================================
// PlayerController.cs — First-person movement and mouse look
// WASD, sprint, jump. Drives CharacterController.
// ============================================================

using UnityEngine;
using ZombieApocalypse.Core;
using ZombieApocalypse.Managers;

namespace ZombieApocalypse.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        // ── Inspector ─────────────────────────────────────────
        [Header("Movement")]
        [SerializeField] private float _walkSpeed      = 5f;
        [SerializeField] private float _sprintSpeed    = 9f;
        [SerializeField] private float _jumpHeight     = 1.5f;
        [SerializeField] private float _gravity        = -19.62f;
        [SerializeField] private float _groundDistance = 0.4f;
        [SerializeField] private LayerMask _groundMask;
        [SerializeField] private Transform _groundCheck;

        [Header("Mouse Look")]
        [SerializeField] private Transform _cameraHolder;
        [SerializeField] private float _mouseSensitivity = 2f;
        [SerializeField] private float _verticalClamp    = 80f;

        [Header("Audio")]
        [SerializeField] private float _footstepInterval  = 0.5f;
        [SerializeField] private float _sprintFootstepMul = 0.7f;  // shorter interval when sprinting

        // ── Private ───────────────────────────────────────────
        private CharacterController _cc;
        private Vector3  _velocity;
        private float    _xRotation       = 0f;
        private bool     _isGrounded;
        private bool     _isSprinting;
        private float    _nextFootstep    = 0f;
        private PlayerState _state        = PlayerState.Idle;

        // ── Lifecycle ─────────────────────────────────────────
        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            LoadSensitivity();
        }

        private void Start()
        {
            LockCursor(true);
            GameEvents.OnGamePaused  += OnPaused;
            GameEvents.OnGameResumed += OnResumed;
            GameEvents.OnPlayerDied  += OnDied;
        }

        private void OnDestroy()
        {
            GameEvents.OnGamePaused  -= OnPaused;
            GameEvents.OnGameResumed -= OnResumed;
            GameEvents.OnPlayerDied  -= OnDied;
        }

        private void Update()
        {
            if (!GameManager.Instance.IsPlaying) return;

            HandleGroundCheck();
            HandleMouseLook();
            HandleMovement();
            HandleFootsteps();
        }

        // ── Public API ───────────────────────────────────────
        public bool  IsGrounded  => _isGrounded;
        public bool  IsSprinting => _isSprinting;
        public float CurrentSpeed => _isSprinting ? _sprintSpeed : _walkSpeed;

        public void SetSensitivity(float value) => _mouseSensitivity = value;

        // ── Phase 2: Skill System Extension ──────────────────

        private float _sprintBonus = 0f;

        /// <summary>Called by SkillSystem when sprint skill level changes.</summary>
        public void SetSprintBonus(float bonus)
        {
            _sprintBonus = bonus;
            // _sprintSpeed stays as base; effective sprint = _sprintSpeed + _sprintBonus
        }

        private float EffectiveSprintSpeed => _sprintSpeed + _sprintBonus;



        // ── Ground Check ─────────────────────────────────────
        private void HandleGroundCheck()
        {
            _isGrounded = Physics.CheckSphere(_groundCheck.position, _groundDistance, _groundMask);
            if (_isGrounded && _velocity.y < 0f)
                _velocity.y = -2f;   // snap to ground
        }

        // ── Mouse Look ────────────────────────────────────────
        private void HandleMouseLook()
        {
            float mouseX = Input.GetAxisRaw("Mouse X") * _mouseSensitivity;
            float mouseY = Input.GetAxisRaw("Mouse Y") * _mouseSensitivity;

            _xRotation  -= mouseY;
            _xRotation   = Mathf.Clamp(_xRotation, -_verticalClamp, _verticalClamp);

            _cameraHolder.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }

        // ── Movement ──────────────────────────────────────────
        private void HandleMovement()
        {
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            _isSprinting = Input.GetKey(KeyCode.LeftShift) && v > 0f && _isGrounded;
            float speed  = _isSprinting ? EffectiveSprintSpeed : _walkSpeed;

            Vector3 move = (transform.right * h + transform.forward * v).normalized;
            _cc.Move(move * speed * Time.deltaTime);

            // Jump
            if (Input.GetButtonDown("Jump") && _isGrounded)
            {
                _velocity.y = Mathf.Sqrt(_jumpHeight * -2f * _gravity);
            }

            // Gravity
            _velocity.y += _gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);

            // State tracking
            PlayerState newState = PlayerState.Idle;
            if (!_isGrounded)                        newState = PlayerState.Jumping;
            else if (move.magnitude > 0.1f)
                newState = _isSprinting ? PlayerState.Sprinting : PlayerState.Walking;

            if (newState != _state)
            {
                _state = newState;
                GameEvents.PublishPlayerStateChanged(_state);
            }
        }

        // ── Footsteps ─────────────────────────────────────────
        private void HandleFootsteps()
        {
            if (!_isGrounded) return;

            Vector3 flatVel = new Vector3(_cc.velocity.x, 0f, _cc.velocity.z);
            if (flatVel.magnitude < 0.5f) return;

            float interval = _footstepInterval;
            if (_isSprinting) interval *= _sprintFootstepMul;

            if (Time.time >= _nextFootstep)
            {
                _nextFootstep = Time.time + interval;
                GameEvents.PublishAudioEvent(AudioEventType.FootstepConcrete, transform.position);
            }
        }

        // ── Event Handlers ────────────────────────────────────
        private void OnPaused()  => LockCursor(false);
        private void OnResumed() => LockCursor(true);
        private void OnDied()
        {
            LockCursor(false);
            enabled = false;
        }

        // ── Helpers ──────────────────────────────────────────
        private void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible   = !locked;
        }

        private void LoadSensitivity()
        {
            var settings = SaveManager.Instance?.GetSettings();
            if (settings != null)
                _mouseSensitivity = settings.MouseSensitivity;
        }
    }
}
