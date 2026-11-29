using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Workaholic.Dream
{
    [RequireComponent(typeof(CharacterController))]
    public class DreamPlayerController : MonoBehaviour
    {
        [Header("Lane Settings")]
        [Tooltip("Lane X positions: Left (-2.5), Middle (0), Right (2.5)")]
        [SerializeField] private float laneOffset = 2.5f;
        [SerializeField] private float laneSwitchSpeed = 16f;
        [SerializeField] private float tiltAngle = 18f;
        [SerializeField] private float tiltSpeed = 12f;

        [Header("Forward Speed")]
        [SerializeField] private float startSpeed = 14f;
        [SerializeField] private float maxSpeed = 30f;
        [SerializeField] private float speedIncreaseRate = 0.15f; // Speed increases per second
        [SerializeField] private float nitroSpeedMultiplier = 1.7f;

        [Header("Jump & Slide")]
        [SerializeField] private float jumpForce = 9.5f;
        [SerializeField] private float gravity = -26f;
        [SerializeField] private float fastFallMultiplier = 1.8f;
        [SerializeField] private float slideDuration = 0.75f;

        [Header("Model & Visuals")]
        [SerializeField] private Transform bikeVisual;
        [SerializeField] private Transform riderVisual;
        [SerializeField] private GameObject shieldVfx;
        [SerializeField] private GameObject nitroVfx;
        [SerializeField] private ParticleSystem sparkVfx;

        [Header("Audio")]
        [SerializeField] private AudioSource engineAudio;
        [SerializeField] private AudioSource sfxAudio;
        [SerializeField] private AudioClip jumpSound;
        [SerializeField] private AudioClip slideSound;
        [SerializeField] private AudioClip crashSound;
        [SerializeField] private AudioClip coinSound;
        [SerializeField] private AudioClip powerUpSound;
        [SerializeField] private AudioClip nitroSound;

        // Current state
        public int CurrentLane { get; private set; } = 1; // 0 = Left, 1 = Middle, 2 = Right
        public float CurrentSpeed { get; private set; }
        public bool IsGrounded => _characterController.isGrounded;
        public bool IsSliding { get; private set; }
        public bool IsNitroActive { get; private set; }
        public bool HasShield { get; private set; }
        public bool IsMagnetActive { get; private set; }
        public bool IsDead { get; private set; }

        private CharacterController _characterController;
        private Vector3 _velocity;
        private float _targetX;
        private float _currentTilt;
        private float _slideTimer;
        private float _nitroTimer;
        private float _magnetTimer;
        private float _jumpBufferTimer;
        private float _coyoteTimer;
        private bool _wasGrounded;
        private float _landingSquash = 1f;
        private float _originalControllerHeight;
        private Vector3 _originalControllerCenter;

        // Swipe input tracking
        private Vector2 _touchStartPos;
        private bool _isSwiping;
        private const float MIN_SWIPE_DISTANCE = 35f;

        // Events
        public event Action<int> OnCoinCollected;
        public event Action<string, float> OnPowerUpActivated; // name, duration
        public event Action OnPlayerCrashed;

        public void ConfigureComponents(AudioSource engine, AudioSource sfx, AudioClip crash, AudioClip coin, AudioClip powerUp, AudioClip nitro, Transform bike, Transform rider, AudioClip jump = null, AudioClip slide = null)
        {
            engineAudio = engine;
            sfxAudio = sfx;
            crashSound = crash;
            coinSound = coin;
            powerUpSound = powerUp;
            nitroSound = nitro;
            bikeVisual = bike;
            riderVisual = rider;
            if (jump != null) jumpSound = jump;
            if (slide != null) slideSound = slide;
        }

        public void NotifyCoinCollected(int amount = 1)
        {
            if (IsDead) return;
            PlaySfx(coinSound, 0.85f);
            OnCoinCollected?.Invoke(amount);
        }

        private void Awake()
        {
            _characterController = GetComponent<CharacterController>();
            if (_characterController == null) _characterController = gameObject.AddComponent<CharacterController>();
            _originalControllerHeight = _characterController.height;
            _originalControllerCenter = _characterController.center;
            CurrentSpeed = startSpeed;
            _targetX = 0f;
        }

        private void Start()
        {
            EnsurePowerUpVfx();
            if (engineAudio != null && !engineAudio.isPlaying)
            {
                engineAudio.loop = true;
                engineAudio.Play();
            }
        }

        private void EnsurePowerUpVfx()
        {
            Transform parent = bikeVisual != null ? bikeVisual : transform;
            if (shieldVfx == null)
            {
                var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                sphere.name = "ShieldAuraVFX";
                Destroy(sphere.GetComponent<Collider>());
                sphere.transform.SetParent(parent, false);
                sphere.transform.localPosition = new Vector3(0f, 0.9f, 0f);
                sphere.transform.localScale = new Vector3(1.9f, 1.9f, 2.6f);
                var rend = sphere.GetComponent<Renderer>();
                if (rend != null)
                {
                    var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    mat.color = new Color(0.2f, 0.85f, 1f, 0.28f);
                    mat.SetFloat("_Surface", 1f);
                    mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    mat.SetInt("_ZWrite", 0);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    mat.renderQueue = 3000;
                    rend.material = mat;
                }
                sphere.SetActive(false);
                shieldVfx = sphere;
            }

            if (nitroVfx == null)
            {
                var nitroGo = new GameObject("NitroFlameVFX");
                nitroGo.transform.SetParent(parent, false);
                nitroGo.transform.localPosition = new Vector3(0f, 0.4f, -1.1f);
                var ps = nitroGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 0.25f;
                main.startSpeed = 6f;
                main.startSize = 0.45f;
                main.startColor = new Color(1f, 0.45f, 0.1f, 0.95f);
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 15f;
                shape.radius = 0.15f;
                shape.rotation = new Vector3(0f, 180f, 0f);
                nitroGo.SetActive(false);
                nitroVfx = nitroGo;
            }
        }

        public void ResetPlayer(Vector3 startPosition)
        {
            transform.position = startPosition;
            CurrentLane = 1;
            _targetX = 0f;
            CurrentSpeed = startSpeed;
            _velocity = Vector3.zero;
            _currentTilt = 0f;
            IsSliding = false;
            IsNitroActive = false;
            HasShield = false;
            IsMagnetActive = false;
            IsDead = false;

            if (_characterController != null)
            {
                _characterController.height = _originalControllerHeight;
                _characterController.center = _originalControllerCenter;
            }

            if (shieldVfx != null) shieldVfx.SetActive(false);
            if (nitroVfx != null) nitroVfx.SetActive(false);
            if (bikeVisual != null) bikeVisual.localRotation = Quaternion.identity;

            if (engineAudio != null)
            {
                engineAudio.pitch = 1.0f;
                if (!engineAudio.isPlaying) engineAudio.Play();
            }
        }

        private void Update()
        {
            if (IsDead) return;

            HandleInput();
            UpdateSpeed();
            UpdateTimers();
            UpdateSlide();
            ApplyMovement();
            UpdateVisuals();
            UpdateAudio();
        }

        private void HandleInput()
        {
            bool moveLeft = false;
            bool moveRight = false;
            bool jump = false;
            bool slide = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) moveLeft = true;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) moveRight = true;
                if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) jump = true;
                if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) slide = true;
            }

            // Touch / Mouse Swipe
            var touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed)
            {
                Vector2 currentPos = touch.primaryTouch.position.ReadValue();
                if (!_isSwiping)
                {
                    _touchStartPos = currentPos;
                    _isSwiping = true;
                }
                else
                {
                    Vector2 delta = currentPos - _touchStartPos;
                    if (delta.magnitude > MIN_SWIPE_DISTANCE)
                    {
                        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        {
                            if (delta.x > 0) moveRight = true;
                            else moveLeft = true;
                        }
                        else
                        {
                            if (delta.y > 0) jump = true;
                            else slide = true;
                        }
                        _touchStartPos = currentPos; // Reset after detecting swipe
                    }
                }
            }
            else
            {
                // Mouse Drag as fallback for testing in Editor
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    if (mouse.leftButton.wasPressedThisFrame)
                    {
                        _touchStartPos = mouse.position.ReadValue();
                        _isSwiping = true;
                    }
                    else if (mouse.leftButton.isPressed && _isSwiping)
                    {
                        Vector2 currentPos = mouse.position.ReadValue();
                        Vector2 delta = currentPos - _touchStartPos;
                        if (delta.magnitude > MIN_SWIPE_DISTANCE)
                        {
                            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                            {
                                if (delta.x > 0) moveRight = true;
                                else moveLeft = true;
                            }
                            else
                            {
                                if (delta.y > 0) jump = true;
                                else slide = true;
                            }
                            _touchStartPos = currentPos;
                        }
                    }
                    else if (mouse.leftButton.wasReleasedThisFrame)
                    {
                        _isSwiping = false;
                    }
                }
                else
                {
                    _isSwiping = false;
                }
            }
