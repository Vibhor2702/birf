using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// The Grinch boss. 3 phases by HP:
    ///   Phase 1 (100-66%): lobs coal, walks up and swipes.
    ///   Phase 2 (66-33%) : + charge attack (gets dizzy after = free hits), + jump-slam shockwave rings (jump over them!).
    ///   Phase 3 (<33%)   : faster, present-bomb volleys, summons Lanky minions.
    /// Every attack has a wind-up "tell" so players can react. Tweak numbers in the fields below.
    /// </summary>
    public class GrinchBoss : MonoBehaviour
    {
        public float WalkSpeed = 4.5f;
        public float ChargeSpeed = 24f;
        public float ArenaRadius = 30f;
        public System.Action OnDefeated;

        enum S { Intro, Idle, Walk, Throw, SwipeWindup, ChargeWindup, Charging, Dizzy, SlamJump, Summon, Dead }

        S state = S.Intro;
        float t, summonCd = 8f;
        int phase = 1, thrown;
        bool hitThisAttack;
        Vector3 chargeDir, slamFrom, slamTo;
        Health hp;
        ProceduralAnimator anim;
        Level4_GrinchBoss level;

        static readonly string[] Taunts =
        {
            "Grinch: \"Your aura is NEGATIVE.\"",
            "Grinch: \"I stole the gifts AND the vibes.\"",
            "Grinch: \"Ratio + no presents + touch grass.\"",
            "Grinch: \"Okay NOW I'm mad.\"",
        };

        public static GrinchBoss Create(Transform parent, Level4_GrinchBoss level, Vector3 pos, float maxHp)
        {
            var go = Prim.Empty(parent, "Grinch", pos);
            var col = go.AddComponent<CapsuleCollider>();
            col.height = 5f; col.radius = 1.3f; col.center = Vector3.up * 2.5f;
            var hp = go.AddComponent<Health>();
            hp.Team = Team.Enemy;
            hp.SetMax(maxHp);

            var b = go.AddComponent<GrinchBoss>();
            b.level = level;
            b.hp = hp;
            b.ArenaRadius = level.ArenaRadius - 3f;
            Color fur = Palette.GrinchGreen;
            b.anim = HumanoidBuilder.Build(go.transform, 5f, fur, fur * 0.8f, fur, 0.3f);
            var body = b.anim.Body;
            Prim.Sphere(body, "Belly", new Vector3(0, 2.9f, 0.2f), new Vector3(1.9f, 1.8f, 1.5f), fur);
            var head = body.Find("Head");
            Vector3 hpos = head ? head.localPosition : Vector3.up * 4.6f;
            Prim.GlowBox(body, "EyeL", hpos + new Vector3(-0.22f, 0.12f, 0.4f), new Vector3(0.25f, 0.12f, 0.05f), Color.yellow);
            Prim.GlowBox(body, "EyeR", hpos + new Vector3(0.22f, 0.12f, 0.4f), new Vector3(0.25f, 0.12f, 0.05f), Color.yellow);
            Prim.Box(body, "Grin", hpos + new Vector3(0, -0.2f, 0.42f), new Vector3(0.7f, 0.08f, 0.05f), Palette.Black, false).transform.localRotation = Quaternion.Euler(0, 0, 8f);
            Prim.Cone(body, "SantaHat", hpos + new Vector3(0, 0.35f, 0), 0.45f, 1.2f, Palette.SantaRed).transform.localRotation = Quaternion.Euler(0, 0, -25f);
            Prim.Cylinder(body, "HatBrim", hpos + new Vector3(0, 0.38f, 0), new Vector3(0.95f, 0.08f, 0.95f), Color.white);
            foreach (var arm in new[] { b.anim.LeftArm, b.anim.RightArm })
                for (int f = -1; f <= 1; f++)
                    Prim.Box(arm, "Finger", new Vector3(f * 0.12f, -2.0f, 0.05f), new Vector3(0.06f, 0.5f, 0.06f), fur * 0.7f, false);
            b.anim.ArmRestEuler = new Vector3(-10f, 0, 12f);
            b.anim.SwingAngle = 25f;
            b.anim.StepRate = 6f;

            hp.OnDied += b.Die;
            return b;
        }

        void Update()
        {
            if (state == S.Dead) return;
            var p = GameManager.I ? GameManager.I.Player : null;
            if (!p) return;
            float dt = Time.deltaTime;
            t += dt;
            summonCd -= dt;

            int newPhase = hp.Fraction > 0.66f ? 1 : hp.Fraction > 0.33f ? 2 : 3;
            if (newPhase != phase)
            {
                phase = newPhase;
                GameManager.I.Hud.Toast(Taunts[Random.Range(0, Taunts.Length)], 2.5f);
                FX.Ring(transform.position + Vector3.up * 0.2f, Color.red, 6f, 0.5f);
            }
            GameManager.I.Hud.SetBoss("THE GRINCH", hp.Fraction);
            float mul = phase == 3 ? 1.35f : 1f;

            Vector3 toP = p.transform.position - transform.position; toP.y = 0;
            float dist = toP.magnitude;
            Vector3 dirP = dist > 0.01f ? toP / dist : transform.forward;
            float moving = 0f;

            switch (state)
            {
                case S.Intro:
                    Face(dirP, dt);
                    if (t > 2.5f) Go(S.Idle);
                    break;

                case S.Idle:
                    Face(dirP, dt);
                    if (t > 0.9f / mul) ChooseAttack(dist);
                    break;

                case S.Walk:
                    Face(dirP, dt);
                    transform.position += dirP * WalkSpeed * mul * dt;
                    moving = 0.5f;
                    if (dist < 5f) Go(S.SwipeWindup);
                    else if (t > 2.5f) Go(S.Idle);
                    break;

                case S.Throw:
                    Face(dirP, dt);
                    int volley = phase == 3 ? 5 : 3;
                    if (thrown < volley && t > 0.25f + thrown * 0.3f / mul)
                    {
                        thrown++;
                        anim.Punch(thrown % 2 == 0);
                        Vector3 from = transform.position + Vector3.up * 4f;
                        Vector3 target = p.transform.position + p.Velocity * 0.6f + Random.insideUnitSphere * (phase == 3 ? 4f : 1.5f);
                        target.y = 0.3f;
                        Color c = phase == 3 ? Palette.SantaRed : Palette.Black;
                        Projectile.Launch(level.transform, from, Projectile.BallisticVelocity(from, target, 1.1f, 20f), 20f, 12f, 2.5f, c, 0.8f);
                    }
                    if (t > 0.5f + volley * 0.3f / mul) Go(S.Idle);
                    break;

                case S.SwipeWindup:
                    Face(dirP, dt);
                    if (t < 0.05f) FX.Ring(transform.position + transform.forward * 2f + Vector3.up * 0.1f, Color.red, 4.5f, 0.6f);
                    anim.LeftArm.localRotation = anim.RightArm.localRotation = Quaternion.Euler(-160f, 0, 0);
                    if (t > 0.7f / mul && !hitThisAttack)
                    {
                        hitThisAttack = true;
                        anim.Punch(true); anim.Punch(false);
                        Combat.HitPlayer(transform.position + transform.forward * 2.5f + Vector3.up * 1.5f, 4.5f, 22f, 14f);
                        FX.Ring(transform.position + transform.forward * 2.5f, Palette.GrinchGreen, 4.5f, 0.3f);
                        if (GameManager.I.Cam) GameManager.I.Cam.Shake(0.4f);
                    }
                    if (t > 1.3f) Go(S.Idle);
                    break;

                case S.ChargeWindup:
                    Face(dirP, dt * 2f);
                    transform.position += Random.insideUnitSphere.normalized * 0.03f;
                    chargeDir = dirP;
                    if (t > 0.8f / mul) Go(S.Charging);
                    break;

                case S.Charging:
                    transform.position += chargeDir * ChargeSpeed * mul * dt;
                    moving = 1f;
                    if (!hitThisAttack && Combat.HitPlayer(transform.position + Vector3.up * 2f, 2.8f, 25f, 20f)) hitThisAttack = true;
                    if (t > 1.1f || transform.position.magnitude > ArenaRadius)
                    {
                        if (GameManager.I.Cam) GameManager.I.Cam.Shake(0.5f);
                        Go(S.Dizzy);
                    }
                    break;

                case S.Dizzy:
                    if (anim.Body) anim.Body.Rotate(0, 300f * dt, 0);
                    if (Random.value < dt * 6f) FX.Pop(transform.position + Vector3.up * 5.5f + Random.insideUnitSphere, Color.yellow, 0.5f);
                    if (t > 1.8f) { if (anim.Body) anim.Body.localRotation = Quaternion.identity; Go(S.Idle); }
                    break;

                case S.SlamJump:
                {
                    float dur = 1.1f / mul;
                    float k = Mathf.Clamp01(t / dur);
                    Vector3 flat = Vector3.Lerp(slamFrom, slamTo, k);
                    transform.position = flat + Vector3.up * Mathf.Sin(k * Mathf.PI) * 10f;
                    if (k >= 1f)
                    {
                        transform.position = slamTo;
                        ShockwaveRing.Spawn(level.transform, slamTo, ArenaRadius * 1.3f, 13f * mul, 20f, Palette.GrinchGreen);
                        if (phase == 3) Invoke(nameof(SecondRing), 0.6f);
                        Combat.HitPlayer(slamTo + Vector3.up, 4f, 25f, 16f);
                        if (GameManager.I.Cam) GameManager.I.Cam.Shake(0.7f);
                        Go(S.Idle);
                    }
                    break;
                }

                case S.Summon:
                    if (t < 0.05f)
                    {
                        summonCd = 15f;
                        GameManager.I.Hud.Toast("Grinch: \"Lankies! Assemble!\"", 2f);
                        for (int i = 0; i < 3; i++)
                        {
                            Vector3 sp = transform.position + Quaternion.Euler(0, i * 120f, 0) * Vector3.forward * 5f;
                            EnemyLanky.Create(level.transform, sp + Vector3.up * 0.3f, 40f, 4.5f);
                            FX.Pop(sp + Vector3.up, Palette.GrinchGreen, 2.5f);
                        }
                    }
                    if (t > 1f) Go(S.Idle);
                    break;
            }

            // stay in the arena, on the ground (except mid-slam)
            if (state != S.SlamJump)
            {
                Vector3 pos = transform.position;
                pos.y = 0f;
                if (pos.magnitude > ArenaRadius) pos = pos.normalized * ArenaRadius;
                transform.position = pos;
            }
            if (state != S.SwipeWindup) anim.Tick(moving, state != S.SlamJump, dt);
        }

        void SecondRing() => ShockwaveRing.Spawn(level.transform, transform.position, ArenaRadius * 1.3f, 16f, 20f, Color.red);

        void ChooseAttack(float dist)
        {
            if (dist < 5.5f) { Go(S.SwipeWindup); return; }
            if (phase == 3 && summonCd <= 0f) { Go(S.Summon); return; }

            float r = Random.value;
            if (phase == 1)
            {
                Go(r < 0.55f ? S.Throw : S.Walk);
                return;
            }
            if (r < 0.3f) Go(S.Throw);
            else if (r < 0.55f) Go(S.ChargeWindup);
            else if (r < 0.8f)
            {
                var p = GameManager.I.Player;
                slamFrom = transform.position;
                slamTo = p.transform.position; slamTo.y = 0f;
                if (slamTo.magnitude > ArenaRadius) slamTo = slamTo.normalized * ArenaRadius;
                Go(S.SlamJump);
            }
            else Go(S.Walk);
        }

        void Go(S s)
        {
            state = s;
            t = 0f;
            thrown = 0;
            hitThisAttack = false;
        }

        void Face(Vector3 dir, float dt)
        {
            if (dir.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 6f * dt);
        }

        void Die()
        {
            state = S.Dead;
            CancelInvoke();
            FX.Pop(transform.position + Vector3.up * 3f, Palette.GrinchGreen, 8f, 0.6f);
            FX.Ring(transform.position + Vector3.up * 0.2f, Palette.GiftGold, 10f, 0.8f);
            transform.rotation = Quaternion.Euler(-80f, transform.eulerAngles.y, 0);
            OnDefeated?.Invoke();
            Destroy(gameObject, 3f);
        }
    }
}
