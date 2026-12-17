using System.Collections.Generic;
using UnityEngine;

namespace Workaholic.Dream
{
    public class DreamTrackSpawner : MonoBehaviour
    {
        [Header("Player Target")]
        [SerializeField] private Transform playerTransform;

        [Header("Track Configuration")]
        [SerializeField] private float chunkLength = 36f;
        [SerializeField] private int initialChunks = 7;
        [SerializeField] private int maxActiveChunks = 8;
        [SerializeField] private float despawnDistance = 45f;
        [SerializeField] private float laneOffset = 2.5f; // Left (-2.5), Mid (0), Right (2.5)

        [Header("Road Prefab")]
        [SerializeField] private GameObject roadPrefab;

        [Header("Turns")]
        [SerializeField] private bool enableTurns = true;
        [SerializeField] private float roadWidth = 9f;
        [SerializeField] private GameObject junctionPrefab;
        [SerializeField] private int firstTurnAfterChunks = 8;
        [SerializeField] private int minStraightChunks = 4;
        [Range(0f, 1f)]
        [SerializeField] private float turnChance = 0.35f;
        [SerializeField] private float turnApproachDistance = 14f;

        [Header("Obstacle Prefabs")]
        [SerializeField] private GameObject[] bigObstaclePrefabs;    // Bus, Corrugated Truck
        [SerializeField] private GameObject[] mediumObstaclePrefabs; // Vios, Oncoming bikes

        [Header("Motorbike Rider Prefabs")]
        [SerializeField] private GameObject[] driverPrefabs;
        [SerializeField] private GameObject ninjaLeadDriverPrefab;
        [SerializeField] private GameObject shipperDriverPrefab;

        [Header("Collectible Prefabs")]
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private GameObject magnetPrefab;
        [SerializeField] private GameObject shieldPrefab;
        [SerializeField] private GameObject nitroPrefab;

        [Header("Scenery Prefabs (Sidewalk)")]
        [SerializeField] private GameObject sidewalkPrefab;
        [SerializeField] private GameObject[] buildingPrefabs;       // House1 - House6, Gate
        [SerializeField] private GameObject[] propPrefabs;           // Trees, Trash bin, Electrical box

        [Header("Spawning Odds (0-1)")]
        [Range(0f, 1f)] [SerializeField] private float obstacleChance = 0.65f;
        [Range(0f, 1f)] [SerializeField] private float coinRowChance = 0.75f;
        [Range(0f, 1f)] [SerializeField] private float powerUpChance = 0.15f;

        private readonly Queue<DreamTrackChunk> _activeChunks = new Queue<DreamTrackChunk>();
        private Vector3 _nextSpawnPos = Vector3.zero;
        private Quaternion _nextSpawnRot = Quaternion.identity;
        private int _straightSinceTurn = 0;
        private Material _junctionMat;
        private Mesh _flatCubeMesh;
        private int _chunkCounter = 0;
        private int _lastOpenLane = 1;

        private void Awake()
        {
#if UNITY_EDITOR
            EnsureRiderPrefabsInEditor();
#endif
        }

#if UNITY_EDITOR
        private void EnsureRiderPrefabsInEditor()
        {
            if (ninjaLeadDriverPrefab == null)
            {
                ninjaLeadDriverPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Assets/Models/Decorations/Driver/Ninja Lead/Ninja Lead.prefab");
            }
            if (shipperDriverPrefab == null)
            {
                shipperDriverPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Assets/Models/Decorations/Driver/Shipper/Shipper.prefab");
            }
            if (driverPrefabs == null || driverPrefabs.Length == 0)
            {
                var paths = new[]
                {
                    "Assets/_Project/Assets/Models/Decorations/Driver/Normal human/Normal human.prefab",
                    "Assets/_Project/Assets/Models/Decorations/Driver/Full face helmet/Full face helmet.prefab",
                    "Assets/_Project/Assets/Models/Decorations/Driver/Grandpa/Grandpa.prefab",
                    "Assets/_Project/Assets/Models/Decorations/Driver/Racing boy/Racing boy.prefab"
                };
                var loaded = new List<GameObject>();
                foreach (var p in paths)
                {
                    var go = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(p);
                    if (go != null) loaded.Add(go);
                }
                driverPrefabs = loaded.ToArray();
            }
        }
#endif

