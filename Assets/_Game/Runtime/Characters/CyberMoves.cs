using UnityEngine;

namespace SantaLost
{
    /// <summary>
    /// Cyber Driver.
    ///  LMB hold : blaster. Hitscan from the crosshair, light aim assist by difficulty. Every shot adds heat;
    ///             at full heat it locks until it cools. Ammo is limited (pickups refill it, Phase 6).
    ///  RMB hold : aim (close over-the-shoulder camera, strafe facing the crosshair).
    ///  Q        : air dash, once per airtime.
    ///  F        : get in the nearest car within 5 m (any car), or summon your own; F again gets out.
    /// </summary>
    public sealed class CyberMoves : PlayerAbility
    {
        [Header("Blaster")]
        public float fireInterval = 0.12f;
        public float damage = 11f;
        public float range = 120f;
        public float heatPerShot = 0.085f;
        public float coolPerSecond = 0.55f;
        public float unlockBelow = 0.35f;
        public int maxAmmo = 90;
        [Header("Air dash")]
        public float dashSpeed = 20f;
        public float dashTime = 0.18f;
        [Header("Car")]
        public float summonCooldown = 4f;

        public int Ammo { get; private set; }
        public float Heat { get; private set; }
        public bool Overheated { get; private set; }
        public Vehicle Driving { get; private set; }

        enum Mode { None, Dash, Drive }
        Mode mode;
        float nextShot, modeTime, nextSummon;
        bool airDashUsed, aiming;
        Vector3 dashDir;
        Vehicle ownCar;

        public override int Priority => 30;
        public override string Hint => "LMB: BLAST (overheats)   RMB: aim   Q in air: AIR DASH   F: car (any car nearby, or summon yours)";
        public override float Meter => Overheated ? 0f : 1f - Heat;

        protected override void OnBind() => Ammo = maxAmmo;

        public void AddAmmo(int amount) => Ammo = Mathf.Min(maxAmmo, Ammo + amount);

        // ---------------------------------------------------------------- input
        public override void Tick(float dt)
        {
            // the barrel only cools once you stop shooting, so holding the trigger really does overheat it
            if (Time.time > nextShot + 0.35f) Heat = Mathf.Max(0f, Heat - coolPerSecond * dt);
            if (Overheated && Heat <= unlockBelow) Overheated = false;
            if (Motor.IsGrounded) airDashUsed = false;

            if (mode == Mode.Drive)
            {
                if (Input.ExitCarPressed) ExitCar();
                return;
            }

            bool wantAim = Input.SpecialHeld && Motor.Owner == null;
            if (wantAim != aiming)
            {
                aiming = wantAim;
                App.Camera.SetMode(aiming ? CameraMode.Shoulder : CameraMode.Orbit);
                Motor.SpeedScale = aiming ? 0.55f : 1f;
            }
            if (aiming) Motor.SetFacing(CamForward(), instant: true);

            if (Input.AttackHeld && Time.time >= nextShot && !Overheated && Ammo > 0 && mode != Mode.Dash) Shoot();

            if (Input.AbilityPressed && !Motor.IsGrounded && !airDashUsed && Motor.TryTake(this, MotorState.Airborne))
            {
                mode = Mode.Dash;
                modeTime = 0f;
                airDashUsed = true;
                dashDir = Motor.MoveInput.sqrMagnitude > 0.01f ? Motor.MoveInput.normalized : Motor.Facing;
                App.Audio.Play(Sfx.Dash);
            }

            if (Input.VehiclePressed) EnterOrSummon();
        }

        Vector3 CamForward()
        {
            Vector3 f = App.Camera.Cam.transform.forward;
            f.y = 0f;
            return f.normalized;
        }

        void Shoot()
        {
            nextShot = Time.time + fireInterval;
            Ammo--;
            Heat += heatPerShot;
            if (Heat >= 1f) { Heat = 1f; Overheated = true; App.Audio.Play(Sfx.Hurt, 0.5f); }
            if (!aiming) Motor.SetFacing(CamForward(), instant: true);

            var cam = App.Camera.Cam.transform;
            Vector3 muzzle = Motor.Center + Motor.Facing * 0.6f + Vector3.up * 0.25f;
            float assist = App.Difficulty != null ? App.Difficulty.Profile.aimAssist : 0.4f;
            Vector3 end = cam.position + cam.forward * range;
            bool hitSomething = assist > 0.01f
                ? Physics.SphereCast(cam.position, assist * 0.6f, cam.forward, out var hit, range, Layers.WorldMask, QueryTriggerInteraction.Ignore)
                : Physics.Raycast(cam.position, cam.forward, out hit, range, Layers.WorldMask, QueryTriggerInteraction.Ignore);
            if (hitSomething)
            {
                end = hit.point;
                var hp = hit.collider.GetComponentInParent<Health>();
                if (hp != null)
                    hp.Apply(new DamageInfo { amount = damage, knockback = cam.forward * 3f, point = hit.point, source = gameObject, team = Team.Player });
                else if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                    hit.rigidbody.AddForceAtPosition(cam.forward * 4f, hit.point, ForceMode.VelocityChange);
                Effects.Pop(hit.point, 0.4f, new Color(0.3f, 1f, 1f));
            }
            Effects.Tracer(muzzle, end, new Color(0.3f, 1f, 1f));
            App.Audio.Play(Sfx.Shoot, 0.6f, 0.1f);
            App.Camera.Shake(0.04f);
        }

