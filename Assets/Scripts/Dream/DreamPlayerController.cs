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

        [Header("Gravity")]
        [SerializeField] private float gravity = -26f;

        [Header("Model & Visuals")]
        [SerializeField] private Transform bikeVisual;
        [SerializeField] private Transform riderVisual;
        [SerializeField] private GameObject shieldVfx;
        [SerializeField] private GameObject nitroVfx;
        [SerializeField] private ParticleSystem sparkVfx;

        [Header("Audio")]
        [SerializeField] private AudioSource engineAudio;
        [SerializeField] private AudioSource sfxAudio;
        [SerializeField] private AudioClip crashSound;
        [SerializeField] private AudioClip coinSound;
        [SerializeField] private AudioClip powerUpSound;
        [SerializeField] private AudioClip nitroSound;

        // Current state
        public int CurrentLane { get; private set; } = 1; // 0 = Left, 1 = Middle, 2 = Right
        public float CurrentSpeed { get; private set; }
        public bool IsGrounded => _characterController.isGrounded;
        public bool IsNitroActive { get; private set; }
        public bool HasShield { get; private set; }
        public bool IsMagnetActive { get; private set; }
        public bool IsDead { get; private set; }
        public float DistanceTravelled { get; private set;  }
        public Vector3 Heading => transform.forward;

        private CharacterController _characterController;
        private Vector3 _velocity;
        private float _targetX;
        private float _currentTilt;
        private float _nitroTimer;
        private float _magnetTimer;
        private ParticleSystem _exhaustVfx;
        private ParticleSystem _speedLinesVfx;
        private Vector3 _laneAnchor;
        private DreamTurnZone _currentTurnZone;
        private int _queuedTurn;

        // Swipe input tracking
        private Vector2 _touchStartPos;
        private bool _isSwiping;
        private const float MIN_SWIPE_DISTANCE = 35f;

        // Events
        public event Action<int> OnCoinCollected;
        public event Action<string, float> OnPowerUpActivated; // name, duration
        public event Action OnPlayerCrashed;

        public void ConfigureComponents(AudioSource engine, AudioSource sfx, AudioClip crash, AudioClip coin, AudioClip powerUp, AudioClip nitro, Transform bike, Transform rider)
        {
            engineAudio = engine;
            sfxAudio = sfx;
            crashSound = crash;
            coinSound = coin;
            powerUpSound = powerUp;
            nitroSound = nitro;
            bikeVisual = bike;
            riderVisual = rider;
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
            CurrentSpeed = startSpeed;
            _targetX = 0f;
            _laneAnchor = transform.position;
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

            if (sparkVfx == null)
            {
                var sparkGo = new GameObject("CrashSparksVFX");
                sparkGo.transform.SetParent(transform, false);
                sparkGo.transform.localPosition = new Vector3(0f, 0.8f, 0.9f);
                sparkVfx = sparkGo.AddComponent<ParticleSystem>();
                var main = sparkVfx.main;
                main.playOnAwake = false;
                main.loop = false;
                main.startLifetime = 0.45f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 14f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.28f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.2f), new Color(1f, 0.35f, 0.05f));
                main.gravityModifier = 1.5f;
                var emission = sparkVfx.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 28) });
                var shape = sparkVfx.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;
            }

            if (_exhaustVfx == null)
            {
                var exGo = new GameObject("ExhaustTrailVFX");
                exGo.transform.SetParent(parent, false);
                exGo.transform.localPosition = new Vector3(0.22f, 0.28f, -1.0f);
                _exhaustVfx = exGo.AddComponent<ParticleSystem>();
                var main = _exhaustVfx.main;
                main.startLifetime = 0.45f;
                main.startSpeed = 2.5f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.32f);
                main.startColor = new Color(0.85f, 0.85f, 0.88f, 0.35f);
                var emission = _exhaustVfx.emission;
                emission.rateOverTime = 14f;
                var shape = _exhaustVfx.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 18f;
                shape.radius = 0.06f;
                shape.rotation = new Vector3(0f, 180f, 0f);
            }

            if (_speedLinesVfx == null)
            {
                var slGo = new GameObject("SpeedLinesVFX");
                slGo.transform.SetParent(transform, false);
                slGo.transform.localPosition = new Vector3(0f, 1.5f, 14f);
                _speedLinesVfx = slGo.AddComponent<ParticleSystem>();
                var main = _speedLinesVfx.main;
                main.startLifetime = 0.35f;
                main.startSpeed = 26f;
                main.startSize = 0.09f;
                main.startColor = new Color(0.95f, 0.98f, 1f, 0.45f);
                var emission = _speedLinesVfx.emission;
                emission.rateOverTime = 12f;
                var shape = _speedLinesVfx.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new Vector3(8f, 4f, 0.5f);
                shape.rotation = new Vector3(0f, 180f, 0f);
                var renderer = slGo.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 6f;
            }
        }

        public void ResetPlayer(Vector3 startPosition)
        {
            transform.rotation = Quaternion.identity;
            transform.position = startPosition;
            _laneAnchor = startPosition;
            _currentTurnZone = null;
            _queuedTurn = 0;
            DistanceTravelled = 0f;
            CurrentLane = 1;
            _targetX = 0f;
            CurrentSpeed = startSpeed;
            _velocity = Vector3.zero;
            _currentTilt = 0f;
            IsNitroActive = false;
            HasShield = false;
            IsMagnetActive = false;
            IsDead = false;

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
            UpdateQueuedTurn();
            UpdateSpeed();
            UpdateTimers();
            ApplyMovement();
            UpdateVisuals();
            UpdateAudio();
        }

        private void HandleInput()
        {
            bool moveLeft = false;
            bool moveRight = false;

#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) moveLeft = true;
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) moveRight = true;
            }

            // Touch / Mouse Swipe (Horizontal only)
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
                    if (Mathf.Abs(delta.x) > MIN_SWIPE_DISTANCE && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    {
                        if (delta.x > 0) moveRight = true;
                        else moveLeft = true;
                        _touchStartPos = currentPos;
                    }
                }
            }
            else
            {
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
                        if (Mathf.Abs(delta.x) > MIN_SWIPE_DISTANCE && Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                        {
                            if (delta.x > 0) moveRight = true;
                            else moveLeft = true;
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
#endif

            if (moveLeft) Steer(-1);
            if (moveRight) Steer(1);
        }
        private void Steer(int dir)
        {
            Debug.Log($"Bam {(dir < 0 ? "A (trai)" : "D (phai)")} | trong vung re: {_currentTurnZone != null}");
            if (_currentTurnZone != null && _currentTurnZone.Allows(dir))
            {
                if (HasReachedPivot(_currentTurnZone)) ExecuteTurn(dir);
                else _queuedTurn = dir;
                return;
            }
            ChangeLane(dir);
        }

        private bool HasReachedPivot(DreamTurnZone zone)
        {
            return Vector3.Dot(zone.Pivot.position - transform.position, transform.forward) <= 0f;
        }
        private void UpdateQueuedTurn()
        {
            if (_queuedTurn == 0 || _currentTurnZone == null) return;
            if (HasReachedPivot(_currentTurnZone)) ExecuteTurn(_queuedTurn);
        }
        private void ExecuteTurn(int dir)
        {
            transform.Rotate(0f, 90f * dir, 0f, Space.World);
            _laneAnchor = _currentTurnZone.Pivot.position;
            _queuedTurn = 0;
            _currentTurnZone = null;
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
            float currentX = Vector3.Dot(transform.position - _laneAnchor, transform.right);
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
            DistanceTravelled += forwardSpeed * Time.deltaTime;
            Vector3 move = transform.right * xDiff + Vector3.up * (_velocity.y * Time.deltaTime) + transform.forward * (forwardSpeed * Time.deltaTime);
            _characterController.Move(move);
        }

        private void UpdateVisuals()
        {
            if (bikeVisual != null)
            {
                bikeVisual.localRotation = Quaternion.Euler(0f, 0f, _currentTilt);
            }

            if (HasShield && shieldVfx != null && shieldVfx.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.04f;
                shieldVfx.transform.localScale = new Vector3(1.9f * pulse, 1.9f * pulse, 2.6f * pulse);
            }

            if (_speedLinesVfx != null)
            {
                var emission = _speedLinesVfx.emission;
                float speedNorm = Mathf.Clamp01((CurrentSpeed - startSpeed) / (maxSpeed - startSpeed + 0.01f));
                emission.rateOverTime = IsNitroActive ? 45f : Mathf.Lerp(6f, 24f, speedNorm);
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

            //0. Vung nga re
            var turnZone = other.GetComponent<DreamTurnZone>();
            if(turnZone != null)
            {
                Debug.Log($"Vao vung re | cho phep trai={turnZone.AllowLeft} phai={turnZone.AllowRight}");
                _currentTurnZone = turnZone;
                return;
            }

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
        private void OnTriggerExit(Collider other)
        {
            var turnZone = other.GetComponent<DreamTurnZone>();
            if(turnZone != null && turnZone == _currentTurnZone)
            {
                _currentTurnZone = null;
                _queuedTurn = 0;
            }
        }
        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (IsDead) return;

            if (hit.gameObject.GetComponent<DreamDeadEnd>() != null)
            {
                CrashAndDie();
                return;
            }

            var obstacle = hit.gameObject.GetComponent<DreamObstacle>();
            if (obstacle == null) obstacle = hit.gameObject.GetComponentInParent<DreamObstacle>();

            // Only check collisions in front of player (normal.z < -0.5f means we hit something facing us)
            if (Vector3.Dot(hit.normal, transform.forward) < -0.4f
                && (obstacle != null
                    || hit.gameObject.CompareTag("Obstacle")
                    || hit.gameObject.CompareTag("Bike Obstacle")
                    || hit.gameObject.CompareTag("Big Obstacle")
                    || hit.gameObject.CompareTag("Medium Obstacle")))
            {
                if (hit.normal.y > 0.5f) return;

                HandleObstacleHit(obstacle, hit.gameObject);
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
            // Né: xác suất chướng ngại biến mất, nhân vật không chết (khiên không bị mất)
            var gmDodge = DreamGameManager.Instance;
            if (gmDodge != null && UnityEngine.Random.value < gmDodge.GetDodgeChance())
            {
                if (obstacle != null) obstacle.Smash();
                else Destroy(obstacleGo);
                PlaySfx(powerUpSound, 0.7f);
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
