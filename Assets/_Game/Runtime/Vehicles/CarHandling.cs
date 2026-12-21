using UnityEngine;

namespace SantaLost
{
    /// <summary>Arcade handling for one car type. Not a simulation: ten numbers that feel right.</summary>
    [CreateAssetMenu(menuName = "Santa Lost/Car Handling")]
    public sealed class CarHandling : ScriptableObject
    {
        public float mass = 1100f;
        public float topSpeed = 32f;
        public float aiTopSpeed = 11f;
        public float acceleration = 26f;
        public float reverseSpeed = 10f;
        public float brake = 30f;
        [Tooltip("Degrees per second at full speed.")]
        public float turnRate = 120f;
        [Tooltip("How hard sideways sliding is cancelled (per second).")]
        public float grip = 8f;
        public float handbrakeGrip = 1.8f;
        [Tooltip("How fast the car reaches the wanted turning speed. Low = boat, high = go-kart.")]
        public float steerResponse = 9f;
        [Header("Suspension")]
        public float springHz = 2.4f;
        [Range(0.1f, 1f)] public float springDamping = 0.45f;

        public static CarHandling Default()
        {
            var h = CreateInstance<CarHandling>();
            h.name = "DefaultCar";
            return h;
        }
    }
}