#else
            if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow)) moveLeft = true;
            if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow)) moveRight = true;
            if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.Space)) jump = true;
            if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) slide = true;
#endif

            if (moveLeft) ChangeLane(-1);
            if (moveRight) ChangeLane(1);
            if (jump) _jumpBufferTimer = 0.12f;
            if (slide) Slide();

            if (_characterController.isGrounded)
            {
                if (!_wasGrounded && _velocity.y < -4f)
                {
                    _landingSquash = 0.84f;
                }
                _coyoteTimer = 0.08f;
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - Time.deltaTime);
            }
            _wasGrounded = _characterController.isGrounded;

            if (_jumpBufferTimer > 0f)
            {
                _jumpBufferTimer -= Time.deltaTime;
                if (_coyoteTimer > 0f)
                {
                    Jump();
                    _jumpBufferTimer = 0f;
                    _coyoteTimer = 0f;
                }
            }
        }

        public void ChangeLane(int direction)
        {
            int targetLane = Mathf.Clamp(CurrentLane + direction, 0, 2);
            if (targetLane != CurrentLane)
            {
                CurrentLane = targetLane;
                _targetX = (CurrentLane - 1) * laneOffset;
            }
        }

        private void Jump()
        {
            if (IsSliding)
            {
                IsSliding = false;
                _characterController.height = _originalControllerHeight;
                _characterController.center = _originalControllerCenter;
            }
            _velocity.y = jumpForce;
            PlaySfx(jumpSound);
        }

        private void Slide()
        {
            if (!_characterController.isGrounded)
            {
                // Fast fall down
                _velocity.y = Mathf.Min(_velocity.y, gravity * fastFallMultiplier * 0.5f);
            }

            if (!IsSliding)
            {
                IsSliding = true;
                _slideTimer = slideDuration;
                _characterController.height = _originalControllerHeight * 0.45f;
                _characterController.center = new Vector3(_originalControllerCenter.x, _originalControllerCenter.y * 0.45f, _originalControllerCenter.z);
                PlaySfx(slideSound);
            }
        }

        private void UpdateSlide()
        {
            if (IsSliding)
            {
                _slideTimer -= Time.deltaTime;
                if (_slideTimer <= 0f)
                {
                    IsSliding = false;
                    _characterController.height = _originalControllerHeight;
                    _characterController.center = _originalControllerCenter;
                }
            }
        }

        private void UpdateSpeed()
        {
            if (CurrentSpeed < maxSpeed)
            {
                CurrentSpeed += speedIncreaseRate * Time.deltaTime;
            }
        }

        private void UpdateTimers()
        {
            if (IsNitroActive)
            {
                _nitroTimer -= Time.deltaTime;
                if (_nitroTimer <= 0f)
                {
                    IsNitroActive = false;
                    if (nitroVfx != null) nitroVfx.SetActive(false);
                }
            }

            if (IsMagnetActive)
            {
                _magnetTimer -= Time.deltaTime;
                if (_magnetTimer <= 0f)
                {
                    IsMagnetActive = false;
                }
            }
        }

        private void ApplyMovement()
        {
            // 1. Calculate X movement towards target lane
            float currentX = transform.position.x;
            float newX = Mathf.MoveTowards(currentX, _targetX, laneSwitchSpeed * Time.deltaTime);
            float xDiff = newX - currentX;

            // Calculate tilt angle based on horizontal movement
            float targetTilt = 0f;
            if (Mathf.Abs(_targetX - currentX) > 0.05f)
            {
                targetTilt = (_targetX > currentX) ? -tiltAngle : tiltAngle;
            }
            _currentTilt = Mathf.Lerp(_currentTilt, targetTilt, tiltSpeed * Time.deltaTime);

            // 2. Calculate Y movement (Gravity and Jump)
            if (_characterController.isGrounded && _velocity.y < 0)
            {
                _velocity.y = -2f; // Keep grounded firmly
            }
            else
            {
                float currentGravity = gravity;
                if (_velocity.y < 0)
                {
                    currentGravity *= 1.25f; // Fall faster for snappy arcade feel
                }
                _velocity.y += currentGravity * Time.deltaTime;
            }

            // 3. Calculate Z movement (Forward run)
            float forwardSpeed = CurrentSpeed;
            if (IsNitroActive) forwardSpeed *= nitroSpeedMultiplier;

            Vector3 move = new Vector3(xDiff, _velocity.y * Time.deltaTime, forwardSpeed * Time.deltaTime);
            _characterController.Move(move);
        }

        private void UpdateVisuals()
        {
            if (bikeVisual != null)
            {
                // Tilt bike when turning
                float pitch = 0f;
                if (IsSliding)
                {
                    pitch = 20f; // Tilt down forward when sliding
                }
                else if (!_characterController.isGrounded)
                {
                    pitch = (_velocity.y > 0) ? -12f : 10f; // Pitch up when ascending, down when descending
                }

                bikeVisual.localRotation = Quaternion.Euler(pitch, 0f, _currentTilt);
                _landingSquash = Mathf.Lerp(_landingSquash, 1f, 14f * Time.deltaTime);
                bikeVisual.localScale = new Vector3(1f + (1f - _landingSquash) * 0.35f, _landingSquash, 1f);

                // Lower rider visual during slide
                if (riderVisual != null)
                {
                    float targetRiderY = IsSliding ? -0.35f : 0f;
                    Vector3 riderPos = riderVisual.localPosition;
                    riderPos.y = Mathf.Lerp(riderPos.y, targetRiderY, 15f * Time.deltaTime);
                    riderVisual.localPosition = riderPos;
                }
            }
        }

        private void UpdateAudio()
        {
            if (engineAudio != null)
            {
                float speedRatio = Mathf.Clamp01((CurrentSpeed - startSpeed) / (maxSpeed - startSpeed + 0.01f));
                engineAudio.pitch = Mathf.Lerp(0.9f, 1.4f, speedRatio) * (IsNitroActive ? 1.3f : 1f);
            }
        }

        // ================= Trigger & Collision Handling =================
        private void OnTriggerEnter(Collider other)
        {
            if (IsDead) return;

            // 1. Coins
            var coin = other.GetComponent<DreamCoin>();
            if (coin == null) coin = other.GetComponentInParent<DreamCoin>();
            if (coin != null || other.CompareTag("Coin"))
            {
                if (coin != null) coin.Collect();
                else Destroy(other.gameObject);

                PlaySfx(coinSound);
                OnCoinCollected?.Invoke(1);
                return;
            }

            // 2. Power-ups
            var powerUp = other.GetComponent<DreamPowerUp>();
            if (powerUp == null) powerUp = other.GetComponentInParent<DreamPowerUp>();
            if (powerUp != null)
            {
                powerUp.Collect(this);
                return;
            }

            // 3. Obstacles
            var obstacle = other.GetComponent<DreamObstacle>();
            if (obstacle == null) obstacle = other.GetComponentInParent<DreamObstacle>();
            if (obstacle != null || other.CompareTag("Obstacle") || other.CompareTag("Bike Obstacle") || other.CompareTag("Big Obstacle") || other.CompareTag("Medium Obstacle"))
            {
                HandleObstacleHit(obstacle, other.gameObject);
            }
        }

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (IsDead) return;

            // Only check collisions in front of player (normal.z < -0.5f means we hit something facing us)
            if (hit.normal.z < -0.4f)
            {
                var obstacle = hit.gameObject.GetComponent<DreamObstacle>();
                if (obstacle == null) obstacle = hit.gameObject.GetComponentInParent<DreamObstacle>();
                if (obstacle != null || hit.gameObject.CompareTag("Obstacle") || hit.gameObject.CompareTag("Bike Obstacle") || hit.gameObject.CompareTag("Big Obstacle") || hit.gameObject.CompareTag("Medium Obstacle"))
                {
                    HandleObstacleHit(obstacle, hit.gameObject);
                }
            }
        }

        private void HandleObstacleHit(DreamObstacle obstacle, GameObject obstacleGo)
        {
            // Case 1: Nitro active -> Smash obstacle!
            if (IsNitroActive)
            {
                if (obstacle != null) obstacle.Smash();
                else
                {
                    var rb = obstacleGo.GetComponent<Rigidbody>();
                    if (rb == null) rb = obstacleGo.AddComponent<Rigidbody>();
                    rb.isKinematic = false;
                    rb.AddForce(new Vector3(UnityEngine.Random.Range(-5f, 5f), 8f, 15f), ForceMode.Impulse);
                    Destroy(obstacleGo, 1.5f);
                }
                if (sparkVfx != null) sparkVfx.Play();
                return;
            }

            // Case 2: Shield active -> Break shield, survive!
            if (HasShield)
            {
                HasShield = false;
                if (shieldVfx != null) shieldVfx.SetActive(false);
                if (obstacle != null) obstacle.Smash();
                else Destroy(obstacleGo);
                PlaySfx(crashSound, 0.6f);
                if (sparkVfx != null) sparkVfx.Play();
                return;
            }

            // Case 3: Check if obstacle can be ducked or jumped
            if (obstacle != null)
            {
                if (obstacle.ObstacleType == ObstaclePassType.MustSlide && IsSliding) return; // Ducked safely!
                if (obstacle.ObstacleType == ObstaclePassType.MustJump && !_characterController.isGrounded && transform.position.y > obstacle.transform.position.y + 0.8f) return; // Jumped safely!
            }

            // Otherwise: Player crashes and dies!
            CrashAndDie();
        }

        private void CrashAndDie()
        {
            if (IsDead) return;
            IsDead = true;
            CurrentSpeed = 0f;

            PlaySfx(crashSound);
            if (engineAudio != null) engineAudio.Stop();
            if (sparkVfx != null) sparkVfx.Play();

            // Knock back bike
            if (bikeVisual != null)
            {
                bikeVisual.localRotation = Quaternion.Euler(-25f, 35f, -40f);
            }

            OnPlayerCrashed?.Invoke();
        }

        // ================= Power-Up Applications =================
        public void ActivateMagnet(float duration)
        {
            IsMagnetActive = true;
            _magnetTimer = duration;
            PlaySfx(powerUpSound);
            OnPowerUpActivated?.Invoke("Magnet", duration);
        }

        public void ActivateShield()
        {
            HasShield = true;
            if (shieldVfx != null) shieldVfx.SetActive(true);
            PlaySfx(powerUpSound);
            OnPowerUpActivated?.Invoke("Shield", 999f);
        }

        public void ActivateNitro(float duration)
        {
            IsNitroActive = true;
            _nitroTimer = duration;
            if (nitroVfx != null) nitroVfx.SetActive(true);
            PlaySfx(nitroSound);
            OnPowerUpActivated?.Invoke("Nitro", duration);
        }

        private void PlaySfx(AudioClip clip, float volume = 1f)
        {
            if (sfxAudio != null && clip != null)
            {
                sfxAudio.PlayOneShot(clip, volume);
            }
        }
    }
}