        private void Start()
        {
            if (playerTransform == null)
            {
                var player = FindFirstObjectByType<DreamPlayerController>();
                if (player != null) playerTransform = player.transform;
            }

            // Spawn initial safe starting chunks (first 2 chunks with no obstacles)
            for (int i = 0; i < initialChunks; i++)
            {
                SpawnChunk(i < 2);
            }
        }

        private void Update()
        {
            if (playerTransform == null) return;

            // Check if player has moved forward enough to spawn next chunk
            Vector3 playerPos = playerTransform.position;
            int guard = 0;
            while ((_activeChunks.Count < maxActiveChunks || Vector3.Distance(_nextSpawnPos, playerPos) < (initialChunks - 1) * chunkLength) && guard++ < 32)
            {
                SpawnChunk(false);
            }

            // Recycle / despawn old chunks behind player
            if (_activeChunks.Count > 0)
            {
                DreamTrackChunk firstChunk = _activeChunks.Peek();
                if (firstChunk != null && Vector3.Distance(playerPos, firstChunk.transform.position) > despawnDistance)
                {
                    _activeChunks.Dequeue();
                    firstChunk.ClearChunk(playerPos, playerTransform.forward);
                }
            }
        }

        public void ResetSpawner()
        {
            while (_activeChunks.Count > 0)
            {
                var chunk = _activeChunks.Dequeue();
                if (chunk != null) chunk.ClearChunk();
            }

            _nextSpawnPos = Vector3.zero;
            _nextSpawnRot = Quaternion.identity;
            _straightSinceTurn = 0;
            _chunkCounter = 0;
            _lastOpenLane = 1;

            for (int i = 0; i < initialChunks; i++)
            {
                SpawnChunk(i < 2);
            }
        }

        private void SpawnChunk(bool isSafeZone)
        {
            bool makeJunction = enableTurns && !isSafeZone
                && _chunkCounter >= firstTurnAfterChunks
                && _straightSinceTurn >= minStraightChunks
                && Random.value < turnChance;
            if (makeJunction)
            {
                SpawnJunction();
                return;
            }
            _straightSinceTurn++;


            // 1. Create Chunk Root
            GameObject chunkGo = new GameObject($"TrackChunk_{_chunkCounter++}");
            chunkGo.transform.SetPositionAndRotation(_nextSpawnPos, _nextSpawnRot);
            chunkGo.transform.SetParent(transform);

            DreamTrackChunk chunk = chunkGo.AddComponent<DreamTrackChunk>();
            _activeChunks.Enqueue(chunk);

            // 2. Instantiate Road
            if (roadPrefab != null)
            {
                GameObject road = Instantiate(roadPrefab, chunkGo.transform);
                road.transform.localPosition = Vector3.zero;
                road.transform.localRotation = Quaternion.identity;

                // Ensure road has collider
                if (road.GetComponentInChildren<Collider>() == null)
                {
                    var col = road.AddComponent<BoxCollider>();
                    col.size = new Vector3(9f, 0.2f, chunkLength);
                    col.center = new Vector3(0f, -0.1f, chunkLength * 0.5f);
                }
            }

            // 3. Spawn Sidewalks & Scenery
            SpawnScenery(chunkGo.transform, chunk);

            // 4. Spawn Obstacles, Coins & Power-ups (if not in safe starting zone)
            if (!isSafeZone)
            {
                SpawnTrackContent(chunkGo.transform, chunk);
            }

            _nextSpawnPos += _nextSpawnRot * Vector3.forward * chunkLength;
        }

