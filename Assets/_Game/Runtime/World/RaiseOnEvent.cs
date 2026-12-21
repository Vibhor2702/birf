using UnityEngine;

namespace SantaLost
{
    /// <summary>Slides an object up (or down, with a negative value) once Raise() is called by a switch.</summary>
    public sealed class RaiseOnEvent : MonoBehaviour
    {
        public float raiseBy = 5f;
        public float speed = 4f;

        float remaining;

        public void Raise() => remaining = raiseBy;

        void Update()
        {
            if (Mathf.Approximately(remaining, 0f)) return;
            float step = Mathf.Sign(remaining) * Mathf.Min(Mathf.Abs(remaining), speed * Time.deltaTime);
            transform.position += Vector3.up * step;
            remaining -= step;
        }
    }
}
