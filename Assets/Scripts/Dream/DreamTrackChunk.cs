using System.Collections.Generic;
using UnityEngine;

namespace Workaholic.Dream
{
    public class DreamTrackChunk : MonoBehaviour
    {
        [SerializeField] private float chunkLength = 36f;
        public float ChunkLength => chunkLength;

        private readonly List<GameObject> _spawnedObjects = new List<GameObject>();

        public void RegisterSpawnedObject(GameObject go)
        {
            if (go != null) _spawnedObjects.Add(go);
        }

        public void ClearChunk(float keepObstaclesAboveZ = float.NegativeInfinity)
        {
            foreach (var go in _spawnedObjects)
            {
                if (go == null) continue;

                if (go.GetComponent<DreamObstacle>() != null && go.transform.position.z > keepObstaclesAboveZ)
                {
                    // Vehicle drove ahead of this chunk; detach so it doesn't vanish in front of player
                    go.transform.SetParent(null, true);
                    continue;
                }

                Destroy(go);
            }
            _spawnedObjects.Clear();
            Destroy(gameObject);
        }
    }
}