        private void SpawnJunction()
        {
            int dir = Random.value < 0.5f ? -1 : 1;
            float w = roadWidth;
            GameObject go = new GameObject($"TrackJunction_{_chunkCounter++}");
            go.transform.SetPositionAndRotation(_nextSpawnPos, _nextSpawnRot);
            go.transform.SetParent(transform);
            DreamTrackChunk chunk = go.AddComponent<DreamTrackChunk>();
            _activeChunks.Enqueue(chunk);
            if (junctionPrefab != null)
            {
                GameObject floor = Instantiate(junctionPrefab, go.transform);
                floor.transform.localPosition = Vector3.zero;
                floor.transform.localRotation = Quaternion.identity;
                floor.transform.localScale = new Vector3(dir < 0 ? -1f : 1f, 1f, 1f);
            }
            else
            {
                if(_junctionMat == null)
                {
                    _junctionMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                    _junctionMat.color = new Color(0.18f, 0.18f, 0.2f);
                }
                GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
                floor.name = "JunctionFloor";
                floor.transform.SetParent(go.transform, false);
                floor.transform.localPosition = new Vector3(0f, -0.1f, w * 0.5f);
                floor.transform.localScale = new Vector3(w, 0.2f, w);
                floor.GetComponent<Renderer>().sharedMaterial = _junctionMat;
            }
            GameObject wall = new GameObject("DeadEndWall");
            wall.transform.SetParent(go.transform, false);
            wall.transform.localPosition = new Vector3(0f, 2f, w + 0.5f);
            var wallCol = wall.AddComponent<BoxCollider>();
            wallCol.size = new Vector3(w + 4f, 4f, 1f);
            wall.AddComponent<DreamDeadEnd>();

            int flank = -dir;
            PlaceJunctionHouse(go.transform, chunk, new Vector3(0f, 0f, w + 6f), -90f);
            PlaceJunctionHouse(go.transform, chunk, new Vector3(flank * 12f, 0f, w + 6f), -90f);
            PlaceJunctionHouse(go.transform, chunk, new Vector3(flank * 10.5f, 0f, w * 0.5f), flank > 0 ? 0f : 180f);

            GameObject pivot = new GameObject("Pivot");
            pivot.transform.SetParent(go.transform, false);
            pivot.transform.localPosition = new Vector3(0f, 0f, w * 0.5f);

            GameObject zoneGo = new GameObject("TurnZone");
            zoneGo.transform.SetParent(go.transform, false);
            zoneGo.transform.localPosition = new Vector3(0f, 1.5f, (w - turnApproachDistance) * 0.5f);
            var zoneCol = zoneGo.AddComponent<BoxCollider>();
            zoneCol.isTrigger = true;
            zoneCol.size = new Vector3(w, 4f, w + turnApproachDistance);
            var zone = zoneGo.AddComponent<DreamTurnZone>();
            zone.Configure(pivot.transform, dir < 0, dir > 0);

            if (junctionPrefab == null) BuildJunctionSidewalks(go.transform, dir);
            _nextSpawnPos = go.transform.TransformPoint(new Vector3(dir * w * 0.5f, 0f, w * 0.5f));
            _nextSpawnRot = _nextSpawnRot * Quaternion.Euler(0f, 90f * dir, 0f);
            _straightSinceTurn = 0;
        }
        private void BuildJunctionSidewalks(Transform parent, int dir)
        {
            if (sidewalkPrefab == null) return;
            var mf = sidewalkPrefab.GetComponentInChildren<MeshFilter>();
            var mr = sidewalkPrefab.GetComponentInChildren<MeshRenderer>();
            if (mf == null || mf.sharedMesh == null || mr == null) return;

            Bounds b = mf.sharedMesh.bounds;
            float w = roadWidth;
            float halfTotal = Mathf.Max(Mathf.Abs(b.min.x), Mathf.Abs(b.max.x));
            float sw = Mathf.Clamp(halfTotal - w * 0.5f, 0.5f, 6f); 
            float h = Mathf.Max(0.05f, b.size.y);
            float yc = b.center.y;
            Material mat = mr.sharedMaterial;
            EnsureFlatCubeMesh(mf.sharedMesh);

            Debug.Log($"[So do via he] rong sw={sw:F2} | cao h={h:F2} | tam y={yc:F2}");
            int flank = -dir; 

            float flankEdge = flank * (w * 0.5f + sw);
            float exitEdge = dir * (w * 0.5f);
            MakeSidewalkSlab(parent, mat,
                new Vector3((flankEdge + exitEdge) * 0.5f, yc, w + sw * 0.5f),
                new Vector3(Mathf.Abs(flankEdge - exitEdge), h, sw));

            MakeSidewalkSlab(parent, mat,
                new Vector3(flank * (w * 0.5f + sw * 0.5f), yc, w * 0.5f),
                new Vector3(sw, h, w));
        }

