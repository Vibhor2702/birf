using UnityEngine;

namespace SantaChaos
{
    /// <summary>
    /// CYBER RUNNER — guns + wheels.
    ///  LMB (hold) : blaster (hitscan).   RMB (hold): aim (zoom, slower, strafe).
    ///  Q : dash.   F : summon your car / enter the nearest car (jack traffic!) / exit.
    /// Cars only work where the current level allows them (LevelBase.AllowVehicles).
    /// </summary>
    public class CyberRunnerAbility : CharacterAbility
    {
        public float FireRate = 0.13f;
        public float Damage = 20f;
        public float DashCooldown = 2.5f;

        float fireCd, dashCd;
        VehicleController ownCar, driving;

        public override string ControlsHint =>
            "LMB: shoot   RMB: aim   Q: dash\nF: summon / enter / exit car\n(F near any car to jack it)";
        public override bool UsesCrosshair => driving == null;
        public override float Meter => 1f - Mathf.Clamp01(dashCd / DashCooldown);
        public bool IsDriving => driving != null;

        bool VehiclesAllowed
        {
            get
            {
                var gm = GameManager.I;
                return gm == null || gm.CurrentLevel == null || gm.CurrentLevel.AllowVehicles;
            }
        }

        public override void HandleInput()
        {
            if (driving)
            {
                if (GameInput.VehicleDown) ExitCar();
                return;
            }

            bool aiming = GameInput.SecondaryHeld;
            P.FaceCamera = aiming;
            P.SpeedMultiplier = aiming ? 0.6f : 1f;
            if (Cam) Cam.DistanceOverride = aiming ? 2.4f : -1f;

            if (GameInput.PrimaryHeld && fireCd <= 0f) Fire();

            if (GameInput.AbilityDown && dashCd <= 0f)
            {
                dashCd = DashCooldown;
                Vector3 dir = P.MoveInputWorld.sqrMagnitude > 0.01f ? P.MoveInputWorld.normalized : P.Forward;
                P.Launch(dir * 20f + Vector3.up * 2f);
                FX.Pop(P.Center, Palette.NeonPink, 1.2f);
            }

            if (GameInput.VehicleDown)
            {
                if (!VehiclesAllowed) { if (Hud) Hud.Toast("No cars allowed here."); return; }
                var near = FindNearbyCar(5f);
                if (near) EnterCar(near);
                else SummonCar();
            }
        }

        void Fire()
        {
            fireCd = FireRate;
            FaceAim();
            P.Anim.Punch(true);
            Ray ray = Cam ? Cam.AimRay : new Ray(P.Center, P.Forward);
            Vector3 muzzle = P.Center + P.Forward * 0.7f + Vector3.up * 0.2f;
            Vector3 end;
            if (Combat.Shoot(ray, 150f, Damage, 6f, Team.Player, out var hit))
            {
                end = hit.point;
                FX.Pop(hit.point, Palette.NeonCyan, 0.6f, 0.15f);
            }
            else end = ray.origin + ray.direction * 150f;
            FX.Tracer(muzzle, end, Palette.NeonCyan);
            if (Cam) Cam.Shake(0.04f);
        }

        VehicleController FindNearbyCar(float radius)
        {
            VehicleController best = null;
            float bestD = radius;
            foreach (var v in VehicleController.All)
            {
                if (!v || v.HasDriver) continue;
                float d = Vector3.Distance(v.transform.position, P.transform.position);
                if (d < bestD) { bestD = d; best = v; }
            }
            return best;
        }

        void SummonCar()
        {
            Vector3 fwd = P.Forward; fwd.y = 0; fwd.Normalize();
            Vector3 pos = P.transform.position + fwd * 4f + Vector3.up * 1.5f;
            Quaternion rot = Quaternion.LookRotation(fwd);
            if (ownCar) ownCar.ResetTo(pos, rot);
            else
            {
                Transform parent = GameManager.I && GameManager.I.CurrentLevel ? GameManager.I.CurrentLevel.transform : null;
                ownCar = VehicleController.Create(parent, pos, rot, Palette.NeonPink, "CyberCar");
            }
            FX.Pop(pos, Palette.NeonPink, 3f, 0.4f);
            EnterCar(ownCar);
        }

        void EnterCar(VehicleController car)
        {
            driving = car;
            car.SetDriver(true);
            P.CC.enabled = false;
            P.SetVisible(false);
            P.ExternalControl = true;
            P.FaceCamera = false;
            P.Velocity = Vector3.zero;
            if (Cam)
            {
                Cam.DistanceOverride = -1f;
                Cam.SetTarget(car.transform, 2.2f);
                Cam.Distance = 9f;
            }
        }

        void ExitCar()
        {
            if (!driving) return;
            var car = driving;
            driving = null;
            car.SetDriver(false);
            Vector3 pos = car.transform.position - car.transform.right * 2.6f + Vector3.up * 0.5f;
            P.SetVisible(true);
            P.ExternalControl = false;
            P.Teleport(pos, Quaternion.LookRotation(Vector3.ProjectOnPlane(car.transform.forward, Vector3.up).normalized + Vector3.forward * 0.001f));
            if (Cam) { Cam.SetTarget(P.transform, P.Def.Height); }
        }

        public override void PhysicsStep(float dt)
        {
            fireCd -= dt;
            dashCd -= dt;
            if (driving) P.transform.position = driving.transform.position;
        }

        public override void OnAreaChanged()
        {
            if (driving) ExitCar();
            if (ownCar) Destroy(ownCar.gameObject);
            ownCar = null;
            P.FaceCamera = false;
            P.SpeedMultiplier = 1f;
            if (Cam) Cam.DistanceOverride = -1f;
        }
    }
}
