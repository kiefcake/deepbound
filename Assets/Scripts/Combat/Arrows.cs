using System.Collections.Generic;
using Deepbound.Art;
using UnityEngine;

namespace Deepbound.Combat
{
    public enum ProjectileKind : byte { Arrow = 0, Firebolt = 1, Frostbolt = 2, ShadowBolt = 3, Smite = 4, Knife = 5, Spit = 6, Vial = 7, Tonic = 8, Soul = 9, Seedpod = 10, Ember = 11, Fang = 12, Glint = 13, Hail = 14, Keen = 15, Seeker = 16, Needle = 17, Bile = 18, Skim = 19 }

    public partial class Arrows : MonoBehaviour
    {
        public const float Speed = 21f;

        public const float MaxRange = 30f;
        public static int LiveCount => instance != null ? instance.live.Count : 0;

        public const float FalloffStart = 0.45f, FalloffFloor = 0.6f;
        public static float Falloff(float travelled, float range) =>
            Mathf.Lerp(1f, FalloffFloor, Mathf.InverseLerp(range * FalloffStart, range, travelled));

        public static int LiveFrom(ulong shooter)
        {
            int n = 0;
            if (instance != null) foreach (var a in instance.live) if (a.ServerSide && a.Shooter == shooter) n++;
            return n;
        }

        private const float ProjectileRadius = 0.12f;

        public const float BurstDamage = 14f, BurstRadius = 2.2f;

        public static void ReportZone(ulong shooter, Vector3 at, HitZone zone)
        {
            var net = Unity.Netcode.NetworkManager.Singleton;
            if (net == null || !net.SpawnManager.SpawnedObjects.TryGetValue(shooter, out var obj)) return;
            var burst = zone == HitZone.Weak ? HitZones.TakeBurst() : null;
            if (!obj.TryGetComponent<Progression.PlayerProgress>(out var p)) return;
            if (burst != null)
            {
                foreach (var near in CombatQuery.Circle(at, BurstRadius, Team.Enemies))
                    if (near != burst) near.Tag("Arrows").ServerDamage(BurstDamage * p.AttackMultiplier, at, shooter);
                if (burst.IsAlive && burst.TryGetComponent<Enemies.EnemyBrain>(out var beast) && beast.EnragesOnWeakHit && !(beast is Enemies.BossBrain))
                    beast.ServerEnrage(Enemies.EnemyBrain.EnrageSeconds);
                p.ZoneHitFxRpc(at, 3);
                return;
            }
            p.ZoneHitFxRpc(at, (byte)zone);
        }

        private struct Arrow
        {
            public Vector3 Position, Velocity;
            public float Travelled, Damage;

            public bool Ghost;
            public ulong Shooter;
            public Team Targets;
            public Transform Visual;

            public float Range;

            public Color Burst;

            public ProjectileKind Kind;
            public bool ServerSide;

            public System.Action<Health> OnHit;

            public System.Action<Vector3> OnEnd;

            public bool Pierce;

            public float Gravity;

            public Health Quarry;
            public float Turn;

            public HashSet<Health> AlreadyHit;

            public bool Grazed;

            public bool Quiet;

            public Team ShooterTeam;
            public bool ShooterKnown;
        }

        private static bool VisualMeetsBody(ref Arrow a, Vector3 from, Vector3 to)
        {
            if (a.Travelled < (a.ShooterKnown ? 0.3f : 1f)) return false;
            foreach (var h in Health.All)
            {
                if (h == null || !h.IsAlive || h.Team == Team.Props) continue;
                if (a.ShooterKnown && (h.Team == a.ShooterTeam || (a.ShooterTeam == Team.Players && h.Team == Team.Allies) || (a.ShooterTeam == Team.Allies && h.Team == Team.Players))) continue;
                if (h.SegmentTouchesBody(from, to, ProjectileRadius)) return true;
            }
            return false;
        }

        public const float GrazeRadius = 0.6f;

        private static Arrows instance;
        private readonly List<Arrow> live = new List<Arrow>();

