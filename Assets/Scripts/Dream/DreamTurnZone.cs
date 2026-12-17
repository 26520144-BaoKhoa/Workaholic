using UnityEngine;

namespace Workaholic.Dream
{
    public class DreamTurnZone : MonoBehaviour
    {
        public Transform Pivot { get; private set; }
        public bool AllowLeft { get; private set; }
        public bool AllowRight { get; private set; }

        public void Configure(Transform pivot, bool allowLeft, bool allowRight)
        {
            Pivot = pivot;
            AllowLeft = allowLeft;
            AllowRight = allowRight;
        }
        public bool Allows(int dir) => dir < 0 ? AllowLeft : AllowRight;
        void Start()
        {
        
        }

        void Update()
        {
        
        }  
    }
}

