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

        [Header("Crash Effect")]
        [SerializeField] private float crashDuration = 1.0f;
        [SerializeField] private float riderEjectForwardSpeed = 7.5f;
        [SerializeField] private float riderEjectUpSpeed = 6.5f;
        [SerializeField] private float riderEjectSideSpeed = 3.2f;
        [SerializeField] private float bikeSkidDistance = 3.2f;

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
        public bool IsReviving { get; private set; }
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
        private ParticleSystem _magnetAuraVfx;
        private Vector3 _laneAnchor;
        private DreamTurnZone _currentTurnZone;
        private int _queuedTurn;

        [Serializable]
        public struct CharacterSkinOption
        {
            public string id;
            public string displayName;
            public int cost;
            public Color accentColor;
            public GameObject prefab;
        }

        [Header("Character Skins")]
        [SerializeField] private CharacterSkinOption[] characterSkins;

        // Cached defaults for clean reset after crash
        private Transform _riderOriginalParent;
        private Vector3 _riderInitialLocalPos;
        private Quaternion _riderInitialLocalRot;
        private Vector3 _bikeInitialLocalPos;
        private Quaternion _bikeInitialLocalRot;
        private Animator _riderAnimator;
        private Coroutine _crashCoroutine;
        private Coroutine _reviveCoroutine;
        private bool _cachedVisualDefaults;
        private int _appliedSkinIndex = -1;
        private Vector3 _riderInitialLocalScale = Vector3.one;
        private float _speedBeforeCrash;
        private float _reviveInvincibleTimer;

        // Swipe input tracking
        private Vector2 _touchStartPos;
        private bool _isSwiping;
        private const float MIN_SWIPE_DISTANCE = 35f;

        // Events
        public event Action<int> OnCoinCollected;
        public event Action<string, float> OnPowerUpActivated; // name, duration
        public event Action OnPlayerCrashed;
        public event Action OnReviveShockwave;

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
            EnsureDefaultSkins();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            EnsureDefaultSkins();
        }