        public static bool Incoming(Vector3 at, float radius, float seconds, out Vector3 velocity)
        {
            velocity = Vector3.zero;
            if (instance == null) return false;
            foreach (var a in instance.live)
            {
                if (!a.ServerSide || a.Targets != Team.Enemies) continue;
                var rel = at - a.Position;
                float speed2 = a.Velocity.sqrMagnitude;
                if (speed2 < 1f) continue;
                float t = Vector3.Dot(rel, a.Velocity) / speed2;
                if (t < 0f || t > seconds) continue;
                if ((a.Position + a.Velocity * t - at).sqrMagnitude > radius * radius) continue;
                velocity = a.Velocity;
                return true;
            }
            return false;
        }

        private static Arrows Instance
        {
            get
            {
                if (instance == null) instance = new GameObject("Arrows").AddComponent<Arrows>();
                return instance;
            }
        }

        public static void ServerFire(Vector3 origin, Vector3 direction, float damage, Team targets, ulong shooter,
            float speed = Speed, System.Action<Health> onHit = null, bool pierce = false, float range = MaxRange, float gravity = 0f, System.Action<Vector3> onEnd = null)
        {
            Instance.live.Add(new Arrow
            {
                OnEnd = onEnd,
                Range = range,
                Gravity = gravity,
                Position = origin, Velocity = direction.normalized * speed, Damage = damage,
                Targets = targets, Shooter = shooter, ServerSide = true, OnHit = onHit,
                Pierce = pierce, AlreadyHit = pierce ? new HashSet<Health>() : null,
            });
        }

        public static void SpawnVisual(Vector3 origin, Vector3 direction, ProjectileKind kind = ProjectileKind.Arrow, float speed = Speed, float range = MaxRange, float gravity = 0f, bool throughWalls = false)
        {
            Health shooter = null; float best = 2.2f;
            foreach (var h in Health.All)
            {
                if (h == null || !h.IsAlive || h.Team == Team.Props) continue;
                float d = Vector3.Distance(h.Center, origin);
                if (d < best) { best = d; shooter = h; }
            }
            bool hostile = shooter == null ? HostileKind(kind) : shooter.Team == Team.Enemies;
            Instance.live.Add(new Arrow
            {
                ShooterKnown = shooter != null,
                ShooterTeam = shooter != null ? shooter.Team : Team.Props,
                Ghost = throughWalls,
                Range = range,
                Gravity = gravity,
                Position = origin, Velocity = direction.normalized * speed,
                Visual = kind == ProjectileKind.Arrow ? BuildVisual(origin, direction)
                    : kind == ProjectileKind.Knife ? BuildKnife(origin, direction)
                    : kind == ProjectileKind.Fang ? CharacterArt.BuildFangBolt(origin, direction)
                    : kind == ProjectileKind.Soul ? BuildSoul(origin, direction, hostile)
                    : kind == ProjectileKind.Vial || kind == ProjectileKind.Tonic ? BuildFlask(origin, direction, kind)
                    : BuildBolt(origin, direction, kind, hostile),
                Kind = kind,
                Quiet = kind == ProjectileKind.Soul,
                Burst = kind == ProjectileKind.Arrow || kind == ProjectileKind.Knife || kind == ProjectileKind.Fang || kind == ProjectileKind.Soul ? Color.clear : hostile ? HostileColor(kind) : BoltColor(kind),
            });
        }

