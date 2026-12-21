using UnityEngine;

namespace SantaLost
{
    /// <summary>Spawns a parked placeholder car here when the scene starts (cars are built at runtime).</summary>
    public sealed class CarSpawnPoint : MonoBehaviour
    {
        public Color paint = new Color(0.95f, 0.8f, 0.2f);

        void Start() => Vehicle.Create(transform.position, transform.rotation, paint, "ParkedCar", transform.parent);
    }
}