#endif

        private void EnsureDefaultSkins()
        {
            if (characterSkins != null && characterSkins.Length >= 6)
            {
                bool allAssigned = true;
                for (int i = 0; i < characterSkins.Length; i++)
                {
                    if (characterSkins[i].prefab == null) { allAssigned = false; break; }
                }
                if (allAssigned) return;
            }

            var defs = new[]
            {
                ("normal", "Bình Thường", 0, new Color(0.85f, 0.35f, 0.72f), "Assets/_Project/Assets/Models/Decorations/Driver/Normal human/Normal human.prefab"),
                ("shipper", "Shipper Công Nghệ", 100, new Color(0.15f, 0.78f, 0.38f), "Assets/_Project/Assets/Models/Decorations/Driver/Shipper/Shipper.prefab"),
                ("fullface", "Mũ Fullface", 200, new Color(0.22f, 0.65f, 0.95f), "Assets/_Project/Assets/Models/Decorations/Driver/Full face helmet/Full face helmet.prefab"),
                ("grandpa", "Ông Nội Bá Đạo", 300, new Color(0.95f, 0.65f, 0.25f), "Assets/_Project/Assets/Models/Decorations/Driver/Grandpa/Grandpa.prefab"),
                ("racingboy", "Racing Boy", 450, new Color(0.95f, 0.28f, 0.22f), "Assets/_Project/Assets/Models/Decorations/Driver/Racing boy/Racing boy.prefab"),
                ("ninjalead", "Ninja Lead", 600, new Color(0.55f, 0.35f, 0.95f), "Assets/_Project/Assets/Models/Decorations/Driver/Ninja Lead/Ninja Lead.prefab")
            };

            if (characterSkins == null || characterSkins.Length != defs.Length)
            {
                characterSkins = new CharacterSkinOption[defs.Length];
            }

            for (int i = 0; i < defs.Length; i++)
            {
                characterSkins[i].id = defs[i].Item1;
                characterSkins[i].displayName = defs[i].Item2;
                characterSkins[i].cost = defs[i].Item3;
                characterSkins[i].accentColor = defs[i].Item4;
#if UNITY_EDITOR
                if (characterSkins[i].prefab == null)
                {
                    characterSkins[i].prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(defs[i].Item5);
                }
#endif
            }
        }

        public int GetSkinCount()
        {
            EnsureDefaultSkins();
            return characterSkins != null ? characterSkins.Length : 0;
        }

        public CharacterSkinOption GetSkinOption(int index)
        {
            EnsureDefaultSkins();
            if (characterSkins == null || characterSkins.Length == 0) return default;
            int idx = Mathf.Clamp(index, 0, characterSkins.Length - 1);
            return characterSkins[idx];
        }

        public void ApplySkin(int index)
        {
            EnsureDefaultSkins();
            CacheVisualDefaults();
            if (characterSkins == null || characterSkins.Length == 0) return;

            int idx = Mathf.Clamp(index, 0, characterSkins.Length - 1);
            if (idx == 0 && _appliedSkinIndex < 0 && riderVisual != null)
            {
                _appliedSkinIndex = 0;
                return;
            }
            if (_appliedSkinIndex == idx && riderVisual != null) return;

            GameObject prefab = characterSkins[idx].prefab;
            if (prefab == null) return;

            Transform parent = _riderOriginalParent != null ? _riderOriginalParent : (bikeVisual != null ? bikeVisual : transform);
            Vector3 localPos = _riderInitialLocalPos;
            Quaternion localRot = _riderInitialLocalRot;
            Vector3 localScale = _riderInitialLocalScale;

            if (riderVisual != null)
            {
                Destroy(riderVisual.gameObject);
            }

            GameObject newRider = Instantiate(prefab, parent);
            newRider.name = "Rider";
            newRider.transform.localPosition = localPos;
            newRider.transform.localRotation = localRot;
            newRider.transform.localScale = localScale;

            var cols = newRider.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;

            riderVisual = newRider.transform;
            _riderOriginalParent = parent;
            _riderAnimator = newRider.GetComponentInChildren<Animator>();
            _appliedSkinIndex = idx;
        }

        private void Start()
        {
            CacheVisualDefaults();
            EnsurePowerUpVfx();
            if (engineAudio != null && !engineAudio.isPlaying)
            {
                engineAudio.loop = true;
                engineAudio.Play();
            }
        }

        private void CacheVisualDefaults()
        {
            if (_cachedVisualDefaults) return;
            if (bikeVisual != null)
            {
                _bikeInitialLocalPos = bikeVisual.localPosition;
                _bikeInitialLocalRot = bikeVisual.localRotation;
            }
            if (riderVisual == null && bikeVisual != null)
            {
                riderVisual = bikeVisual.Find("Rider");
            }
            if (riderVisual != null)
            {
                _riderOriginalParent = riderVisual.parent;
                _riderInitialLocalPos = riderVisual.localPosition;
                _riderInitialLocalRot = riderVisual.localRotation;
                _riderInitialLocalScale = riderVisual.localScale;
                _riderAnimator = riderVisual.GetComponentInChildren<Animator>();
            }
            _cachedVisualDefaults = true;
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
                    rend.material = DreamVfxHelper.CreateUrpTransparentMaterial(new Color(0.22f, 0.88f, 1f, 0.25f), true);
                }
                sphere.SetActive(false);
                shieldVfx = sphere;
            }

            if (nitroVfx == null)
            {
                var nitroGo = new GameObject("NitroFlameVFX");
                nitroGo.transform.SetParent(parent, false);
                nitroGo.transform.localPosition = new Vector3(0f, 0.38f, -1.1f);
                var ps = nitroGo.AddComponent<ParticleSystem>();
                var main = ps.main;
                main.startLifetime = 0.28f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 10f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.28f, 0.55f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.25f, 1f), new Color(1f, 0.28f, 0.05f, 0.95f));
                var emission = ps.emission;
                emission.rateOverTime = 45f;
                var shape = ps.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 16f;
                shape.radius = 0.14f;
                shape.rotation = new Vector3(0f, 180f, 0f);
                var sizeOverLifetime = ps.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
                DreamVfxHelper.ConfigureParticleRenderer(ps, true);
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
                main.startSpeed = new ParticleSystem.MinMaxCurve(6f, 15f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.3f);
                main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.3f), new Color(1f, 0.32f, 0.05f));
                main.gravityModifier = 1.4f;
                var emission = sparkVfx.emission;
                emission.rateOverTime = 0f;
                emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 32) });
                var shape = sparkVfx.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.3f;
                var sizeOverLifetime = sparkVfx.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
                DreamVfxHelper.ConfigureParticleRenderer(sparkVfx, true);
            }

            if (_exhaustVfx == null)
            {
                var exGo = new GameObject("ExhaustTrailVFX");
                exGo.transform.SetParent(parent, false);
                exGo.transform.localPosition = new Vector3(0.22f, 0.28f, -1.0f);
                _exhaustVfx = exGo.AddComponent<ParticleSystem>();
                var main = _exhaustVfx.main;
                main.startLifetime = 0.48f;
                main.startSpeed = 2.6f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
                main.startColor = new Color(0.85f, 0.85f, 0.9f, 0.35f);
                var emission = _exhaustVfx.emission;
                emission.rateOverTime = 16f;
                var shape = _exhaustVfx.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 18f;
                shape.radius = 0.06f;
                shape.rotation = new Vector3(0f, 180f, 0f);
                var sizeOverLifetime = _exhaustVfx.sizeOverLifetime;
                sizeOverLifetime.enabled = true;
                sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.5f, 1f, 1.3f));
                DreamVfxHelper.ConfigureParticleRenderer(_exhaustVfx, false);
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
                DreamVfxHelper.ConfigureParticleRenderer(_speedLinesVfx, true);
            }

            if (_magnetAuraVfx == null)
            {
                var magGo = new GameObject("MagnetAuraVFX");
                magGo.transform.SetParent(parent, false);
                magGo.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                _magnetAuraVfx = magGo.AddComponent<ParticleSystem>();
                var main = _magnetAuraVfx.main;
                main.startLifetime = 0.55f;
                main.startSpeed = new ParticleSystem.MinMaxCurve(-2.5f, -1.2f);
                main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
                main.startColor = new Color(1f, 0.86f, 0.22f, 0.9f);
                var emission = _magnetAuraVfx.emission;
                emission.rateOverTime = 22f;
                var shape = _magnetAuraVfx.shape;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 1.6f;
                DreamVfxHelper.ConfigureParticleRenderer(_magnetAuraVfx, true);
                magGo.SetActive(false);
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

            if (_crashCoroutine != null)
            {
                StopCoroutine(_crashCoroutine);
                _crashCoroutine = null;
            }
            if (_reviveCoroutine != null)
            {
                StopCoroutine(_reviveCoroutine);
                _reviveCoroutine = null;
            }
            IsReviving = false;
            _reviveInvincibleTimer = 0f;
            SetVisualsVisible(true);

            if (shieldVfx != null) shieldVfx.SetActive(false);
            if (nitroVfx != null) nitroVfx.SetActive(false);
            if (_magnetAuraVfx != null) _magnetAuraVfx.gameObject.SetActive(false);
            if (_exhaustVfx != null) _exhaustVfx.Play();
            if (_speedLinesVfx != null) _speedLinesVfx.Play();

            if (_cachedVisualDefaults)
            {
                if (bikeVisual != null)
                {
                    bikeVisual.localPosition = _bikeInitialLocalPos;
                    bikeVisual.localRotation = _bikeInitialLocalRot;
                }
                if (riderVisual != null)
                {
                    riderVisual.SetParent(_riderOriginalParent, false);
                    riderVisual.localPosition = _riderInitialLocalPos;
                    riderVisual.localRotation = _riderInitialLocalRot;
                }
                if (_riderAnimator != null)
                {
                    _riderAnimator.enabled = true;
                }
            }
            else if (bikeVisual != null)
            {
                bikeVisual.localRotation = Quaternion.identity;
            }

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
            return zone != null && zone.Pivot != null && Vector3.Dot(zone.Pivot.position - transform.position, transform.forward) <= 0f;
        }

        private int PickAutoTurnDir(DreamTurnZone zone)
        {
            if (zone == null) return 0;
            if (zone.AllowLeft && zone.AllowRight) return UnityEngine.Random.value < 0.5f ? -1 : 1;
            if (zone.AllowLeft) return -1;
            if (zone.AllowRight) return 1;
            return 0;
        }

        private void UpdateQueuedTurn()
        {
            if (_currentTurnZone == null) return;
            if (IsNitroActive && _queuedTurn == 0)
            {
                _queuedTurn = PickAutoTurnDir(_currentTurnZone);
            }
            if (_queuedTurn == 0) return;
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
                    if (_magnetAuraVfx != null) _magnetAuraVfx.gameObject.SetActive(false);
                }
            }

            if (_reviveInvincibleTimer > 0f)
            {
                _reviveInvincibleTimer -= Time.deltaTime;
                bool visible = Mathf.Sin(Time.time * 28f) > -0.25f;
                SetVisualsVisible(_reviveInvincibleTimer <= 0f || visible);
            }
        }

        private void SetVisualsVisible(bool visible)
        {
            if (bikeVisual == null) return;
            var renderers = bikeVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (shieldVfx != null && renderers[i].gameObject == shieldVfx) continue;
                renderers[i].enabled = visible;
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
            float speedNorm = Mathf.Clamp01((CurrentSpeed - startSpeed) / (maxSpeed - startSpeed + 0.01f));

            if (bikeVisual != null)
            {
                // Subtle suspension/engine vibration + Nitro wheelie pitch + cornering lean
                float bob = Mathf.Sin(Time.time * Mathf.Lerp(14f, 26f, speedNorm)) * (IsNitroActive ? 0.025f : 0.012f);
                float targetPitch = IsNitroActive ? -5.5f : 0f;
                float targetYaw = -_currentTilt * 0.25f;

                bikeVisual.localPosition = _bikeInitialLocalPos + new Vector3(0f, bob, 0f);
                Quaternion targetBikeRot = _bikeInitialLocalRot * Quaternion.Euler(targetPitch, targetYaw, _currentTilt);
                bikeVisual.localRotation = Quaternion.Slerp(bikeVisual.localRotation, targetBikeRot, 14f * Time.deltaTime);
            }

            if (riderVisual != null && riderVisual.parent == _riderOriginalParent)
            {
                // Rider leans into corners and tucks forward during Nitro
                float riderTuck = IsNitroActive ? 14f : Mathf.Lerp(2f, 6f, speedNorm);
                float riderLean = _currentTilt * 0.35f;
                float riderBob = Mathf.Sin(Time.time * 12f) * 0.01f;
                riderVisual.localPosition = _riderInitialLocalPos + new Vector3(0f, riderBob, 0f);
                Quaternion targetRiderRot = _riderInitialLocalRot * Quaternion.Euler(riderTuck, 0f, riderLean);
                riderVisual.localRotation = Quaternion.Slerp(riderVisual.localRotation, targetRiderRot, 12f * Time.deltaTime);
            }

            if (HasShield && shieldVfx != null && shieldVfx.activeSelf)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6f) * 0.05f;
                shieldVfx.transform.localScale = new Vector3(1.9f * pulse, 1.9f * pulse, 2.6f * pulse);
                shieldVfx.transform.Rotate(Vector3.up, 45f * Time.deltaTime, Space.Self);
            }

            if (_speedLinesVfx != null)
            {
                var emission = _speedLinesVfx.emission;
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
                if (IsNitroActive && _queuedTurn == 0)
                {
                    _queuedTurn = PickAutoTurnDir(turnZone);
                    if (_queuedTurn != 0 && HasReachedPivot(turnZone))
                    {
                        ExecuteTurn(_queuedTurn);
                    }
                }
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
            if (IsDead || IsReviving) return;

            if (hit.gameObject.GetComponent<DreamDeadEnd>() != null)
            {
                if (_reviveInvincibleTimer > 0f) return;
                if (IsNitroActive && _currentTurnZone != null)
                {
                    int autoDir = _queuedTurn != 0 ? _queuedTurn : PickAutoTurnDir(_currentTurnZone);
                    if (autoDir != 0)
                    {
                        ExecuteTurn(autoDir);
                        return;
                    }
                }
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
            if (_reviveInvincibleTimer > 0f)
            {
                if (obstacle != null) obstacle.Smash(transform.position, transform.forward);
                else Destroy(obstacleGo);
                return;
            }

            // Case 1: Nitro active -> Smash obstacle!
            if (IsNitroActive)
            {
                if (obstacle != null)
                {
                    obstacle.Smash(transform.position, transform.forward);
                }
                else
                {
                    var cols = obstacleGo.GetComponentsInChildren<Collider>();
                    for (int i = 0; i < cols.Length; i++) cols[i].enabled = false;
                    var rb = obstacleGo.GetComponent<Rigidbody>();
                    if (rb == null) rb = obstacleGo.AddComponent<Rigidbody>();
                    rb.isKinematic = false;
                    rb.useGravity = true;
                    rb.AddForce(new Vector3(UnityEngine.Random.Range(-10f, 10f), 16f, 24f), ForceMode.Impulse);
                    rb.AddTorque(UnityEngine.Random.insideUnitSphere * 40f, ForceMode.Impulse);
                    DreamVfxHelper.SpawnBurst(obstacleGo.transform.position + Vector3.up * 0.8f, new Color(1f, 0.9f, 0.3f, 1f), new Color(1f, 0.35f, 0.05f, 1f), 18);
                    Destroy(obstacleGo, 2.0f);
                }
                if (sparkVfx != null) sparkVfx.Play();
                return;
            }
            // Né: xác suất chướng ngại biến mất, nhân vật không chết (khiên không bị mất)
            var gmDodge = DreamGameManager.Instance;
            if (gmDodge != null && UnityEngine.Random.value < gmDodge.GetDodgeChance())
            {
                if (obstacle != null) obstacle.Smash(transform.position, transform.forward);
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
                if (obstacle != null) obstacle.Smash(transform.position, transform.forward);
                else Destroy(obstacleGo);
                PlaySfx(crashSound, 0.6f);
                if (sparkVfx != null) sparkVfx.Play();
                DreamVfxHelper.SpawnBurst(transform.position + Vector3.up * 0.9f, new Color(0.35f, 0.95f, 1f, 1f), new Color(0.1f, 0.55f, 1f, 1f), 24, 5f, 12f);
                return;
            }

            // Otherwise: Player crashes and dies!
            CrashAndDie();
        }

        private void CrashAndDie()
        {
            if (IsDead) return;
            IsDead = true;
            _speedBeforeCrash = CurrentSpeed;
            CurrentSpeed = 0f;

            CacheVisualDefaults();

            PlaySfx(crashSound);
            if (engineAudio != null) engineAudio.Stop();
            if (sparkVfx != null) sparkVfx.Play();
            if (nitroVfx != null) nitroVfx.SetActive(false);
            if (shieldVfx != null) shieldVfx.SetActive(false);
            if (_magnetAuraVfx != null) _magnetAuraVfx.gameObject.SetActive(false);
            if (_exhaustVfx != null) _exhaustVfx.Stop();
            if (_speedLinesVfx != null) _speedLinesVfx.Stop();

            if (_crashCoroutine != null) StopCoroutine(_crashCoroutine);
            _crashCoroutine = StartCoroutine(PlayCrashEffectCoroutine());

            OnPlayerCrashed?.Invoke();
        }

        private System.Collections.IEnumerator PlayCrashEffectCoroutine()
        {
            float sideDir = UnityEngine.Random.value < 0.5f ? -1f : 1f;

            // Detach rider from bikeVisual so rider and bike fall independently
            if (riderVisual != null)
            {
                riderVisual.SetParent(transform, true);
                if (_riderAnimator != null) _riderAnimator.enabled = false;
            }

            Vector3 bikeStartPos = bikeVisual != null ? bikeVisual.localPosition : Vector3.zero;
            Quaternion bikeStartRot = bikeVisual != null ? bikeVisual.localRotation : Quaternion.identity;
            Vector3 bikeEndPos = bikeStartPos + new Vector3(0.45f * sideDir, 0.18f, bikeSkidDistance);
            Quaternion bikeEndRot = Quaternion.Euler(8f, 28f * sideDir, 84f * sideDir);

            Vector3 riderPos = riderVisual != null ? riderVisual.localPosition : Vector3.zero;
            Quaternion riderStartRot = riderVisual != null ? riderVisual.localRotation : Quaternion.identity;
            Vector3 riderVel = new Vector3(-sideDir * riderEjectSideSpeed, riderEjectUpSpeed, riderEjectForwardSpeed);
            Quaternion riderFallRot = Quaternion.Euler(88f, -35f * sideDir, 20f * sideDir);

            const float groundY = 0.18f;
            float elapsed = 0f;
            float totalTime = Mathf.Max(0.4f, crashDuration);
            bool riderLanded = false;

            while (elapsed < totalTime)
            {
                float dt = Time.deltaTime;
                elapsed += dt;
                float t = Mathf.Clamp01(elapsed / totalTime);

                // 1. Bike tips over onto its side and skids to a stop on the road
                if (bikeVisual != null)
                {
                    float skidEase = 1f - Mathf.Pow(1f - t, 3f); // fast slide then friction stop
                    float tipEase = Mathf.Clamp01(t / 0.55f);
                    tipEase = tipEase * tipEase * (3f - 2f * tipEase);

                    Vector3 pos = Vector3.Lerp(bikeStartPos, bikeEndPos, skidEase);
                    // Slight bounce when bike hits the road
                    if (t > 0.45f && t < 0.7f)
                    {
                        float bouncePhase = (t - 0.45f) / 0.25f;
                        pos.y += Mathf.Sin(bouncePhase * Mathf.PI) * 0.12f;
                    }
                    bikeVisual.localPosition = pos;
                    bikeVisual.localRotation = Quaternion.Slerp(bikeStartRot, bikeEndRot, tipEase);
                }

                // 2. Rider flies off the bike, tumbles, bounces once, and lies on the road
                if (riderVisual != null)
                {
                    if (!riderLanded)
                    {
                        riderVel.y += gravity * dt;
                        riderPos += riderVel * dt;

                        if (riderPos.y <= groundY)
                        {
                            riderPos.y = groundY;
                            if (riderVel.y < -2.4f)
                            {
                                riderVel.y = -riderVel.y * 0.25f;
                                riderVel.x *= 0.45f;
                                riderVel.z *= 0.45f;
                            }
                            else
                            {
                                riderVel.y = 0f;
                                riderLanded = true;
                            }
                        }

                        riderVisual.localPosition = riderPos;
                        float tumbleT = Mathf.Clamp01(t / 0.65f);
                        riderVisual.localRotation = Quaternion.Slerp(riderStartRot, riderFallRot, tumbleT);
                    }
                    else
                    {
                        // Slide to a stop on the road
                        riderVel.x = Mathf.MoveTowards(riderVel.x, 0f, 12f * dt);
                        riderVel.z = Mathf.MoveTowards(riderVel.z, 0f, 12f * dt);
                        riderPos += new Vector3(riderVel.x, 0f, riderVel.z) * dt;
                        riderPos.y = groundY;
                        riderVisual.localPosition = riderPos;
                        riderVisual.localRotation = Quaternion.Slerp(riderVisual.localRotation, riderFallRot, 12f * dt);
                    }
                }

                yield return null;
            }

            if (bikeVisual != null)
            {
                bikeVisual.localPosition = bikeEndPos;
                bikeVisual.localRotation = bikeEndRot;
            }
            if (riderVisual != null)
            {
                riderPos.y = groundY;
                riderVisual.localPosition = riderPos;
                riderVisual.localRotation = riderFallRot;
            }
            _crashCoroutine = null;
        }

        public void Revive(Action onReviveComplete = null)
        {
            if (!IsDead || IsReviving) return;
            if (_crashCoroutine != null)
            {
                StopCoroutine(_crashCoroutine);
                _crashCoroutine = null;
            }
            if (_reviveCoroutine != null) StopCoroutine(_reviveCoroutine);
            _reviveCoroutine = StartCoroutine(PlayReviveShockwaveCoroutine(onReviveComplete));
        }

        private System.Collections.IEnumerator PlayReviveShockwaveCoroutine(Action onReviveComplete)
        {
            IsReviving = true;
            CacheVisualDefaults();

            // Collect nearby obstacles around the player to levitate & blast away
            var nearbyObstacles = CollectNearbyObstacles(28f);
            var obsStartPos = new Vector3[nearbyObstacles.Count];
            var obsTargetPos = new Vector3[nearbyObstacles.Count];
            var obsStartRot = new Quaternion[nearbyObstacles.Count];
            var obsTargetRot = new Quaternion[nearbyObstacles.Count];

            for (int i = 0; i < nearbyObstacles.Count; i++)
            {
                GameObject go = nearbyObstacles[i];
                if (go == null) continue;

                // Disable colliders & traffic movement so they can't hit player during revive
                var cols = go.GetComponentsInChildren<Collider>();
                for (int c = 0; c < cols.Length; c++) cols[c].enabled = false;

                var dreamObs = go.GetComponent<DreamObstacle>();
                if (dreamObs != null) dreamObs.enabled = false;

                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;

                obsStartPos[i] = go.transform.position;
                float liftHeight = UnityEngine.Random.Range(2.4f, 4.2f);
                obsTargetPos[i] = obsStartPos[i] + Vector3.up * liftHeight;
                obsStartRot[i] = go.transform.rotation;
                obsTargetRot[i] = obsStartRot[i] * Quaternion.Euler(
                    UnityEngine.Random.Range(-14f, 14f),
                    UnityEngine.Random.Range(-12f, 12f),
                    UnityEngine.Random.Range(-14f, 14f)
                );
            }

            // Prepare bike & rider levitation
            Vector3 bikeStartPos = bikeVisual != null ? bikeVisual.localPosition : Vector3.zero;
            Quaternion bikeStartRot = bikeVisual != null ? bikeVisual.localRotation : Quaternion.identity;
            Vector3 bikeFloatPos = _bikeInitialLocalPos + Vector3.up * 2.4f;

            // Rider target in Player space while floating up with bike
            Vector3 riderStartPos = riderVisual != null ? riderVisual.localPosition : Vector3.zero;
            Quaternion riderStartRot = riderVisual != null ? riderVisual.localRotation : Quaternion.identity;
            Vector3 riderFloatTargetPos = bikeFloatPos + _riderInitialLocalPos;
            Quaternion riderFloatTargetRot = _bikeInitialLocalRot * _riderInitialLocalRot;

            PlaySfx(powerUpSound, 0.9f);

            // Phase 1: Levitate player, bike, and nearby obstacles into the air
            const float liftDuration = 0.65f;
            float elapsed = 0f;
            while (elapsed < liftDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / liftDuration);
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                if (bikeVisual != null)
                {
                    bikeVisual.localPosition = Vector3.Lerp(bikeStartPos, bikeFloatPos, ease);
                    bikeVisual.localRotation = Quaternion.Slerp(bikeStartRot, _bikeInitialLocalRot, ease);
                }

                if (riderVisual != null)
                {
                    riderVisual.localPosition = Vector3.Lerp(riderStartPos, riderFloatTargetPos, ease);
                    riderVisual.localRotation = Quaternion.Slerp(riderStartRot, riderFloatTargetRot, ease);
                }

                for (int i = 0; i < nearbyObstacles.Count; i++)
                {
                    if (nearbyObstacles[i] == null) continue;
                    nearbyObstacles[i].transform.position = Vector3.Lerp(obsStartPos[i], obsTargetPos[i], ease);
                    nearbyObstacles[i].transform.rotation = Quaternion.Slerp(obsStartRot[i], obsTargetRot[i], ease);
                }

                yield return null;
            }

            // Re-attach rider cleanly onto bikeVisual at the peak of levitation
            if (riderVisual != null)
            {
                riderVisual.SetParent(_riderOriginalParent, false);
                riderVisual.localPosition = _riderInitialLocalPos;
                riderVisual.localRotation = _riderInitialLocalRot;
                if (_riderAnimator != null) _riderAnimator.enabled = true;
            }

            // Phase 2: Shockwave blast pushes all floating obstacles outward & player lands on road
            OnReviveShockwave?.Invoke();
            PlaySfx(nitroSound != null ? nitroSound : crashSound, 0.95f);
            if (sparkVfx != null) sparkVfx.Play();
            StartCoroutine(SpawnShockwaveVisualCoroutine(transform.position + Vector3.up * 1.4f));

            Vector3 blastOrigin = transform.position;
            for (int i = 0; i < nearbyObstacles.Count; i++)
            {
                GameObject go = nearbyObstacles[i];
                if (go == null) continue;

                var dreamObs = go.GetComponent<DreamObstacle>();
                var rb = go.GetComponent<Rigidbody>();
                if (rb == null) rb = go.AddComponent<Rigidbody>();
                rb.isKinematic = false;
                rb.useGravity = true;

                Vector3 away = go.transform.position - blastOrigin;
                away.y = 0f;
                if (away.sqrMagnitude < 0.01f) away = transform.forward;
                away.Normalize();

                Vector3 impulse = away * UnityEngine.Random.Range(22f, 34f)
                                + Vector3.up * UnityEngine.Random.Range(10f, 18f)
                                + transform.forward * 10f;
                rb.AddForce(impulse, ForceMode.Impulse);
                rb.AddTorque(UnityEngine.Random.insideUnitSphere * 35f, ForceMode.Impulse);

                if (dreamObs != null) Destroy(go, 2.2f);
                else Destroy(go, 2.2f);
            }

            // Smoothly land bike & rider back onto the road
            const float landDuration = 0.45f;
            elapsed = 0f;
            while (elapsed < landDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / landDuration);
                float ease = t * t * (3f - 2f * t);

                if (bikeVisual != null)
                {
                    bikeVisual.localPosition = Vector3.Lerp(bikeFloatPos, _bikeInitialLocalPos, ease);
                    bikeVisual.localRotation = _bikeInitialLocalRot;
                }

                yield return null;
            }

            if (bikeVisual != null)
            {
                bikeVisual.localPosition = _bikeInitialLocalPos;
                bikeVisual.localRotation = _bikeInitialLocalRot;
            }

            // Phase 3: Resume driving with brief invincibility
            IsDead = false;
            IsReviving = false;
            CurrentSpeed = Mathf.Max(startSpeed, _speedBeforeCrash * 0.85f);
            _velocity = Vector3.zero;
            _reviveInvincibleTimer = 2.2f;

            if (engineAudio != null)
            {
                engineAudio.pitch = 1.0f;
                if (!engineAudio.isPlaying) engineAudio.Play();
            }
            if (_exhaustVfx != null) _exhaustVfx.Play();
            if (_speedLinesVfx != null) _speedLinesVfx.Play();

            _reviveCoroutine = null;
            onReviveComplete?.Invoke();
        }

        private System.Collections.Generic.List<GameObject> CollectNearbyObstacles(float radius)
        {
            var result = new System.Collections.Generic.List<GameObject>();
            var seen = new System.Collections.Generic.HashSet<GameObject>();

            var allObstacles = FindObjectsByType<DreamObstacle>(FindObjectsSortMode.None);
            for (int i = 0; i < allObstacles.Length; i++)
            {
                var obs = allObstacles[i];
                if (obs == null) continue;
                if (Vector3.Distance(transform.position, obs.transform.position) <= radius && seen.Add(obs.gameObject))
                {
                    result.Add(obs.gameObject);
                }
            }

            var hits = Physics.OverlapSphere(transform.position, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                var col = hits[i];
                if (col == null) continue;
                var obs = col.GetComponentInParent<DreamObstacle>();
                GameObject rootGo = obs != null ? obs.gameObject : col.gameObject;
                if (rootGo == gameObject || rootGo.transform.IsChildOf(transform)) continue;

                if (obs != null
                    || rootGo.CompareTag("Obstacle")
                    || rootGo.CompareTag("Bike Obstacle")
                    || rootGo.CompareTag("Big Obstacle")
                    || rootGo.CompareTag("Medium Obstacle"))
                {
                    if (seen.Add(rootGo)) result.Add(rootGo);
                }
            }

            return result;
        }

        private System.Collections.IEnumerator SpawnShockwaveVisualCoroutine(Vector3 center)
        {
            var waveGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            waveGo.name = "ReviveShockwaveVFX";
            var col = waveGo.GetComponent<Collider>();
            if (col != null) Destroy(col);
            waveGo.transform.position = center;
            waveGo.transform.localScale = Vector3.one * 0.6f;

            Material mat = null;
            var rend = waveGo.GetComponent<Renderer>();
            if (rend != null)
            {
                mat = DreamVfxHelper.CreateUrpTransparentMaterial(new Color(0.28f, 0.92f, 1f, 0.6f), true);
                rend.material = mat;
            }

            DreamVfxHelper.SpawnBurst(center, new Color(0.45f, 0.95f, 1f, 1f), new Color(1f, 0.9f, 0.35f, 1f), 28, 8f, 18f, 0.18f, 0.4f, 0.5f, true, 0.1f);

            const float duration = 0.45f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float ease = 1f - Mathf.Pow(1f - t, 2f);
                float scale = Mathf.Lerp(0.6f, 28f, ease);
                waveGo.transform.localScale = new Vector3(scale, scale * 0.45f, scale);

                if (mat != null)
                {
                    Color c = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                    c.a = Mathf.Lerp(0.6f, 0f, t);
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                    if (mat.HasProperty("_Color")) mat.color = c;
                }
                yield return null;
            }

            if (mat != null) Destroy(mat);
            Destroy(waveGo);
        }

        // ================= Power-Up Applications =================
        public void ActivateMagnet(float duration)
        {
            IsMagnetActive = true;
            _magnetTimer = duration;
            if (_magnetAuraVfx != null) _magnetAuraVfx.gameObject.SetActive(true);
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