        private void MakeSidewalkSlab(Transform parent, Material mat, Vector3 localPos, Vector3 size)
        {
            GameObject slab = new GameObject("JunctionSidewalk");
            slab.transform.SetParent(parent, false);
            slab.transform.localPosition = localPos;
            slab.transform.localScale = size;
            slab.AddComponent<MeshFilter>().sharedMesh = _flatCubeMesh;
            slab.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        private void EnsureFlatCubeMesh(Mesh src)
        {
            if (_flatCubeMesh != null) return;

            Mesh cube = Instantiate(Resources.GetBuiltinResource<Mesh>("Cube.fbx"));
            Vector2 uv = Vector2.zero;

            if (src != null && src.isReadable)
            {
                Vector3[] v = src.vertices;
                Vector2[] u = src.uv;
                if (u != null && u.Length == v.Length && v.Length > 0)
                {
                    int top = 0;
                    for (int i = 1; i < v.Length; i++) if (v[i].y > v[top].y) top = i;
                    uv = u[top];
                }
            }

            Vector2[] uvs = new Vector2[cube.vertexCount];
            for (int i = 0; i < uvs.Length; i++) uvs[i] = uv;
            cube.uv = uvs;
            _flatCubeMesh = cube;
        }
        private void PlaceJunctionHouse(Transform parent, DreamTrackChunk chunk, Vector3 localPos, float rotY)
        {
            if (buildingPrefabs == null || buildingPrefabs.Length == 0) return;
            GameObject prefab = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];
            if (prefab == null) return;
            GameObject house = Instantiate(prefab, parent);
            house.transform.localPosition = localPos;
            house.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
            chunk.RegisterSpawnedObject(house);
        }

        private void SpawnScenery(Transform chunkTransform, DreamTrackChunk chunk)
        {
            // Sidewalk prefab is already authored centered at X=0 matching Street.prefab
            if (sidewalkPrefab != null)
            {
                GameObject sidewalk = Instantiate(sidewalkPrefab, chunkTransform);
                sidewalk.transform.localPosition = new Vector3(0f, 0f, chunkLength * 0.5f);
                sidewalk.transform.localRotation = Quaternion.identity;
                chunk.RegisterSpawnedObject(sidewalk);
            }

            // Left sidewalk props & houses
            SpawnSideScenery(chunkTransform, chunk, -1);

            // Right sidewalk props & houses
            SpawnSideScenery(chunkTransform, chunk, 1);
        }

        private void SpawnSideScenery(Transform chunkTransform, DreamTrackChunk chunk, int sideSign)
        {
            float houseX = sideSign * 10.5f;

            // Building / Houses along the chunk (facing inward toward the road)
            if (buildingPrefabs != null && buildingPrefabs.Length > 0)
            {
                for (float z = 6f; z < chunkLength; z += 12f)
                {
                    GameObject prefab = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];
                    if (prefab != null)
                    {
                        GameObject house = Instantiate(prefab, chunkTransform);
                        float rotY = (sideSign > 0) ? 0f : 180f;
                        house.transform.localPosition = new Vector3(houseX, 0f, z);
                        house.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
                        chunk.RegisterSpawnedObject(house);
                    }
                }
            }

            // Sidewalk Props: Trees, electrical boxes, trash bins (skip any Flag if present in old scene data)
            if (propPrefabs != null && propPrefabs.Length > 0)
            {
                for (float z = 3f; z < chunkLength; z += 8f)
                {
                    if (Random.value < 0.55f)
                    {
                        GameObject propPrefab = propPrefabs[Random.Range(0, propPrefabs.Length)];
                        if (propPrefab != null && !propPrefab.name.ToLowerInvariant().Contains("flag"))
                        {
                            GameObject prop = Instantiate(propPrefab, chunkTransform);
                            float propX = sideSign * Random.Range(5.4f, 6.2f);
                            float propRotY = propPrefab.name.ToLowerInvariant().Contains("tree")
                                ? Random.Range(0f, 360f)
                                : (sideSign > 0 ? 0f : 180f);
                            prop.transform.localPosition = new Vector3(propX, 0f, z);
                            prop.transform.localRotation = Quaternion.Euler(0f, propRotY, 0f);
                            chunk.RegisterSpawnedObject(prop);
                        }
                    }
                }
            }
        }

