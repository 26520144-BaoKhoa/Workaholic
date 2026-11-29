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

        [Header("Obstacle Prefabs")]
        [SerializeField] private GameObject[] bigObstaclePrefabs;    // Bus, Corrugated Truck
        [SerializeField] private GameObject[] mediumObstaclePrefabs; // Vios, Oncoming bikes
        [SerializeField] private GameObject[] lowObstaclePrefabs;    // Barriers, Plates (Jumpable)
        [SerializeField] private GameObject[] highObstaclePrefabs;   // Overhead signs/bars (Slideable)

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
        private float _nextSpawnZ = 0f;
        private int _chunkCounter = 0;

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
            float playerZ = playerTransform.position.z;
            while (_activeChunks.Count < maxActiveChunks || _nextSpawnZ - playerZ < (initialChunks - 1) * chunkLength)
            {
                SpawnChunk(false);
            }

            // Recycle / despawn old chunks behind player
            if (_activeChunks.Count > 0)
            {
                DreamTrackChunk firstChunk = _activeChunks.Peek();
                if (firstChunk != null && playerZ - firstChunk.transform.position.z > despawnDistance)
                {
                    _activeChunks.Dequeue();
                    firstChunk.ClearChunk();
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

            _nextSpawnZ = 0f;
            _chunkCounter = 0;

            for (int i = 0; i < initialChunks; i++)
            {
                SpawnChunk(i < 2);
            }
        }

        private void SpawnChunk(bool isSafeZone)
        {
            // 1. Create Chunk Root
            GameObject chunkGo = new GameObject($"TrackChunk_{_chunkCounter++}");
            chunkGo.transform.position = new Vector3(0f, 0f, _nextSpawnZ);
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

            _nextSpawnZ += chunkLength;
        }

        private void SpawnScenery(Transform chunkTransform, DreamTrackChunk chunk)
        {
            // Left sidewalk (X = -4.5 to -8.0)
            SpawnSideScenery(chunkTransform, chunk, -1);

            // Right sidewalk (X = 4.5 to 8.0)
            SpawnSideScenery(chunkTransform, chunk, 1);
        }

        private void SpawnSideScenery(Transform chunkTransform, DreamTrackChunk chunk, int sideSign)
        {
            float sideX = sideSign * 5.8f;
            float houseX = sideSign * 8.5f;

            // Sidewalk tile
            if (sidewalkPrefab != null)
            {
                GameObject sidewalk = Instantiate(sidewalkPrefab, chunkTransform);
                sidewalk.transform.localPosition = new Vector3(sideX, 0f, chunkLength * 0.5f);
                if (sideSign < 0) sidewalk.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                chunk.RegisterSpawnedObject(sidewalk);
            }

            // Building / Houses along the chunk
            if (buildingPrefabs != null && buildingPrefabs.Length > 0)
            {
                for (float z = 6f; z < chunkLength; z += 12f)
                {
                    GameObject prefab = buildingPrefabs[Random.Range(0, buildingPrefabs.Length)];
                    if (prefab != null)
                    {
                        GameObject house = Instantiate(prefab, chunkTransform);
                        float rotY = (sideSign > 0) ? -90f : 90f;
                        house.transform.localPosition = new Vector3(houseX, 0f, z);
                        house.transform.localRotation = Quaternion.Euler(0f, rotY, 0f);
                        chunk.RegisterSpawnedObject(house);
                    }
                }
            }

            // Sidewalk Props: Trees, electrical boxes, trash bins
            if (propPrefabs != null && propPrefabs.Length > 0)
            {
                for (float z = 3f; z < chunkLength; z += 8f)
                {
                    if (Random.value < 0.6f)
                    {
                        GameObject propPrefab = propPrefabs[Random.Range(0, propPrefabs.Length)];
                        if (propPrefab != null)
                        {
                            GameObject prop = Instantiate(propPrefab, chunkTransform);
                            float propX = sideSign * Random.Range(5.2f, 6.4f);
                            prop.transform.localPosition = new Vector3(propX, 0f, z);
                            prop.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                            chunk.RegisterSpawnedObject(prop);
                        }
                    }
                }
            }
        }

        private void SpawnTrackContent(Transform chunkTransform, DreamTrackChunk chunk)
        {
            // Divide chunk into 2 sections (z = 8 and z = 22) to place obstacles and items
            float[] zSections = { chunkLength * 0.25f, chunkLength * 0.65f };

            foreach (float zPos in zSections)
            {
                // CRUCIAL SUBWAY SURFERS RULE:
                // We have 3 lanes: 0 (Left), 1 (Middle), 2 (Right).
                // At least ONE lane MUST always remain completely open/clear!
                // Max 2 lanes can have obstacles.

                int openLane = Random.Range(0, 3); // Guaranteed safe lane
                bool spawnedAnyObstacle = false;

                // Ramp obstacle chance gently with distance (0.55 -> 0.85)
                float dist = playerTransform != null ? Mathf.Max(0f, playerTransform.position.z) : 0f;
                float effectiveObstacleChance = Mathf.Lerp(obstacleChance, Mathf.Min(0.88f, obstacleChance + 0.22f), Mathf.Clamp01(dist / 1500f));

                if (Random.value < effectiveObstacleChance)
                {
                    for (int lane = 0; lane < 3; lane++)
                    {
                        if (lane == openLane) continue; // Keep open!

                        // Decide whether to place obstacle in this lane
                        if (Random.value < 0.72f)
                        {
                            SpawnObstacleAt(chunkTransform, chunk, lane, zPos);
                            spawnedAnyObstacle = true;
                        }
                    }
                }

                // Spawn Coins in the open lane or over jumpable obstacles
                if (Random.value < coinRowChance)
                {
                    SpawnCoinsInLane(chunkTransform, chunk, openLane, zPos);
                }

                // Occasionally spawn a Power-up in the open lane
                if (Random.value < (spawnedAnyObstacle ? powerUpChance * 0.65f : powerUpChance))
                {
                    SpawnPowerUpAt(chunkTransform, chunk, openLane, zPos + 5f);
                }
            }
        }

        private void SpawnObstacleAt(Transform chunkTransform, DreamTrackChunk chunk, int lane, float zPos)
        {
            float laneX = (lane - 1) * laneOffset;

            // Randomly choose obstacle type:
            // 40% Big (Bus/Truck), 30% Medium (Car/Bike), 18% Low (Jumpable), 12% High (Slideable)
            float roll = Random.value;
            GameObject obstaclePrefab = null;
            ObstaclePassType passType = ObstaclePassType.MustDodge;
            float oncomingSpeed = 0f;

            if (roll < 0.40f && bigObstaclePrefabs != null && bigObstaclePrefabs.Length > 0)
            {
                obstaclePrefab = bigObstaclePrefabs[Random.Range(0, bigObstaclePrefabs.Length)];
                passType = ObstaclePassType.MustDodge;
            }
            else if (roll < 0.70f && mediumObstaclePrefabs != null && mediumObstaclePrefabs.Length > 0)
            {
                obstaclePrefab = mediumObstaclePrefabs[Random.Range(0, mediumObstaclePrefabs.Length)];
                passType = ObstaclePassType.MustDodge;
                if (Random.value < 0.45f) oncomingSpeed = Random.Range(4.5f, 8.5f);
            }
            else if (roll < 0.88f && lowObstaclePrefabs != null && lowObstaclePrefabs.Length > 0)
            {
                obstaclePrefab = lowObstaclePrefabs[Random.Range(0, lowObstaclePrefabs.Length)];
                passType = ObstaclePassType.MustJump;
            }
            else if (highObstaclePrefabs != null && highObstaclePrefabs.Length > 0)
            {
                obstaclePrefab = highObstaclePrefabs[Random.Range(0, highObstaclePrefabs.Length)];
                passType = ObstaclePassType.MustSlide;
            }
            else if (lowObstaclePrefabs != null && lowObstaclePrefabs.Length > 0)
            {
                obstaclePrefab = lowObstaclePrefabs[Random.Range(0, lowObstaclePrefabs.Length)];
                passType = ObstaclePassType.MustJump;
            }

            if (obstaclePrefab != null)
            {
                GameObject obs = Instantiate(obstaclePrefab, chunkTransform);
                float spawnY = (passType == ObstaclePassType.MustSlide) ? 1.35f : 0f;
                obs.transform.localPosition = new Vector3(laneX, spawnY, zPos);
                obs.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Facing player

                // Ensure Obstacle component is attached & configured
                var dreamObs = obs.GetComponent<DreamObstacle>();
                if (dreamObs == null) dreamObs = obs.AddComponent<DreamObstacle>();
                dreamObs.Configure(passType, oncomingSpeed);

                // Ensure proper collider is present
                var col = obs.GetComponentInChildren<Collider>();
                if (col == null)
                {
                    var box = obs.AddComponent<BoxCollider>();
                    if (passType == ObstaclePassType.MustJump)
                    {
                        box.size = new Vector3(2.1f, 0.85f, 1.0f);
                        box.center = new Vector3(0f, 0.425f, 0f);
                    }
                    else if (passType == ObstaclePassType.MustSlide)
                    {
                        box.size = new Vector3(2.3f, 1.2f, 1.2f);
                        box.center = new Vector3(0f, 0.6f, 0f);
                    }
                    else
                    {
                        box.size = new Vector3(2.2f, 2.5f, 4f);
                        box.center = new Vector3(0f, 1.25f, 0f);
                    }
                }
                else if (passType == ObstaclePassType.MustSlide)
                {
                    col.isTrigger = true;
                }

                chunk.RegisterSpawnedObject(obs);

                // If obstacle is jumpable, spawn an arc of coins over it!
                if (passType == ObstaclePassType.MustJump && coinPrefab != null)
                {
                    SpawnCoinJumpArc(chunkTransform, chunk, laneX, zPos);
                }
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
