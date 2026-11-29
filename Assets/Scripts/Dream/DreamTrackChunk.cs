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

        public void ClearChunk()
        {
            foreach (var go in _spawnedObjects)
            {
                if (go != null) Destroy(go);
            }
            _spawnedObjects.Clear();
            Destroy(gameObject);
        }
    }
}
