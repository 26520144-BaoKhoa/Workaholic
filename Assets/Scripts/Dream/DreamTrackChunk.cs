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
            ClearChunk(Vector3.zero, Vector3.forward, false);
        }

        public void ClearChunk(Vector3 playerPos, Vector3 playerForward)
        {
            ClearChunk(playerPos, playerForward, true);
        }

        private void ClearChunk(Vector3 playerPos, Vector3 playerForward, bool keepNearOstacles)
        {
            foreach (var go in _spawnedObjects)
            {
                if (go == null) continue;

                if (keepNearOstacles && go.GetComponent<DreamObstacle>() != null && Vector3.Dot(go.transform.position - playerPos, playerForward) > -15f)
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