        private void SpawnTrackContent(Transform chunkTransform, DreamTrackChunk chunk)
        {
            // Divide chunk into 2 well-spaced sections (18m apart)
            float[] zSections = { chunkLength * 0.25f, chunkLength * 0.75f };

            foreach (float zPos in zSections)
            {
                // CRUCIAL SUBWAY SURFERS RULE:
                // Shift safe lane by at most 1 lane per section so player is never trapped.
                int openLane = Mathf.Clamp(_lastOpenLane + Random.Range(-1, 2), 0, 2);
                bool spawnedAnyObstacle = false;

                // Ramp obstacle chance gently with distance
                float dist = _chunkCounter * chunkLength;
                float effectiveObstacleChance = Mathf.Lerp(obstacleChance, Mathf.Min(0.88f, obstacleChance + 0.22f), Mathf.Clamp01(dist / 1500f));

                if (Random.value < effectiveObstacleChance)
                {
                    // Decide which non-open lanes get an obstacle
                    List<int> candidateLanes = new List<int>(2);
                    for (int lane = 0; lane < 3; lane++)
                    {
                        if (lane != openLane && Random.value < 0.72f)
                            candidateLanes.Add(lane);
                    }

                    // Prevent 2 cars/buses from spawning side-by-side in the same section
                    bool spawnedCarOrBusInSection = false;
                    foreach (int lane in candidateLanes)
                    {
                        bool spawnedWide = SpawnObstacleAt(chunkTransform, chunk, lane, zPos, allowCarOrBus: !spawnedCarOrBusInSection);
                        if (spawnedWide) spawnedCarOrBusInSection = true;
                        spawnedAnyObstacle = true;
                    }
                }

                // Spawn Coins in the open lane
                if (Random.value < coinRowChance)
                {
                    SpawnCoinsInLane(chunkTransform, chunk, openLane, zPos);
                }

                // Occasionally spawn a Power-up in the open lane
                float puChance = GetPowerUpChance();
                if (Random.value < (spawnedAnyObstacle ? puChance * 0.65f : puChance))
                {
                    SpawnPowerUpAt(chunkTransform, chunk, openLane, zPos + 4.5f);
                }

                _lastOpenLane = openLane;
            }
        }