        public static void Clear()
        {
            if (instance == null) return;
            foreach (var a in instance.live)
            {
                var gone = a;
                Retire(ref gone);
            }
            instance.live.Clear();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var a = live[i];
                if (a.Gravity > 0f)
                {
                    a.Velocity += Vector3.down * a.Gravity * dt;
                    if (a.Visual != null && a.Velocity.sqrMagnitude > 0.01f) a.Visual.rotation = Quaternion.LookRotation(a.Velocity);
                }
                if (a.Turn > 0f) Steer(ref a, dt);
                var step = a.Velocity * dt;
                bool done = false;

                if (!a.Ghost && Physics.Raycast(a.Position, step.normalized, out var wall, step.magnitude, ~0, QueryTriggerInteraction.Ignore) &&
                    wall.collider.GetComponentInParent<Health>() == null)
                {
                    a.Position = wall.point;
                    done = true;
                    if (a.Visual != null && a.Burst.a > 0f)
                    {
                        Art.BoltFx.Impact(wall.point, a.Kind, a.Burst);
                        if (a.Kind == ProjectileKind.Smite) Art.ClassFx.SmiteLanded(wall.point);
                        Destroy(a.Visual.gameObject);
                        a.Visual = null;
                    }
                    if (a.Visual != null && PatternShotArt.Draws(a.Kind))
                    {
                        Vfx.Embers(wall.point, 2, HostileColor(a.Kind), 1.5f, 0.04f, 0.3f);
                        Retire(ref a);
                    }
                    if (a.Visual != null)
                    {
                        a.Visual.position = wall.point - step.normalized * 0.3f;
                        Destroy(a.Visual.gameObject, 2f);
                        a.Visual = null;
                    }
                }
                else if (!a.ServerSide && a.Visual != null && !a.Ghost && VisualMeetsBody(ref a, a.Position, a.Position + step))
                {
                    a.Position += step * 0.5f;
                    done = true;
                    if (a.Kind == ProjectileKind.Knife) Art.ClassFx.RogueNick(a.Position, 0.45f);
                }
                else
                {
                    if (a.ServerSide && TryHit(ref a, a.Position, a.Position + step)) done = true;
                    else if (a.ServerSide && !a.Grazed && a.Targets == Team.Players) TryGraze(ref a, a.Position, a.Position + step);
                    a.Position += step;
                    a.Travelled += step.magnitude;
                    if (a.Visual != null) a.Visual.position = a.Position;
                    if (a.Travelled > (a.Range > 0f ? a.Range : MaxRange))
                    {
                        done = true;

                        if (a.Visual != null && a.Burst.a <= 0f && !a.Quiet) Art.Vfx.Embers(a.Position, 3, new Color(0.6f, 0.55f, 0.48f), 1.2f, 0.03f, 0.4f);
                    }
                }

                if (done)
                {
                    if (a.ServerSide && a.OnEnd != null) { try { a.OnEnd(a.Position); } catch (System.Exception e) { Debug.LogException(e); } }
                    if (a.Burst.a > 0f && a.Visual != null) Art.BoltFx.Impact(a.Position, a.Kind, a.Burst);
                    if (a.Kind == ProjectileKind.Smite && a.Visual != null) Art.ClassFx.SmiteLanded(a.Position);
                    Retire(ref a);
                    live.RemoveAt(i);
                }
                else
                {
                    live[i] = a;
                }
            }
        }

        private static bool TryHit(ref Arrow a, Vector3 from, Vector3 to)
        {
            foreach (var h in Health.All)
            {
                if (h == null || !CombatQuery.Matches(h, a.Targets) || !h.IsAlive) continue;
                if (!h.SegmentTouchesBody(from, to, ProjectileRadius) && !HitZones.Touches(h, from, to, ProjectileRadius)) continue;
                if (a.Pierce && !a.AlreadyHit.Add(h)) continue;
                if (a.Targets == Team.Players && h.TryGetComponent<Player.Flasks>(out var shard) && shard.ServerReflect(h.Center - a.Velocity.normalized * 0.5f, a.Velocity, a.Damage, a.Shooter))
                {
                    a.OnEnd = null;
                    return true;
                }

                float falloff = a.Targets == Team.Enemies ? Falloff(a.Travelled, a.Range > 0f ? a.Range : MaxRange) : 1f;
                if (a.OnHit != null)
                {
                    var spellZone = HitZones.Along(h, from - a.Velocity.normalized * 0.5f, to + a.Velocity.normalized * 0.5f, out var spellPoint);
                    Health.SetZoneBoost(h, HitZones.Multiplier(h, spellZone, true) * falloff);
                    try { a.OnHit(h); }
                    finally { Health.SetZoneBoost(null, 1f); }
                    if (spellZone != HitZone.Body) ReportZone(a.Shooter, spellPoint, spellZone);
                }
                else
                {
                    var zone = HitZones.Along(h, from - a.Velocity.normalized * 0.5f, to + a.Velocity.normalized * 0.5f, out var zonePoint);
                    if (zone == HitZone.Weak && h.TryGetComponent<Enemies.HoarderBrain>(out var hoarder)) hoarder.ServerSackHit();
                    float mult = HitZones.Multiplier(h, zone, true) * falloff;

                    h.Tag("Arrows").ServerDamage(a.Damage * mult, h.Center - a.Velocity.normalized * 3f, a.Shooter);
                    if (zone != HitZone.Body) ReportZone(a.Shooter, zonePoint, zone);
                    Sfx.Play(Sound.Hit, h.Center, 0.6f, 1.3f);
                }

                return !a.Pierce;
            }
            return false;
        }