        // ---------------------------------------------------------------- car
        void EnterOrSummon()
        {
            if (Motor.Owner != null) return;
            Vehicle near = null;
            float best = 5f;
            foreach (var v in Vehicle.All)
            {
                if (v.PlayerDriving) continue;
                float d = Vector3.Distance(v.transform.position, transform.position);
                if (d < best) { best = d; near = v; }
            }
            if (near == null)
            {
                if (Time.time < nextSummon) return;
                Vector3 f = Motor.Facing;
                Vector3 spot = transform.position + f * 4f + Vector3.up * 0.3f;
                if (Physics.CheckBox(spot + Vector3.up * 0.9f, new Vector3(1.1f, 0.6f, 2.2f), Quaternion.LookRotation(f), Layers.WorldMask, QueryTriggerInteraction.Ignore))
                    return;   // no room for a car here
                if (ownCar == null) ownCar = Vehicle.Create(spot, Quaternion.LookRotation(f), new Color(1f, 0.25f, 0.8f), "CyberCar");
                else ownCar.Place(spot, Quaternion.LookRotation(f));
                Effects.Ring(spot, 3f, new Color(1f, 0.3f, 0.8f));
                nextSummon = Time.time + summonCooldown;
                near = ownCar;
            }
            EnterCar(near);
        }

        void EnterCar(Vehicle car)
        {
            if (!Motor.TryTake(this, MotorState.Driving)) return;
            mode = Mode.Drive;
            Driving = car;
            car.SetPlayerDriving(true);
            Motor.Capsule.enabled = false;
            Motor.Velocity = Vector3.zero;
            SetBodyVisible(false);
            App.Input.UseDriving();
            App.Camera.SetTarget(car.transform, 1.6f, snap: false);
            App.Camera.SetMode(CameraMode.FarChase);
            App.Audio.Play(Sfx.Honk, 0.6f);
        }

        void ExitCar()
        {
            var car = Driving;
            if (car == null) return;
            // find a free spot on the left, then the right, then the roof
            Vector3[] spots = { -car.transform.right * 2.4f, car.transform.right * 2.4f, Vector3.up * 2.2f };
            Vector3 exit = car.transform.position + spots[2];
            foreach (var s in spots)
            {
                Vector3 p = car.transform.position + s + Vector3.up * 0.2f;
                if (!Physics.CheckCapsule(p + Vector3.up * Motor.Set.radius, p + Vector3.up * (Motor.Set.height - Motor.Set.radius), Motor.Set.radius, Layers.WorldMask, QueryTriggerInteraction.Ignore))
                {
                    exit = p;
                    break;
                }
            }
            car.SetPlayerDriving(false);
            Driving = null;
            mode = Mode.None;
            App.Input.UseGameplay();
            Motor.Capsule.enabled = true;
            SetBodyVisible(true);
            Motor.Release(this);
            Motor.Teleport(exit, Quaternion.LookRotation(car.transform.forward));
            App.Camera.SetTarget(transform, Motor.Set.cameraHeight, snap: false);
            App.Camera.SetMode(CameraMode.Orbit);
        }

        void SetBodyVisible(bool on)
        {
            foreach (var r in GetComponentsInChildren<Renderer>()) if (!(r is LineRenderer)) r.enabled = on;
        }

        // ---------------------------------------------------------------- while owning the motor
        public override void Simulate(float dt)
        {
            modeTime += dt;
            if (mode == Mode.Dash)
            {
                Motor.Velocity = dashDir * dashSpeed;
                if (modeTime >= dashTime)
                {
                    mode = Mode.None;
                    Motor.Velocity = dashDir * Motor.Set.sprintSpeed + Vector3.up * 2f;
                    Motor.Release(this);
                }
            }
            else if (mode == Mode.Drive && Driving != null)
            {
                transform.position = Driving.transform.position;   // ride along (capsule is off)
                Motor.SetFacing(Driving.transform.forward, instant: true);
            }
        }

        public override void OnReleased()
        {
            if (mode == Mode.Drive) return;   // exit handles itself
            mode = Mode.None;
        }

        public override void ResetAbility()
        {
            if (mode == Mode.Drive) ExitCar();
            base.ResetAbility();
            mode = Mode.None;
            aiming = false;
            Motor.SpeedScale = 1f;
            Heat = 0f;
            Overheated = false;
        }
    }
}