        private bool SpawnObstacleAt(Transform chunkTransform, DreamTrackChunk chunk, int lane, float zPos, bool allowCarOrBus)
        {
            float laneX = (lane - 1) * laneOffset;

            GameObject obstaclePrefab = null;
            bool isCarOrBus = false;

            // Collect bike-only prefabs from mediumObstaclePrefabs so we can avoid 2 cars/buses side-by-side
            List<GameObject> bikePrefabs = new List<GameObject>();
            List<GameObject> carPrefabs = new List<GameObject>();
            if (mediumObstaclePrefabs != null)
            {
                foreach (var p in mediumObstaclePrefabs)
                {
                    if (p == null) continue;
                    string n = p.name.ToLowerInvariant();
                    if (n.Contains("vios") || n.Contains("car") || n.Contains("bus") || n.Contains("truck"))
                        carPrefabs.Add(p);
                    else
                        bikePrefabs.Add(p);
                }
            }

            if (allowCarOrBus)
            {
                float roll = Random.value;
                if (roll < 0.42f && bigObstaclePrefabs != null && bigObstaclePrefabs.Length > 0)
                {
                    obstaclePrefab = bigObstaclePrefabs[Random.Range(0, bigObstaclePrefabs.Length)];
                    isCarOrBus = true;
                }
                else if (roll < 0.65f && carPrefabs.Count > 0)
                {
                    obstaclePrefab = carPrefabs[Random.Range(0, carPrefabs.Count)];
                    isCarOrBus = true;
                }
                else if (bikePrefabs.Count > 0)
                {
                    obstaclePrefab = bikePrefabs[Random.Range(0, bikePrefabs.Count)];
                }
                else if (mediumObstaclePrefabs != null && mediumObstaclePrefabs.Length > 0)
                {
                    obstaclePrefab = mediumObstaclePrefabs[Random.Range(0, mediumObstaclePrefabs.Length)];
                }
            }
            else
            {
                // Second obstacle in the same section: prefer a motorbike instead of another car/bus
                if (bikePrefabs.Count > 0)
                {
                    obstaclePrefab = bikePrefabs[Random.Range(0, bikePrefabs.Count)];
                }
                else if (mediumObstaclePrefabs != null && mediumObstaclePrefabs.Length > 0)
                {
                    obstaclePrefab = mediumObstaclePrefabs[Random.Range(0, mediumObstaclePrefabs.Length)];
                }
            }

            if (obstaclePrefab != null)
            {
                GameObject obs = Instantiate(obstaclePrefab, chunkTransform);
                obs.transform.localPosition = new Vector3(laneX, 0f, zPos);
                obs.transform.localRotation = Quaternion.identity;

                AttachRiderIfMotorbike(obs, obstaclePrefab.name);

                // Randomize movement type
                ObstacleMovementType movementType;
                float roll = Random.value;
                if (roll < 0.15f)
                    movementType = ObstacleMovementType.Backward;
                else if (roll < 0.35f)
                    movementType = ObstacleMovementType.Stationary;
                else
                    movementType = ObstacleMovementType.Forward;

                float vehicleSpeed = 0f;
                switch (movementType)
                {
                    case ObstacleMovementType.Forward:
                        vehicleSpeed = isCarOrBus ? Random.Range(4.0f, 6.5f) : Random.Range(5.5f, 8.5f);
                        break;
                    case ObstacleMovementType.Stationary:
                        vehicleSpeed = 0f;
                        break;
                    case ObstacleMovementType.Backward:
                        vehicleSpeed = isCarOrBus ? -Random.Range(2.0f, 4.0f) : -Random.Range(2.5f, 5.0f);
                        break;
                }

                var dreamObs = obs.GetComponent<DreamObstacle>();
                if (dreamObs == null) dreamObs = obs.AddComponent<DreamObstacle>();
                dreamObs.Configure(ObstaclePassType.MustDodge, vehicleSpeed);

                // Optionally, if DreamObstacle supports movement type, set it here:
                // dreamObs.SetMovementType(movementType);

                var col = obs.GetComponentInChildren<Collider>();
                if (col == null)
                {
                    var box = obs.AddComponent<BoxCollider>();
                    box.size = new Vector3(2.2f, 2.5f, 4f);
                    box.center = new Vector3(0f, 1.25f, 0f);
                }

                chunk.RegisterSpawnedObject(obs);
            }

            return isCarOrBus;
        }


        private void AttachRiderIfMotorbike(GameObject bikeGo, string prefabName)
        {
            string lower = prefabName.ToLowerInvariant();
            bool isBike = lower.Contains("wave") || lower.Contains("lead") || lower.Contains("shipper") || lower.Contains("dream") || lower.Contains("bike");
            if (!isBike) return;

            GameObject riderPrefab = null;
            if (lower.Contains("lead") && ninjaLeadDriverPrefab != null)
            {
                riderPrefab = ninjaLeadDriverPrefab;
            }
            else if (lower.Contains("shipper") && shipperDriverPrefab != null)
            {
                riderPrefab = shipperDriverPrefab;
            }
            else if (driverPrefabs != null && driverPrefabs.Length > 0)
            {
                riderPrefab = driverPrefabs[Random.Range(0, driverPrefabs.Length)];
            }

            if (riderPrefab == null) return;

            GameObject rider = Instantiate(riderPrefab, bikeGo.transform);
            rider.transform.localPosition = Vector3.zero;
            rider.transform.localRotation = Quaternion.identity;
            foreach (var col in rider.GetComponentsInChildren<Collider>())
            {
                col.enabled = false;
            }
        }

