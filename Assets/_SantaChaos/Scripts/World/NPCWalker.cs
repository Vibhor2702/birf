using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// GTA-style pedestrian: wanders, panics and runs when hurt, ragdoll-flops when hit,
    /// gets back up after a few seconds (cartoon rules, nobody really dies).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class NPCWalker : MonoBehaviour
    {
        public float WalkSpeed = 2f;
        public float RunSpeed = 6f;
        public Vector3 HomeCenter;
        public float HomeRadius = 130f;

        Rigidbody rb;
        Health hp;
        ProceduralAnimator anim;
        Vector3 dir;
        float turnTimer, knocked, panic;

        static readonly string[] Barks = { "bro what", "skibidi?!", "not the drip!", "OHIO MOMENT", "call my mom", "ratio'd" };

        public static NPCWalker Create(Transform parent, Vector3 pos)
        {
            var go = new GameObject("NPC");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 1.8f;
            col.radius = 0.3f;
            col.center = Vector3.up * 0.9f;
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = 60f;
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            var hp = go.AddComponent<Health>();
            hp.Team = Team.Neutral;
            hp.SetMax(40f);

            string hat = HumanoidBuilder.Hats[Random.Range(0, HumanoidBuilder.Hats.Length)];
            var skin = Color.Lerp(new Color(1f, 0.85f, 0.7f), new Color(0.4f, 0.25f, 0.15f), Random.value);
            var npc = go.AddComponent<NPCWalker>();
            npc.anim = HumanoidBuilder.Build(go.transform, Random.Range(1.6f, 2f),
                Palette.Random(Palette.ClothesColors), Palette.Random(Palette.ClothesColors), skin, 0.16f, hat);
            npc.WalkSpeed = Random.Range(1.5f, 2.8f);
            return npc;
        }

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            hp = GetComponent<Health>();
            hp.OnDamaged += (amount, knock) => Knock(knock + Vector3.up * 2f);
            hp.OnDied += () => knocked = 6f;
            dir = Quaternion.Euler(0, Random.Range(0, 360f), 0) * Vector3.forward;
        }

        public void Knock(Vector3 v)
        {
            rb.constraints = RigidbodyConstraints.None;
            rb.AddForce(v, ForceMode.VelocityChange);
            rb.AddTorque(Random.insideUnitSphere * 5f, ForceMode.VelocityChange);
            knocked = Mathf.Max(knocked, 2.5f);
            panic = 8f;
            if (Random.value < 0.3f && GameManager.I && GameManager.I.Hud)
                GameManager.I.Hud.Toast("NPC: \"" + Barks[Random.Range(0, Barks.Length)] + "\"", 1.2f);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (knocked > 0f)
            {
                knocked -= dt;
                if (knocked <= 0f) StandUp();
                return;
            }

            float speed = WalkSpeed;
            var player = GameManager.I ? GameManager.I.Player : null;
            if (panic > 0f && player)
            {
                panic -= dt;
                Vector3 away = transform.position - player.transform.position;
                away.y = 0;
                if (away.sqrMagnitude > 0.01f) dir = away.normalized;
                speed = RunSpeed;
            }
            else
            {
                turnTimer -= dt;
                Vector3 toHome = HomeCenter - transform.position; toHome.y = 0;
                if (toHome.magnitude > HomeRadius) dir = toHome.normalized;
                else if (turnTimer <= 0f)
                {
                    turnTimer = Random.Range(2f, 6f);
                    dir = Quaternion.Euler(0, Random.Range(-100f, 100f), 0) * dir;
                }
            }

            if (Physics.Raycast(transform.position + Vector3.up * 0.8f, dir, 1.2f, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                dir = Quaternion.Euler(0, Random.Range(100f, 260f), 0) * dir;

            rb.linearVelocity = new Vector3(dir.x * speed, rb.linearVelocity.y, dir.z * speed);
            if (dir.sqrMagnitude > 0.01f)
                rb.MoveRotation(Quaternion.Slerp(rb.rotation, Quaternion.LookRotation(dir), 8f * dt));
        }

        void Update()
        {
            if (anim) anim.Tick(knocked > 0 ? 0 : (panic > 0 ? 0.8f : 0.3f), knocked <= 0, Time.deltaTime);
        }

        void StandUp()
        {
            if (hp.IsDead) hp.ResetFull();
            rb.constraints = RigidbodyConstraints.FreezeRotation;
            rb.angularVelocity = Vector3.zero;
            Vector3 f = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
            transform.rotation = Quaternion.LookRotation(f.sqrMagnitude > 0.01f ? f : Vector3.forward);
            transform.position += Vector3.up * 0.5f;
        }
    }
}