        private static void TryGraze(ref Arrow a, Vector3 from, Vector3 to)
        {
            foreach (var life in Player.PlayerLife.All)
            {
                var h = life != null ? life.Health : null;
                if (h == null || !h.IsAlive) continue;
                if (!h.SegmentTouchesBody(from, to, GrazeRadius)) continue;
                a.Grazed = true;
                if (h.TryGetComponent<Progression.PlayerProgress>(out var p)) p.ServerGraze(to);
                return;
            }
        }

        private static Transform BuildSoul(Vector3 origin, Vector3 direction, bool hostile)
        {
            var color = hostile ? HostileColor(ProjectileKind.Soul) : BoltColor(ProjectileKind.Soul);
            var root = new GameObject("Soul").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            var core = MeshKit.Part(root, "Core", MeshKit.Ball(0.085f, 8, 6), Mat.Glow, Vector3.zero);
            ArtLibrary.SetGlow(core.GetComponent<Renderer>(), Color.Lerp(color, Color.white, 0.35f) * 1.8f);
            var halo = MeshKit.Part(root, "Halo", MeshKit.Ball(0.16f, 10, 7), Mat.Smoke, Vector3.zero);
            ArtLibrary.Tint(halo.GetComponent<Renderer>(), new Color(color.r, color.g, color.b, 0.32f));
            var tail = MeshKit.Part(root, "Tail", MeshKit.Lathe("soulTail", new[] { new Vector2(0f, 0f), new Vector2(0.06f, 0.06f), new Vector2(0f, 0.42f) }, 6, false),
                Mat.Glow, new Vector3(0f, 0f, -0.04f), new Vector3(-90f, 0f, 0f));
            ArtLibrary.SetGlow(tail.GetComponent<Renderer>(), color * 1.1f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }

        private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
        {
            var ab = b - a;
            float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude) : 0f;
            return Vector3.Distance(p, a + ab * t);
        }