        private void SpawnCoinsInLane(Transform chunkTransform, DreamTrackChunk chunk, int lane, float centerZ)
        {
            if (coinPrefab == null) return;
            float laneX = (lane - 1) * laneOffset;
            int count = 4;
            float spacing = 2.2f;
            float startZ = centerZ - (count * spacing * 0.5f);

            for (int i = 0; i < count; i++)
            {
                GameObject coin = Instantiate(coinPrefab, chunkTransform);
                coin.transform.localPosition = new Vector3(laneX, 0.9f, startZ + (i * spacing));
                coin.transform.localRotation = Quaternion.identity;

                // Ensure Coin component & trigger collider
                if (coin.GetComponent<DreamCoin>() == null) coin.AddComponent<DreamCoin>();
                var col = coin.GetComponent<Collider>();
                if (col == null) col = coin.AddComponent<SphereCollider>();
                col.isTrigger = true;

                chunk.RegisterSpawnedObject(coin);
            }
        }

        private void SpawnCoinJumpArc(Transform chunkTransform, DreamTrackChunk chunk, float laneX, float obsZ)
        {
            if (coinPrefab == null) return;
            int count = 5;
            float spacing = 1.8f;
            float startZ = obsZ - 3.6f;

            for (int i = 0; i < count; i++)
            {
                float z = startZ + (i * spacing);
                float progress = (float)i / (count - 1); // 0 to 1
                float arcY = 1.0f + Mathf.Sin(progress * Mathf.PI) * 2.2f; // parabolic arc up to 3.2m

                GameObject coin = Instantiate(coinPrefab, chunkTransform);
                coin.transform.localPosition = new Vector3(laneX, arcY, z);
                coin.transform.localRotation = Quaternion.identity;

                if (coin.GetComponent<DreamCoin>() == null) coin.AddComponent<DreamCoin>();
                var col = coin.GetComponent<Collider>();
                if (col == null) col = coin.AddComponent<SphereCollider>();
                col.isTrigger = true;

                chunk.RegisterSpawnedObject(coin);
            }
        }
        private float GetPowerUpChance()
        {
            float mult = DreamGameManager.Instance != null ? DreamGameManager.Instance.GetPowerUpMultiplier() : 1f;
            return Mathf.Min(1f, powerUpChance * mult);
        }
        private void SpawnPowerUpAt(Transform chunkTransform, DreamTrackChunk chunk, int lane, float zPos)
        {
            float laneX = (lane - 1) * laneOffset;
            GameObject[] availablePowerUps = { magnetPrefab, shieldPrefab, nitroPrefab };
            List<GameObject> validPrefabs = new List<GameObject>();
            foreach (var p in availablePowerUps) if (p != null) validPrefabs.Add(p);

            if (validPrefabs.Count == 0) return;

            GameObject selectedPrefab = validPrefabs[Random.Range(0, validPrefabs.Count)];
            GameObject pu = Instantiate(selectedPrefab, chunkTransform);
            pu.transform.localPosition = new Vector3(laneX, 1.1f, zPos);
            pu.transform.localRotation = Quaternion.identity;

            var powerUpComp = pu.GetComponent<DreamPowerUp>();
            if (powerUpComp == null) powerUpComp = pu.AddComponent<DreamPowerUp>();

            string pName = selectedPrefab.name.ToLower();
            float magnetDuration = DreamGameManager.Instance != null ? DreamGameManager.Instance.GetMagnetDuration() : 8f;
            float nitroDuration = DreamGameManager.Instance != null ? DreamGameManager.Instance.GetNitroDuration() : 6f;

            if (pName.Contains("shield"))
            {
                powerUpComp.SetPowerUpType(DreamPowerUpType.Shield);
            }
            else if (pName.Contains("nitro") || pName.Contains("missile") || pName.Contains("rocket"))
            {
                powerUpComp.SetPowerUpType(DreamPowerUpType.Nitro, nitroDuration);
            }
            else
            {
                powerUpComp.SetPowerUpType(DreamPowerUpType.Magnet, magnetDuration);
            }

            var col = pu.GetComponent<Collider>();
            if (col == null) col = pu.AddComponent<SphereCollider>();
            col.isTrigger = true;

            chunk.RegisterSpawnedObject(pu);
        }
    }
}