        private static Transform BuildBolt(Vector3 origin, Vector3 direction, ProjectileKind kind, bool hostile)
        {
            bool fire = kind == ProjectileKind.Firebolt || kind == ProjectileKind.Ember || kind == ProjectileKind.ShadowBolt || kind == ProjectileKind.Smite || kind == ProjectileKind.Spit || kind == ProjectileKind.Vial || kind == ProjectileKind.Tonic || kind == ProjectileKind.Seedpod;
            var color = hostile ? HostileColor(kind) : BoltColor(kind);
            Color Sprite(Color own) => hostile ? new Color(Mathf.Lerp(color.r, 1f, 0.3f), color.g * 0.8f, color.b * 0.8f, own.a) : own;
            Color Trail(Color own) => hostile ? new Color(color.r * 2.6f, color.g * 2.2f, color.b * 2.2f, own.a) : own;

            var root = new GameObject(kind.ToString()).transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            bool frostbolt = kind == ProjectileKind.Frostbolt;
            var core = MeshKit.Part(root, "Core", fire ? MeshKit.Ball(kind == ProjectileKind.Firebolt ? 0.14f : 0.12f, 8, 6) : MeshKit.Lathe(frostbolt ? "frostSpear" : "frostShard", frostbolt
                ? new[] { new Vector2(0f, -0.5f), new Vector2(0.06f, -0.12f), new Vector2(0.1f, 0f), new Vector2(0f, 0.2f) }
                : new[] { new Vector2(0f, -0.25f), new Vector2(0.08f, 0f), new Vector2(0f, 0.12f) }, frostbolt ? 6 : 5), Mat.Glow, Vector3.zero, fire ? Vector3.zero : new Vector3(90f, 0f, 0f));
            float coreGlow = kind == ProjectileKind.ShadowBolt ? 1.05f : 1.9f;
            ArtLibrary.SetGlow(core.GetComponent<Renderer>(), (kind == ProjectileKind.Firebolt ? Color.Lerp(color, Color.white, 0.55f) : color) * coreGlow);
            var tail = MeshKit.Part(root, "Tail", MeshKit.Lathe("boltTail", new[] { new Vector2(0f, 0f), new Vector2(0.07f, 0.1f), new Vector2(0f, 0.6f) }, 6, false),
                Mat.Glow, new Vector3(0f, 0f, -0.05f), new Vector3(-90f, 0f, 0f));
            ArtLibrary.SetGlow(tail.GetComponent<Renderer>(), color * (kind == ProjectileKind.ShadowBolt ? 0.85f : 1.5f));
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.type = LightType.Point;
            light.color = color;
            light.range = 5f;
            light.intensity = 3f;
            if (kind == ProjectileKind.Seedpod) root.localScale = Vector3.one * 2.2f;

            if (kind == ProjectileKind.Firebolt)
            {
                Art.ClassFx.BoltTrail(root, Trail(new Color(2.6f, 1.15f, 0.3f, 0.9f)), 1.3f, 0.2f);
                Art.SpriteGlow.Attach(root, "flare_01", Vector3.zero, 1f, Sprite(new Color(1f, 0.55f, 0.2f, 0.75f)), 90f, 0.12f);
                Art.SpriteGlow.Attach(root, "fire_01", new Vector3(0f, 0f, -0.08f), 0.62f, Sprite(new Color(1f, 0.65f, 0.25f, 0.95f)), 420f, 0.18f);
                Art.SpriteGlow.Attach(root, "light_01", Vector3.zero, 0.42f, Sprite(new Color(1f, 0.95f, 0.8f, 0.9f)));
            }
            else if (frostbolt)
            {
                Art.ClassFx.BoltTrail(root, Trail(new Color(1.2f, 2f, 2.5f, 0.8f)), 1.1f, 0.1f);
                var orbit = new GameObject("Orbit").transform;
                orbit.SetParent(root, false);
                orbit.localRotation = Quaternion.Euler(90f, 0f, 0f);
                orbit.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = 720f;
                for (int i = 0; i < 3; i++)
                {
                    var arm = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * 0.16f;
                    var shard = MeshKit.Part(orbit, "Shard", MeshKit.Lathe("frostChip", new[] { new Vector2(0f, -0.08f), new Vector2(0.03f, 0f), new Vector2(0f, 0.05f) }, 4),
                        Mat.Glow, arm + Vector3.down * 0.1f);
                    ArtLibrary.SetGlow(shard.GetComponent<Renderer>(), color * 1.6f);
                    shard.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                Art.SpriteGlow.Attach(root, "spark_05", Vector3.zero, 0.7f, Sprite(new Color(0.7f, 0.92f, 1f, 0.85f)), 240f, 0.1f);
                Art.SpriteGlow.Attach(root, "light_01", Vector3.zero, 0.5f, Sprite(new Color(0.65f, 0.88f, 1f, 0.7f)));
            }
            else if (kind == ProjectileKind.Ember)
            {
                Art.ClassFx.BoltTrail(root, Trail(new Color(2.4f, 1.45f, 0.45f, 0.85f)), 0.9f, 0.07f);
                var gyre = new GameObject("Gyre").transform;
                gyre.SetParent(root, false);
                gyre.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = 900f;
                foreach (float tilt in new[] { 0f, 64f, -64f })
                {
                    var band = MeshKit.Part(gyre, "Band", CharacterArt.Ring(0.15f, 0.011f), Mat.Gold, Vector3.zero, new Vector3(tilt, 0f, 0f));
                    band.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                Art.SpriteGlow.Attach(root, "star_06", Vector3.zero, 0.5f, Sprite(new Color(1f, 0.8f, 0.4f, 0.9f)), 360f);
                Art.SpriteGlow.Attach(root, "light_01", Vector3.zero, 0.36f, Sprite(new Color(1f, 0.92f, 0.7f, 0.9f)));
            }
            else if (kind == ProjectileKind.ShadowBolt)
                Art.SpriteGlow.Attach(root, "twirl_02", Vector3.zero, 0.62f, Sprite(new Color(0.72f, 0.35f, 1f, 0.9f)), 540f, 0.12f);
            else if (kind == ProjectileKind.Glint)
            {
                Art.ClassFx.BoltTrail(root, new Color(2f, 2.2f, 2.5f, 0.75f), 0.9f, 0.07f);
                Art.SpriteGlow.Attach(root, "star_06", Vector3.zero, 0.55f, new Color(0.92f, 0.96f, 1f, 0.95f), -480f, 0.1f);
                Art.SpriteGlow.Attach(root, "light_01", Vector3.zero, 0.38f, new Color(0.85f, 0.92f, 1f, 0.8f));
            }
            else if (kind == ProjectileKind.Spit)
                Art.SpriteGlow.Attach(root, "smoke_04", Vector3.zero, 0.55f, Sprite(new Color(0.5f, 0.85f, 0.2f, 0.9f)), 120f, 0.18f);
            else if (kind == ProjectileKind.Smite)
            {
                Art.ClassFx.BoltTrail(root, Trail(new Color(2.4f, 2f, 1.1f, 0.7f)), 1.1f, 0.12f);
                Art.SpriteGlow.Attach(root, "flare_01", Vector3.zero, 0.85f, Sprite(new Color(1f, 0.85f, 0.45f, 0.75f)), 60f, 0.1f);
                Art.SpriteGlow.Attach(root, "star_06", Vector3.zero, 0.55f, Sprite(new Color(1f, 0.95f, 0.75f, 0.95f)), -320f);
            }

            if (kind == ProjectileKind.Smite)
            {
                var cross = new GameObject("Cross").transform;
                cross.SetParent(root, false);
                cross.localRotation = Quaternion.Euler(90f, 0f, 0f);
                cross.gameObject.AddComponent<Art.Spin>().DegreesPerSecond = 540f;
                var arm1 = MeshKit.Part(cross, "Arm", MeshKit.Box(new Vector3(0.05f, 0.04f, 0.4f)), Mat.Glow, new Vector3(0f, 0f, -0.02f));
                var arm2 = MeshKit.Part(cross, "Arm", MeshKit.Box(new Vector3(0.27f, 0.04f, 0.05f)), Mat.Glow, new Vector3(0f, 0f, 0.07f));
                foreach (var bar in new[] { arm1, arm2 })
                {
                    bar.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    ArtLibrary.SetGlow(bar.GetComponent<Renderer>(), color * 2.4f);
                }
            }
            var fx = root.gameObject.AddComponent<Art.BoltFx>();
            fx.Color = color;
            fx.Core = core.transform;
            fx.Frost = !fire;
            fx.Kind = kind;
            return root;
        }

        public static readonly Color HostileRed = new Color(1f, 0.16f, 0.08f);

        public static bool HostileKind(ProjectileKind kind) =>
            kind == ProjectileKind.Soul || kind == ProjectileKind.Seedpod || kind == ProjectileKind.ShadowBolt || kind == ProjectileKind.Spit;

        public static Color HostileColor(ProjectileKind kind)
        {
            var c = kind == ProjectileKind.ShadowBolt ? new Color(0.85f, 0.04f, 0.12f)
                : kind == ProjectileKind.Frostbolt ? new Color(1f, 0.3f, 0.26f)
                : kind == ProjectileKind.Spit ? new Color(0.95f, 0.28f, 0.06f)
                : kind == ProjectileKind.Soul || kind == ProjectileKind.Seedpod ? new Color(1f, 0.2f, 0.14f)
                : HostileRed;
            return Telegraph.Accessible(c);
        }

        public static Color BoltColor(ProjectileKind kind)
        {
            bool fire = kind == ProjectileKind.Firebolt || kind == ProjectileKind.ShadowBolt || kind == ProjectileKind.Smite || kind == ProjectileKind.Spit;
            return kind == ProjectileKind.Soul || kind == ProjectileKind.Seedpod ? new Color(0.4f, 1f, 0.9f)
                : kind == ProjectileKind.Spit ? new Color(0.45f, 0.85f, 0.15f)
                : kind == ProjectileKind.Vial ? new Color(0.55f, 1f, 0.35f)
                : kind == ProjectileKind.Tonic ? new Color(1f, 0.5f, 0.6f)
                : kind == ProjectileKind.Smite ? new Color(1f, 0.85f, 0.4f)
                : kind == ProjectileKind.ShadowBolt ? new Color(0.7f, 0.3f, 1f)
                : kind == ProjectileKind.Ember ? new Color(1f, 0.64f, 0.22f)
                : kind == ProjectileKind.Glint ? new Color(0.86f, 0.93f, 1f)
                : fire ? new Color(1f, 0.45f, 0.12f) : new Color(0.45f, 0.8f, 1f);
        }

        private static Transform BuildFlask(Vector3 origin, Vector3 direction, ProjectileKind kind)
        {
            var color = BoltColor(kind);
            var root = Art.ClassFx.Flask(origin, direction, color, kind == ProjectileKind.Tonic);
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(root, false);
            light.type = LightType.Point;
            light.color = color;
            light.range = 3.5f;
            light.intensity = 2f;
            Art.SpriteGlow.Attach(root, "light_01", Vector3.zero, 0.55f, new Color(color.r, color.g, color.b, 0.65f), 0f, 0.15f);
            var fx = root.gameObject.AddComponent<Art.BoltFx>();
            fx.Color = color;
            fx.Kind = kind;
            return root;
        }

        private static Transform BuildKnife(Vector3 origin, Vector3 direction)
        {
            var root = new GameObject("Knife").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            MeshKit.Part(root, "Blade", MeshKit.Box(new Vector3(0.03f, 0.008f, 0.2f)), Mat.Steel, new Vector3(0f, 0f, 0.05f));
            MeshKit.Part(root, "Grip", MeshKit.Box(new Vector3(0.025f, 0.02f, 0.1f)), Mat.Leather, new Vector3(0f, 0f, -0.1f));
            var glint = MeshKit.Part(root, "Glint", MeshKit.Ball(0.02f, 6, 4), Mat.Glow, new Vector3(0f, 0f, 0.14f));
            ArtLibrary.SetGlow(glint.GetComponent<Renderer>(), new Color(0.8f, 0.85f, 1f) * 2f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Art.ClassFx.KnifeTrail(root);
            Art.SpriteGlow.Attach(root, "spark_05", new Vector3(0f, 0f, 0.12f), 0.34f, new Color(0.82f, 0.6f, 1f, 0.9f), 520f, 0.2f);
            return root;
        }

        private static Transform BuildVisual(Vector3 origin, Vector3 direction)
        {
            var root = new GameObject("Arrow").transform;
            root.SetPositionAndRotation(origin, Quaternion.LookRotation(direction));
            MeshKit.Part(root, "Shaft", MeshKit.Box(new Vector3(0.02f, 0.02f, 0.7f)), Mat.Wood, new Vector3(0f, 0f, -0.35f));
            MeshKit.Part(root, "Head", MeshKit.Lathe("arrowHead", new[] { new Vector2(0.03f, 0f), new Vector2(0f, 0.08f) }, 4),
                Mat.Steel, Vector3.zero, new Vector3(90f, 0f, 0f));
            var fletch = MeshKit.Part(root, "Fletching", MeshKit.Box(new Vector3(0.08f, 0.005f, 0.12f)), Mat.Cloth, new Vector3(0f, 0f, -0.65f));
            ArtLibrary.Tint(fletch.GetComponent<Renderer>(), new Color(0.6f, 0.1f, 0.08f));

            var glow = MeshKit.Part(root, "Glint", MeshKit.Ball(0.03f, 6, 4), Mat.Glow, new Vector3(0f, 0f, 0.02f));
            ArtLibrary.SetGlow(glow.GetComponent<Renderer>(), new Color(1f, 0.4f, 0.15f) * 2.5f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return root;
        }
    }
}
