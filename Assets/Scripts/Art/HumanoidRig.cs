using UnityEngine;

namespace Deepbound.Art
{
    public enum RigAction : byte
    {
        None = 0,
        Windup = 1,
        Swing = 2,
        Slam = 3,
        Stagger = 4,
        Bash = 5,
        Death = 6,
        Cast = 7,
        Draw = 8,

        WindHeavy = 9,
        Cleave = 10,
        WindSweep = 11,
        SweepStrike = 12,
        Recover = 13,

        Charge = 14,
        Hurl = 15,
        Summon = 16,
        Channel = 17,

        Lob = 18,
        Thrust = 19,
        Pray = 20,
        Siphon = 21,
        Plant = 22,
        Leap = 23,
        Vanish = 24,
        Fan = 25,
        Roar = 26,
        Drink = 27,
        Lash = 28,
        Point = 29,
        Alarm = 30,
        Stomp = 31,
        JumpSlam = 32,
        Kneel = 33,
        Grab = 34,
        Transform = 35,
        Backhand = 36,
        HopBack = 37,
        Retch = 38,
        Conduct = 39,
        Wobble = 41,
        Cataclysm = 42,
        Release = 43,
        Whirl = 44,
        Reel = 45,
        Pick = 46,
        Crank = 47,
        Pull = 48,
        Pour = 49,
        Reach = 50,
        Land = 51,
        Swap = 52,
        Revive = 53,
        Dodge = 54,
        CrushWind = 55,
        CrushSlam = 56,
        Thrash = 57,
        Wrench = 58,
        Charm = 59,
        Hoist = 60,
        Hook = 61,
        Haul = 62,
        Scramble = 63,
        Breach = 64,
        Withdraw = 65,
    }

    public enum Emote : byte { None = 0, Wave = 1, Cheer = 2, Bow = 3, Laugh = 4, Dance = 5, Point = 6, Beckon = 7, Sit = 8, Salute = 9, Kneel = 10, Shrug = 11, Clap = 12, Sleep = 13 }

    public enum GaitKind : byte { Plain = 0, Lurch = 1, Stomp = 2, Glide = 3, Shamble = 4, Knuckle = 5 }

    public enum BondKind : byte { None = 0, Hauling = 1, Pinning = 2, Dragged = 3, Pinned = 4 }

    public enum CarryKind : byte { Arms = 0, Shoulder = 1, Hand = 2 }

    public class HumanoidRig : MonoBehaviour
    {
        public Transform Hips, Torso, Head, ArmL, ArmR, LegL, LegR;

        public Transform OffhandItem;

        public Renderer[] GlowRenderers;
        public Color GlowColor = new Color(1f, 0.2f, 0.1f);

        public float StrideLength = 1.4f;

        public bool Blocking;

        public bool LowGuard;

        public Transform GuardShield;
        public Vector3 GuardPos = new Vector3(-0.12f, 0.28f, 0.6f), GuardEuler = new Vector3(-4f, 12f, 0f);
        private Vector3 guardRestPos;
        private Quaternion guardRestRot;
        private float guardK;

        public void SetGuardShield(Transform mount, Vector3 pos, Vector3 euler)
        {
            GuardShield = mount;
            GuardPos = pos;
            GuardEuler = euler;
            guardRestPos = mount.localPosition;
            guardRestRot = mount.localRotation;
        }

        private void PoseGuardShield(float dt, bool raised)
        {
            if (GuardShield == null || Torso == null) return;
            guardK = Mathf.MoveTowards(guardK, raised ? 1f : 0f, dt * 7f);
            GuardShield.localPosition = guardRestPos;
            GuardShield.localRotation = guardRestRot;
            if (guardK <= 0f) return;
            float k = guardK * guardK * (3f - 2f * guardK);
            GuardShield.position = Vector3.Lerp(GuardShield.position, Torso.TransformPoint(GuardPos), k);
            GuardShield.rotation = Quaternion.Slerp(GuardShield.rotation, Torso.rotation * Quaternion.Euler(GuardEuler), k);
        }
        public bool Downed;

        private CarryKind carryKind;
        private Transform load;
        private Vector3 loadAt;
        private bool loadRight, weaponsAway;
        private static readonly Vector3 Palm = new Vector3(0f, -0.6f, 0.02f);

        // Asked for every frame: the load is only placed once this frame's arms are posed, then let go.
        // at: Hand, the point of the load the hand grips; Arms, where the load sits from the body.
        public void Hold(CarryKind kind, Transform what, Vector3 at, bool rightSide)
        {
            carryKind = kind;
            load = what;
            loadAt = at;
            loadRight = rightSide;
        }

        private void PoseCarry(ref Vector3 armR, ref Vector3 armL)
        {
            bool busy = action != RigAction.None || Blocking;
            bool holding = load != null && !Downed && (!busy || carryKind == CarryKind.Hand);
            PutWeaponsAway(holding && carryKind == CarryKind.Arms);
            if (!holding) return;
            if (carryKind == CarryKind.Arms)
            {
                armR = new Vector3(-58f, 0f, 4f);
                armL = new Vector3(-58f, 0f, -4f);
                return;
            }
            float side = loadRight ? 1f : -1f;
            var arm = carryKind == CarryKind.Shoulder ? new Vector3(-116f, 0f, 14f * side) : new Vector3(-62f, 0f, 14f * side);
            if (loadRight) armR = arm; else armL = arm;
        }

        private void PutWeaponsAway(bool away)
        {
            if (away == weaponsAway) return;
            weaponsAway = away;
            foreach (var arm in new[] { ArmR, ArmL })
                foreach (var name in new[] { "Grip", "BowGrip" })
                {
                    var grip = arm != null ? arm.Find(name) : null;
                    if (grip != null) grip.gameObject.SetActive(!away);
                }
        }

        private void PlaceLoad()
        {
            var arm = loadRight ? ArmR : ArmL;
            if (load != null && arm != null)
            {
                if (carryKind == CarryKind.Hand)
                    load.SetPositionAndRotation(arm.TransformPoint(Palm) - transform.rotation * loadAt, transform.rotation);
                else if (carryKind == CarryKind.Shoulder)
                    load.SetPositionAndRotation(Torso.TransformPoint(arm.localPosition + new Vector3(loadRight ? 0.08f : -0.08f, 0.13f, 0.02f)), Torso.rotation * Quaternion.Euler(0f, 90f, 0f));
                else
                    load.SetPositionAndRotation(transform.TransformPoint(loadAt), transform.rotation);
            }
            load = null;
        }

        public GaitKind Gait;

        public struct Stance
        {
            public Vector3 Torso, Head, ArmR, ArmL, LegR, LegL, Hips;
        }

        public Stance Rest;
        private float restBody = 1f, restArms = 1f;

        public float Crouch;

        public float Menace;

        public BondKind Bond { get; private set; }
        public Transform BondPartner;

        public void SetBond(BondKind kind, Transform partner)
        {
            Bond = kind;
            BondPartner = kind == BondKind.None ? null : partner;
        }

        public static GaitKind GaitFor(CharacterArt.SkeletonKind kind)
        {
            switch (kind)
            {
                case CharacterArt.SkeletonKind.Ghoul:
                    return GaitKind.Lurch;
                case CharacterArt.SkeletonKind.Stalker:
                    return GaitKind.Knuckle;
                case CharacterArt.SkeletonKind.Brute: case CharacterArt.SkeletonKind.Gravewarden: case CharacterArt.SkeletonKind.Unsung: case CharacterArt.SkeletonKind.Entling: case CharacterArt.SkeletonKind.ChainWarden:
                    return GaitKind.Stomp;
                case CharacterArt.SkeletonKind.Wraith: case CharacterArt.SkeletonKind.Lich: case CharacterArt.SkeletonKind.Necromancer: case CharacterArt.SkeletonKind.Cardinal:
                case CharacterArt.SkeletonKind.Hexer: case CharacterArt.SkeletonKind.RimeMagus:
                    return GaitKind.Glide;
                case CharacterArt.SkeletonKind.Warrior: case CharacterArt.SkeletonKind.Archer: case CharacterArt.SkeletonKind.Shieldbearer:
                case CharacterArt.SkeletonKind.StandardBearer: case CharacterArt.SkeletonKind.BonePiper: case CharacterArt.SkeletonKind.Hoarder: case CharacterArt.SkeletonKind.Lanternwight:
                    return GaitKind.Shamble;
                default:
                    return GaitKind.Plain;
            }
        }

        public bool Soft;

        public bool Pirouette;

        public float Agitation;

        public int Drunk;

        public Emote EmoteNow { get; private set; }
        private float emoteStart, emoteUntil;

        public bool Emoting => EmoteNow != Emote.None && Time.time < emoteUntil;

        public float CloakLift { get; private set; }
        public const float EmoteBlend = 0.4f;

        public void EndEmote()
        {
            if (EmoteNow != Emote.None) emoteUntil = Mathf.Min(emoteUntil, Time.time + EmoteBlend);
        }

        public void PlayEmote(Emote e, float seconds)
        {
            EmoteNow = e;
            emoteStart = Time.time;
            emoteUntil = Time.time + seconds;
        }

        public bool WatchViewer;

        public bool Gazing;
        public Vector3 GazePoint;
        public float GlanceYaw;
        public float GlancePitch;
        public float HeadBob;
        public float Wounded;
        public const float GazeYawLimit = 75f, GazePitchLimit = 35f, GazeTorsoShare = 0.3f, GazeRate = 7f, GlanceRate = 3f;
        private float headPitch;
        private Vector3 lastPush;
        private float softSquash;
        private float lastY, lastYaw, vySmooth, fwdK, sideK, turnK, rise, fall, knock, lastStrength;
        private int deathStyle;

        private readonly Quaternion[] current = new Quaternion[6];
        private bool poseKnown;
        private Vector3 flinch;
        private float headYaw;
        private float seed;
        private float nextTwitch, twitchUntil;
        private Vector3 twitch;

        public void Flinch(Vector3 from, float strength)
        {
            var local = transform.InverseTransformDirection(transform.position - from);
            local.y = 0f;
            if (local.sqrMagnitude < 0.001f) local = Vector3.back;
            local.Normalize();
            lastPush = local;
            strength = Mathf.Clamp01(strength);
            lastStrength = strength;
            if (strength > 0.55f) knock = Mathf.Max(knock, strength);

            flinch += new Vector3(-local.z * 14f, local.x * 10f, -local.x * 12f) * (0.45f + strength);
        }

        private RigAction action;
        private float actionTime, actionDuration, holdStart, holdFor, nextCreakAt;
        private bool swingCued;
        private float swingSide = 1f;

        public const float HoldTremble = 3f, HoldCreakEvery = 0.3f, HoldSwingLead = 0.15f;

        private Vector3 lastPosition;
        private float walkPhase, walkAmount;
        private Vector3 hipsRest;

        private void Start()
        {
            seed = (GetInstanceID() * 0.6180339f) % 1f;
            if (seed < 0f) seed += 1f;
            nextTwitch = Time.time + 2f + seed * 4f;
            lastPosition = transform.position;
            lastY = transform.position.y;
            lastYaw = transform.eulerAngles.y;
            if (Hips != null) hipsRest = Hips.localPosition;
            ApplyGlow(1f);
        }

        private void Footfall(float speed)
        {
            float size = transform.lossyScale.y;
            bool heavy = size >= 1.4f;
            var cam = ViewCamera.Current;
            if (cam == null) return;
            float far = (cam.transform.position - transform.position).sqrMagnitude;

            if (!heavy && far < StepEarshot * StepEarshot) SoftStep(size, speed);
            if (!heavy && speed < 5.5f) return;
            if (far > (heavy ? 26f * 26f : 14f * 14f)) return;
            var foot = transform.position + Vector3.up * 0.05f;
            var dust = new Color(0.36f, 0.31f, 0.26f);
            Vfx.Embers(foot, heavy ? 5 : 2, dust, heavy ? 1.6f : 0.9f, heavy ? 0.07f : 0.045f, 0.6f);
            if (heavy) Sfx.Play(Sound.Step, foot, Mathf.Clamp01(0.25f * size), Mathf.Lerp(0.8f, 0.45f, Mathf.InverseLerp(1.4f, 2.2f, size)));
        }

        public const float StepEarshot = 20f;

        public static int SoftSteps;
        private int stepper = -1;
        private Player.NetworkPlayer stepPlayer;

        private void SoftStep(float size, float speed)
        {
            if (stepper < 0)
            {
                stepPlayer = GetComponentInParent<Player.NetworkPlayer>();
                stepper = stepPlayer != null ? 2 : GetComponentInParent<Enemies.EnemyBrain>() != null ? 1 : 0;
            }
            if (stepper == 0 || speed < 1.2f) return;
            if (stepper == 2)
            {
                if (stepPlayer == null || stepPlayer.IsOwner) return;
                var life = stepPlayer.GetComponent<Player.PlayerLife>();
                if (life != null && (life.Hidden.Value || life.Downed.Value)) return;
            }
            bool camp = World.DungeonDirector.InLobby;
            float vol = (stepper == 2 ? 0.2f : 0.16f) * Mathf.Lerp(0.8f, 1.25f, Mathf.InverseLerp(4f, 7f, speed));
            float pitch = Mathf.Lerp(1.2f, 0.85f, Mathf.InverseLerp(0.7f, 1.35f, size));
            Sfx.Play(camp ? Sound.StepSoft : Sound.Step, transform.position + Vector3.up * 0.05f, vol, pitch);
            SoftSteps++;
        }

        public void Play(RigAction kind, float duration) => Play(kind, duration, -1f, 0f);

        public void Play(RigAction kind, float duration, float holdAt, float holdFor)
        {
            if (action == RigAction.Death && kind != RigAction.None) return;

            if (kind == RigAction.Death)
            {
                Bond = BondKind.None;
                BondPartner = null;
                deathStyle = lastStrength > 0.7f && lastPush.z < -0.2f ? 1 : seed < 0.45f ? 2 : 0;
            }
            if (kind == RigAction.Swing || kind == RigAction.WindSweep || kind == RigAction.Lash) swingSide = -swingSide;
            bool sustained = kind == action && (kind == RigAction.Pick || kind == RigAction.Revive || kind == RigAction.Wrench) && actionTime < actionDuration;
            action = kind;
            actionDuration = Mathf.Max(0.05f, duration);
            actionTime = sustained ? Mathf.Min(actionTime, actionDuration * 0.5f) : 0f;
            this.holdFor = holdAt < 0f ? 0f : Mathf.Max(0f, holdFor);
            holdStart = Mathf.Clamp01(holdAt) * actionDuration;
            nextCreakAt = 0f;
            swingCued = false;
        }

        public RigAction Current => action;

        public bool Held => action != RigAction.None && holdFor > 0f && actionTime >= holdStart && actionTime < holdStart + holdFor;

        private static bool Strains(RigAction kind) => kind != RigAction.Recover && kind != RigAction.Kneel && kind != RigAction.Plant && kind != RigAction.Channel
            && kind != RigAction.Pray && kind != RigAction.Roar && kind != RigAction.Retch && kind != RigAction.Conduct && kind != RigAction.Transform
            && kind != RigAction.Cast && kind != RigAction.Summon && kind != RigAction.Point && kind != RigAction.Wobble && kind != RigAction.Hoist && kind != RigAction.Scramble;

        private void TickHoldSound()
        {
            var at = transform.position + Vector3.up * 1.5f;
            if (Time.time >= nextCreakAt)
            {
                nextCreakAt = Time.time + HoldCreakEvery;
                Sfx.Play(Sound.Creak, at, 0.5f, 0.6f);
            }
            if (!swingCued && actionTime >= holdStart + holdFor - HoldSwingLead)
            {
                swingCued = true;
                Sfx.Play(Sound.Swing, at, 0.8f, 0.7f);
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;
            float vy = (transform.position.y - lastY) / dt;
            lastY = transform.position.y;
            float yawNow = transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(lastYaw, yawNow) / dt;
            lastYaw = yawNow;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            if (speed > 30f) { speed = 0f; vy = 0f; }
            if (Mathf.Abs(turn) > 900f) turn = 0f;
            float blendK = 1f - Mathf.Exp(-dt * 8f);
            var moveLocal = speed > 0.3f ? transform.InverseTransformDirection(delta / (speed * dt)) : Vector3.zero;
            fwdK = Mathf.Lerp(fwdK, moveLocal.z, blendK);
            sideK = Mathf.Lerp(sideK, moveLocal.x, blendK);
            vySmooth = Mathf.Lerp(vySmooth, Mathf.Clamp(vy, -30f, 30f), 1f - Mathf.Exp(-dt * 14f));
            turnK = Mathf.Lerp(turnK, Mathf.Clamp(turn, -300f, 300f), 1f - Mathf.Exp(-dt * 10f));
            rise = Mathf.MoveTowards(rise, Mathf.Clamp01((vySmooth - 3f) / 1.5f), dt * 10f);
            fall = Mathf.MoveTowards(fall, Mathf.Clamp01((-vySmooth - 5f) / 2.5f), dt * 8f);

            walkAmount = Mathf.MoveTowards(walkAmount, Mathf.Clamp01(speed / 4f), dt * 4f);
            float lastPhase = walkPhase;
            walkPhase += speed * dt / StrideLength * Mathf.PI * 2f;

            if (Gait != GaitKind.Glide && Mathf.Floor(walkPhase / Mathf.PI) != Mathf.Floor(lastPhase / Mathf.PI) && walkAmount > 0.5f) Footfall(speed);

            float run = Mathf.Clamp01((speed - 4.8f) / 2.5f) * walkAmount;
            float swing = Mathf.Sin(walkPhase) * 35f * walkAmount * (1f + 0.3f * run);
            float bob = Mathf.Abs(Mathf.Cos(walkPhase)) * 0.05f * walkAmount;

            float time = Time.time + seed * 10f;
            float breath = Mathf.Sin(time * 1.6f) * (1f - walkAmount);
            float sway = Mathf.Sin(time * 0.45f) * (1f - walkAmount);
            if (Time.time >= nextTwitch)
            {
                nextTwitch = Time.time + 3f + Random.value * 6f;
                twitchUntil = Time.time + 0.18f;
                twitch = new Vector3(Random.Range(-12f, 12f), Random.Range(-25f, 25f), Random.Range(-15f, 15f));
            }
            var tic = Time.time < twitchUntil && action == RigAction.None && !Downed ? twitch : Vector3.zero;

            if (action != RigAction.None)
            {
                actionTime += dt;
                if (actionTime >= actionDuration + holdFor && action != RigAction.Death) action = RigAction.None;
            }

            float t = actionDuration > 0f ? Mathf.Clamp01((actionTime - Mathf.Clamp(actionTime - holdStart, 0f, holdFor)) / actionDuration) : 1f;

            float twist = Mathf.Sin(walkPhase) * 7f * walkAmount;
            Vector3 armR = new Vector3(-swing * 0.65f - 4f * breath, 0f, 6f + 2f * breath);
            Vector3 armL = new Vector3(swing * 0.65f - 4f * breath, 0f, -6f - 2f * breath);
            Vector3 torso = new Vector3(4f * walkAmount + 6f * Mathf.Clamp01(speed / 6f) * walkAmount - 1.5f * breath, -twist, 2f * sway);
            Vector3 head = new Vector3(-3f * walkAmount + 1f * breath, twist * 0.8f, -1.5f * sway) + tic;
            Vector3 legL = new Vector3(swing, 0f, 0f);
            Vector3 legR = new Vector3(-swing, 0f, 0f);
            Vector3 hipsOffset = new Vector3(0.02f * sway, bob + 0.008f * breath, 0f);
            float glow = 1f;

            if (Wounded > 0f && !Downed)
            {
                float stance = Mathf.Max(0f, -Mathf.Cos(walkPhase)) * walkAmount * Wounded;
                if (legR.x < 0f) legR.x *= 1f - 0.45f * Wounded;
                torso += new Vector3(9f * Wounded + 6f * stance - 2f * breath * Wounded, 0f, -10f * stance);
                head += new Vector3(-4f * Wounded, 0f, 6f * stance);
                armL += new Vector3(-12f * Wounded, 0f, 10f * Wounded);
                hipsOffset += new Vector3(0f, -0.07f * stance - 0.02f * Wounded, 0f);
            }

            if (!Downed && action != RigAction.Death) PoseLocomotion(run, bob, ref armR, ref armL, ref torso, ref head, ref legL, ref legR, ref hipsOffset);

            switch (action)
            {
                case RigAction.Windup:

                    armR = Vector3.Lerp(armR, new Vector3(-150f, -30f * swingSide, 30f), Ease(t * 1.4f));
                    armL = Vector3.Lerp(armL, new Vector3(-35f, 20f, -25f), Ease(t * 1.4f));
                    torso += new Vector3(-10f, -24f, 0f) * Ease(t);
                    head += new Vector3(6f, 18f, 0f) * Ease(t);
                    hipsOffset += new Vector3(0f, -0.05f, -0.03f) * Ease(t);

                    if (t > 0.75f) armR += new Vector3(Mathf.Sin(Time.time * 60f) * 2.5f, 0f, 0f);
                    glow = 1f + 3f * t;
                    break;

                case RigAction.Swing:

                    float s = Ease(Mathf.Clamp01(t * 1.6f));
                    float over = Mathf.Sin(Mathf.Clamp01((t - 0.55f) / 0.45f) * Mathf.PI) * 0.18f;
                    armR = Vector3.LerpUnclamped(new Vector3(-150f, -30f * swingSide, 30f), new Vector3(-40f, 50f * swingSide, -10f), s + over);
                    torso += Vector3.LerpUnclamped(new Vector3(-10f, -24f, 0f), new Vector3(14f, 28f, 0f), s + over * 0.6f);
                    head += new Vector3(-4f, -10f, 0f) * s;
                    hipsOffset += new Vector3(0f, -0.04f, 0.05f) * Mathf.Sin(s * Mathf.PI);
                    break;

                case RigAction.Slam:

                    float up = Mathf.Clamp01(t / 0.7f), down = Mathf.Clamp01((t - 0.7f) / 0.3f);
                    var overhead = new Vector3(-170f, 0f, 0f);
                    var smashed = new Vector3(-50f, 0f, 0f);
                    armR = armL = Vector3.Lerp(Vector3.Lerp(armR, overhead, Ease(up)), smashed, down);
                    torso += Vector3.Lerp(new Vector3(-15f, 0f, 0f) * up, new Vector3(30f, 0f, 0f), down);
                    glow = 1f + 4f * up * (1f - down);
                    break;

                case RigAction.WindHeavy:
                {
                    float h = Ease(Mathf.Clamp01(t * 1.25f));
                    var high = new Vector3(-175f, 0f, 0f);
                    armR = Vector3.Lerp(armR, high + new Vector3(0f, 0f, 8f), h);
                    armL = Vector3.Lerp(armL, high + new Vector3(0f, 0f, -8f), h);
                    torso += new Vector3(-18f, 0f, 0f) * h;
                    head += new Vector3(-12f, 0f, 0f) * h;
                    hipsOffset += new Vector3(0f, 0.04f, -0.04f) * h;
                    if (t > 0.7f) { armR.x += Mathf.Sin(Time.time * 55f) * 3f; armL.x = armR.x; }
                    glow = 1f + 4f * t;
                    break;
                }

                case RigAction.Cleave:
                {
                    float c2 = Ease(Mathf.Clamp01(t * 2.2f));
                    float settle = Mathf.Clamp01((t - 0.55f) / 0.45f);
                    var cleaveDown = new Vector3(-35f, 0f, 0f);
                    armR = Vector3.LerpUnclamped(new Vector3(-175f, 0f, 8f), cleaveDown + new Vector3(0f, 0f, 6f), c2);
                    armL = Vector3.LerpUnclamped(new Vector3(-175f, 0f, -8f), cleaveDown + new Vector3(0f, 0f, -6f), c2);
                    torso += Vector3.Lerp(new Vector3(-18f, 0f, 0f), new Vector3(34f, 0f, 0f), c2) * (1f - 0.5f * settle);
                    head += new Vector3(-10f, 0f, 0f) * c2;
                    legL += new Vector3(-22f, 0f, 0f) * c2 * (1f - settle);
                    legR += new Vector3(-22f, 0f, 0f) * c2 * (1f - settle);
                    hipsOffset += new Vector3(0f, -0.12f, 0.06f) * c2 * (1f - 0.6f * settle);
                    glow = 1f + 3f * (1f - c2);
                    break;
                }

                case RigAction.WindSweep:
                {
                    float w2 = Ease(Mathf.Clamp01(t * 1.3f));
                    armR = Vector3.Lerp(armR, new Vector3(-80f, -95f * swingSide, 55f), w2);
                    armL = Vector3.Lerp(armL, new Vector3(-60f, -40f * swingSide, -30f), w2);
                    torso += new Vector3(12f, -55f * swingSide, 0f) * w2;
                    head += new Vector3(-6f, 45f * swingSide, 0f) * w2;
                    legL += new Vector3(-18f, 0f, -6f) * w2;
                    legR += new Vector3(-18f, 0f, 6f) * w2;
                    hipsOffset += new Vector3(0f, -0.1f, 0f) * w2;
                    if (t > 0.75f) torso.y += Mathf.Sin(Time.time * 50f) * 2f;
                    glow = 1f + 3f * t;
                    break;
                }

                case RigAction.SweepStrike:
                {
                    float s2 = Ease(Mathf.Clamp01(t * 1.7f));
                    float over2 = Mathf.Sin(Mathf.Clamp01((t - 0.5f) / 0.5f) * Mathf.PI) * 0.15f;
                    armR = Vector3.LerpUnclamped(new Vector3(-80f, -95f * swingSide, 55f), new Vector3(-80f, 105f * swingSide, -20f), s2 + over2);
                    armL = Vector3.Lerp(new Vector3(-60f, -40f * swingSide, -30f), armL, s2);
                    torso += Vector3.LerpUnclamped(new Vector3(12f, -55f * swingSide, 0f), new Vector3(8f, 60f * swingSide, 0f), s2 + over2 * 0.7f);
                    head += Vector3.Lerp(new Vector3(-6f, 45f * swingSide, 0f), new Vector3(0f, -20f * swingSide, 0f), s2);
                    hipsOffset += new Vector3(0f, -0.1f, 0f) * (1f - s2) + new Vector3(0f, -0.03f, 0.04f) * Mathf.Sin(s2 * Mathf.PI);
                    break;
                }

                case RigAction.Charge:
                {
                    float c3 = Ease(Mathf.Clamp01(t * 2f));
                    armL = Vector3.Lerp(armL, new Vector3(-70f, 25f, -10f), c3);
                    armR = Vector3.Lerp(armR, new Vector3(-35f, -10f, 25f), c3);
                    torso += new Vector3(32f, -10f, 0f) * c3;
                    head += new Vector3(-26f, 8f, 0f) * c3;
                    legL += new Vector3(-30f, 0f, 0f) * c3;
                    legR += new Vector3(25f, 0f, 0f) * c3 + new Vector3(Mathf.Sin(Time.time * 14f) * 8f * Mathf.Clamp01(t * 3f - 1f), 0f, 0f);
                    hipsOffset += new Vector3(0f, -0.12f, -0.04f) * c3;
                    if (t > 0.7f) torso.z += Mathf.Sin(Time.time * 45f) * 1.5f;
                    glow = 1f + 3.5f * t;
                    break;
                }

                case RigAction.Hurl:
                {
                    float draw = Ease(Mathf.Clamp01(t / 0.62f)), fling = Ease(Mathf.Clamp01((t - 0.62f) / 0.18f));
                    var back = new Vector3(-155f, -45f, 35f);
                    var thrown = new Vector3(-88f, 15f, 0f);
                    armR = Vector3.LerpUnclamped(Vector3.Lerp(armR, back, draw), thrown, fling);
                    armL = Vector3.Lerp(armL, new Vector3(-75f, 20f, -10f), draw) * (1f - 0.5f * fling);
                    torso += Vector3.Lerp(new Vector3(-8f, -32f, 0f) * draw, new Vector3(16f, 26f, 0f), fling);
                    head += new Vector3(4f, 22f, 0f) * draw * (1f - fling);
                    hipsOffset += new Vector3(0f, -0.04f, 0.05f * fling) * draw;
                    glow = 1f + 3f * draw * (1f - fling);
                    break;
                }

                case RigAction.Summon:
                {
                    float low = Ease(Mathf.Clamp01(t / 0.55f)), rise = Ease(Mathf.Clamp01((t - 0.55f) / 0.35f));
                    var pull = new Vector3(-25f, 0f, 45f);
                    var raisedUp = new Vector3(-165f, 0f, 30f);
                    armR = Vector3.Lerp(Vector3.Lerp(armR, pull, low), raisedUp, rise);
                    armL = Vector3.Lerp(Vector3.Lerp(armL, new Vector3(pull.x, 0f, -pull.z), low), new Vector3(raisedUp.x, 0f, -raisedUp.z), rise);
                    torso += Vector3.Lerp(new Vector3(30f, 0f, 0f) * low, new Vector3(-14f, 0f, 0f), rise);
                    head += Vector3.Lerp(new Vector3(20f, 0f, 0f) * low, new Vector3(-24f, 0f, 0f), rise);
                    legL += new Vector3(-35f, 0f, 0f) * low * (1f - rise);
                    legR += new Vector3(-35f, 0f, 0f) * low * (1f - rise);
                    hipsOffset += new Vector3(0f, -0.18f * low * (1f - rise) + 0.04f * rise, 0f);
                    glow = 1f + 4f * Mathf.Max(low * 0.5f, rise);
                    break;
                }

                case RigAction.Channel:
                {
                    float ch = Ease(Mathf.Clamp01(t * Mathf.Max(1f, actionDuration / 0.6f))) * (1f - Ease(Mathf.Clamp01((t - 0.92f) / 0.08f)));
                    float sway2 = Mathf.Sin(Time.time * 2.2f);
                    armR = Vector3.Lerp(armR, new Vector3(-20f + 6f * sway2, 0f, 78f), ch);
                    armL = Vector3.Lerp(armL, new Vector3(-20f - 6f * sway2, 0f, -78f), ch);
                    torso += new Vector3(-8f, 0f, 4f * sway2) * ch;
                    head += new Vector3(-22f, 0f, 0f) * ch;
                    hipsOffset += new Vector3(0f, 0.06f + 0.03f * Mathf.Sin(Time.time * 3f), 0f) * ch;
                    glow = 1f + (2.5f + 1.5f * Mathf.Sin(Time.time * 6f)) * ch;
                    break;
                }

                case RigAction.Recover:
                {
                    float r = Ease(Mathf.Clamp01(t * 5f)) * (1f - Ease(Mathf.Clamp01((t - 0.85f) / 0.15f)));
                    float heave = Mathf.Sin(Time.time * 7f) * 3f;
                    armR = Vector3.Lerp(armR, new Vector3(-4f, 18f * swingSide, 22f), r);
                    armL = Vector3.Lerp(armL, new Vector3(-30f, 10f, -6f), r);
                    torso += new Vector3(34f + heave, 10f * swingSide, 5f * swingSide) * r;
                    head += new Vector3(22f - heave, -6f * swingSide, 0f) * r;
                    legL += new Vector3(-16f, 0f, 0f) * r;
                    legR += new Vector3(-16f, 0f, 0f) * r;
                    hipsOffset += new Vector3(0f, -0.1f, -0.03f) * r;
                    glow = Mathf.Lerp(1f, 0.3f, r);
                    break;
                }

                case RigAction.Stagger:

                    float k = Mathf.Sin(t * Mathf.PI) * (1f - 0.3f * t);
                    torso += new Vector3(-25f, 0f, 6f * swingSide) * k;
                    head += new Vector3(-22f, 8f * swingSide, 0f) * k;
                    armR += new Vector3(-35f, 0f, 35f) * k;
                    armL += new Vector3(-35f, 0f, -35f) * k;
                    hipsOffset += new Vector3(0f, -0.03f, -0.08f) * k;
                    break;

                case RigAction.Bash:
                    float b = Mathf.Sin(Mathf.Clamp01(t * 1.5f) * Mathf.PI);
                    armL = Vector3.Lerp(armL, new Vector3(-85f, 25f, 0f), b);
                    torso += new Vector3(10f, 15f, 0f) * b;
                    break;

                case RigAction.Cast:
                    float c = Mathf.Sin(t * Mathf.PI);
                    armR = Vector3.Lerp(armR, new Vector3(-160f, 0f, 25f), c);
                    armL = Vector3.Lerp(armL, new Vector3(-160f, 0f, -25f), c);
                    head += new Vector3(-25f, 0f, 0f) * c;
                    glow = 1f + 4f * c;
                    break;

                case RigAction.Draw:

                    float dr = Ease(t * 2f);
                    armL = Vector3.Lerp(armL, new Vector3(-88f, 0f, 0f), dr);
                    armR = Vector3.Lerp(armR, new Vector3(-95f, -60f, 0f), Ease(t * 1.3f));
                    torso += new Vector3(0f, -25f, 0f) * dr;
                    head += new Vector3(0f, 20f, 0f) * dr;
                    glow = 1f + 3f * t;
                    break;

                case RigAction.Lob:
                {
                    float back = Ease(Mathf.Clamp01(t / 0.4f)), fling = Ease(Mathf.Clamp01((t - 0.4f) / 0.35f)), settle = Mathf.Clamp01((t - 0.75f) / 0.25f);
                    var cocked = new Vector3(-165f, -15f, 35f);
                    var thrown = new Vector3(-55f, 20f, 5f);
                    armR = Vector3.Lerp(Vector3.Lerp(armR, cocked, back), thrown, fling);
                    armR = Vector3.Lerp(armR, new Vector3(-20f, 0f, 8f), settle * 0.6f);
                    armL = Vector3.Lerp(armL, new Vector3(-70f, -10f, -10f), back * (1f - settle));
                    torso += new Vector3(-12f * back + 22f * fling, -18f * back + 22f * fling, 0f) * (1f - 0.5f * settle);
                    head += new Vector3(4f * back - 6f * fling, 10f * back - 10f * fling, 0f);
                    legL += new Vector3(-18f, 0f, 0f) * fling * (1f - settle);
                    break;
                }

                case RigAction.Thrust:
                {
                    float push = Ease(Mathf.Clamp01(t * 2.5f)), hold = 1f - Ease(Mathf.Clamp01((t - 0.55f) / 0.45f));
                    float k2 = push * hold;
                    armR = Vector3.Lerp(armR, new Vector3(-92f, 12f, -4f), k2);
                    armL = Vector3.Lerp(armL, new Vector3(-92f, -12f, 4f), k2);
                    torso += new Vector3(14f, 0f, 0f) * k2;
                    head += new Vector3(-6f, 0f, 0f) * k2;
                    legL += new Vector3(-24f, 0f, 0f) * k2;
                    legR += new Vector3(14f, 0f, 0f) * k2;
                    hipsOffset += new Vector3(0f, -0.06f, 0.08f) * k2;
                    glow = 1f + 3f * k2;
                    break;
                }

                case RigAction.Pray:
                {
                    float pr = Ease(Mathf.Clamp01(t * 3f)) * (1f - Ease(Mathf.Clamp01((t - 0.8f) / 0.2f)));
                    armR = Vector3.Lerp(armR, new Vector3(-70f, -42f, -12f), pr);
                    armL = Vector3.Lerp(armL, new Vector3(-70f, 42f, 12f), pr);
                    torso += new Vector3(10f, 0f, 0f) * pr;
                    head += new Vector3(28f, 0f, 0f) * pr;
                    legL += new Vector3(-10f, 0f, 0f) * pr;
                    legR += new Vector3(-10f, 0f, 0f) * pr;
                    hipsOffset += new Vector3(0f, -0.06f, 0f) * pr;
                    glow = 1f + 2.5f * pr;
                    break;
                }

                case RigAction.Siphon:
                {
                    float reach = Ease(Mathf.Clamp01(t / 0.3f)), haul = Ease(Mathf.Clamp01((t - 0.3f) / 0.45f)), let = Ease(Mathf.Clamp01((t - 0.8f) / 0.2f));
                    var outR = new Vector3(-95f, -10f, 40f); var outL = new Vector3(-95f, 10f, -40f);
                    var inR = new Vector3(-55f, -48f, -5f); var inL = new Vector3(-55f, 48f, 5f);
                    armR = Vector3.Lerp(armR, Vector3.Lerp(outR, inR, haul), reach * (1f - let));
                    armL = Vector3.Lerp(armL, Vector3.Lerp(outL, inL, haul), reach * (1f - let));

                    if (haul < 1f) { armR.x += Mathf.Sin(Time.time * 40f) * 3f * reach; armL.x -= Mathf.Sin(Time.time * 40f) * 3f * reach; }
                    torso += new Vector3(-6f * reach + 26f * haul, 0f, 0f) * (1f - let);
                    head += new Vector3(-10f * reach + 18f * haul, 0f, 0f) * (1f - let);
                    hipsOffset += new Vector3(0f, -0.08f, 0f) * haul * (1f - let);
                    glow = 1f + 3f * haul * (1f - let);
                    break;
                }

                case RigAction.Plant:
                {
                    float lift = Ease(Mathf.Clamp01(t / 0.35f)), drive = Ease(Mathf.Clamp01((t - 0.35f) / 0.2f)), rise = Ease(Mathf.Clamp01((t - 0.75f) / 0.25f));
                    var high = new Vector3(-170f, 0f, 8f);
                    var low = new Vector3(-60f, 0f, 4f);
                    var arm = Vector3.Lerp(Vector3.Lerp(armR, high, lift), low, drive);
                    armR = Vector3.Lerp(arm, armR, rise);
                    armL = Vector3.Lerp(Vector3.Lerp(armL, high + new Vector3(0f, 0f, -16f), lift), low + new Vector3(0f, 0f, -8f), drive);
                    armL = Vector3.Lerp(armL, new Vector3(-10f, 0f, -6f), rise);
                    float kneel = drive * (1f - rise);
                    torso += new Vector3(-8f * lift * (1f - drive) + 24f * kneel, 0f, 0f);
                    legL += new Vector3(-80f, 0f, 0f) * kneel;
                    legR += new Vector3(10f, 0f, 0f) * kneel;
                    hipsOffset += new Vector3(0f, -0.32f, 0f) * kneel;
                    glow = 1f + 3f * kneel;
                    break;
                }

                case RigAction.Leap:
                {
                    float crouch = Ease(Mathf.Clamp01(t / 0.35f)), spring = Ease(Mathf.Clamp01((t - 0.35f) / 0.3f)), land = Mathf.Clamp01((t - 0.75f) / 0.25f);
                    float c2 = crouch * (1f - spring);
                    armR = Vector3.Lerp(Vector3.Lerp(armR, new Vector3(40f, 0f, 20f), c2), new Vector3(-165f, 0f, 15f), spring * (1f - land));
                    armL = Vector3.Lerp(Vector3.Lerp(armL, new Vector3(40f, 0f, -20f), c2), new Vector3(-165f, 0f, -15f), spring * (1f - land));
                    torso += new Vector3(30f * c2 - 10f * spring * (1f - land), 0f, 0f);
                    head += new Vector3(-20f * c2 - 15f * spring * (1f - land), 0f, 0f);
                    legL += new Vector3(-60f, 0f, 0f) * c2 + new Vector3(-20f, 0f, 0f) * spring * (1f - land);
                    legR += new Vector3(-60f, 0f, 0f) * c2 + new Vector3(15f, 0f, 0f) * spring * (1f - land);
                    hipsOffset += new Vector3(0f, -0.28f * c2 + 0.06f * spring * (1f - land), 0f);
                    break;
                }

                case RigAction.Vanish:
                {
                    float v = Ease(Mathf.Clamp01(t * 3f)) * (1f - Ease(Mathf.Clamp01((t - 0.75f) / 0.25f)));
                    armL = Vector3.Lerp(armL, new Vector3(-100f, 55f, 0f), v);
                    armR = Vector3.Lerp(armR, new Vector3(20f, 0f, 25f), v);
                    torso += new Vector3(30f, 10f, 0f) * v;
                    head += new Vector3(18f, -15f, 0f) * v;
                    legL += new Vector3(-55f, 0f, 0f) * v;
                    legR += new Vector3(-40f, 0f, 0f) * v;
                    hipsOffset += new Vector3(0f, -0.3f, 0f) * v;
                    break;
                }

                case RigAction.Fan:
                {
                    float coil = Ease(Mathf.Clamp01(t / 0.35f)), loose = Ease(Mathf.Clamp01((t - 0.35f) / 0.25f)), rest = Ease(Mathf.Clamp01((t - 0.75f) / 0.25f));
                    var cocked = new Vector3(-80f, 70f, -20f);
                    var flung = new Vector3(-85f, -60f, 40f);
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(armR, cocked, coil), flung, loose), armR, rest);
                    torso += new Vector3(6f, 26f * coil - 52f * loose, 0f) * (1f - rest);
                    head += new Vector3(0f, -18f * coil + 26f * loose, 0f) * (1f - rest);
                    hipsOffset += new Vector3(0f, -0.04f, 0f) * coil * (1f - rest);
                    break;
                }

                case RigAction.Roar:
                {
                    float r2 = Ease(Mathf.Clamp01(t * 3.5f)) * (1f - Ease(Mathf.Clamp01((t - 0.7f) / 0.3f)));
                    float shake = Mathf.Sin(Time.time * 50f) * 2f * r2;
                    armR = Vector3.Lerp(armR, new Vector3(30f, 0f, 45f), r2);
                    armL = Vector3.Lerp(armL, new Vector3(30f, 0f, -45f), r2);
                    torso += new Vector3(-20f + shake, 0f, 0f) * r2;
                    head += new Vector3(-30f + shake, 0f, 0f) * r2;
                    legL += new Vector3(-14f, 0f, -8f) * r2;
                    legR += new Vector3(10f, 0f, 8f) * r2;
                    hipsOffset += new Vector3(0f, -0.08f, 0f) * r2;
                    glow = 1f + 3.5f * r2;
                    break;
                }

                case RigAction.Drink:
                {
                    float up2 = Ease(Mathf.Clamp01(t / 0.3f)) * (1f - Ease(Mathf.Clamp01((t - 0.8f) / 0.2f)));
                    float tip = Ease(Mathf.Clamp01((t - 0.25f) / 0.3f)) * (1f - Ease(Mathf.Clamp01((t - 0.8f) / 0.2f)));
                    armR = Vector3.Lerp(armR, new Vector3(-130f, -55f, -15f), up2);
                    head += new Vector3(-30f, 0f, 0f) * tip;
                    torso += new Vector3(-8f, 0f, 0f) * tip;
                    break;
                }

                case RigAction.Lash:
                {
                    float wind = Ease(Mathf.Clamp01(t / 0.35f)), strike = Ease(Mathf.Clamp01((t - 0.35f) / 0.2f)), ease2 = Ease(Mathf.Clamp01((t - 0.7f) / 0.3f));
                    var overhead2 = new Vector3(-175f, 20f, -10f);
                    var across = new Vector3(-150f, 60f, -40f);
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(armR, overhead2, wind), across, strike), armR, ease2);
                    float wince = strike * (1f - ease2);
                    torso += new Vector3(-6f * wind + 22f * wince, 0f, -8f * wince);
                    head += new Vector3(20f, 14f, 0f) * wince;
                    hipsOffset += new Vector3(0f, -0.05f, 0f) * wince;
                    glow = 1f + 2f * wince;
                    break;
                }

                case RigAction.Point:
                {
                    float pt = Ease(Mathf.Clamp01(t * 3.5f)) * (1f - Ease(Mathf.Clamp01((t - 0.8f) / 0.2f)));
                    armR = Vector3.Lerp(armR, new Vector3(-90f, -5f, 0f), pt);
                    armL = Vector3.Lerp(armL, new Vector3(-20f, 0f, -25f), pt);
                    torso += new Vector3(0f, -28f, 0f) * pt;
                    head += new Vector3(0f, 24f, 0f) * pt;
                    glow = 1f + 2f * pt;
                    break;
                }

                case RigAction.Alarm:
                {
                    float al = Ease(Mathf.Clamp01(t * 4f)) * (1f - Ease(Mathf.Clamp01((t - 0.75f) / 0.25f)));
                    float jolt = Mathf.Sin(Mathf.Clamp01(t * 3f) * Mathf.PI);
                    armR = Vector3.Lerp(armR, new Vector3(-75f, 15f, 30f), al);
                    armL = Vector3.Lerp(armL, new Vector3(-45f, -10f, -35f), al);
                    torso += new Vector3(-14f * jolt + 8f * al, 0f, 0f);
                    head += new Vector3(10f * al - 12f * jolt, 0f, 0f);
                    legL += new Vector3(-16f, 0f, -6f) * al;
                    legR += new Vector3(12f, 0f, 6f) * al;
                    hipsOffset += new Vector3(0f, -0.07f * al, -0.04f * jolt);
                    glow = 1f + 3f * jolt;
                    break;
                }

                case RigAction.Stomp:
                {
                    float lift = Ease(t / 0.45f), drop = Ease((t - 0.45f) / 0.15f), on = 1f - Ease((t - 0.6f) / 0.4f);
                    legR = Vector3.Lerp(legR, Vector3.Lerp(new Vector3(-70f, 0f, 0f), new Vector3(10f, 0f, 0f), drop), lift * on);
                    torso += new Vector3(Mathf.Lerp(-10f, 18f, drop) * lift, 0f, 0f) * on;
                    head += new Vector3(10f * drop, 0f, 0f) * on;
                    armR = Vector3.Lerp(armR, new Vector3(-30f * drop, 0f, 25f), lift * on);
                    armL = Vector3.Lerp(armL, new Vector3(-30f * drop, 0f, -25f), lift * on);
                    hipsOffset += new Vector3(0f, Mathf.Lerp(0.05f, -0.14f, drop) * lift, 0f) * on;
                    glow = 1f + 0.8f * lift * on;
                    break;
                }

                case RigAction.JumpSlam:
                {
                    float crouch = Ease(t / 0.3f), air = Ease((t - 0.3f) / 0.4f), smash = Ease((t - 0.7f) / 0.1f);
                    var reachR = Vector3.Lerp(Vector3.Lerp(new Vector3(40f, 0f, 20f), new Vector3(-175f, 0f, 10f), air), new Vector3(-40f, 0f, 6f), smash);
                    armR = Vector3.Lerp(armR, reachR, crouch);
                    armL = Vector3.Lerp(armL, new Vector3(reachR.x, 0f, -reachR.z), crouch);
                    float leg = Mathf.Lerp(Mathf.Lerp(-60f, -45f, air), -30f, smash);
                    legL = Vector3.Lerp(legL, new Vector3(leg, 0f, 0f), crouch);
                    legR = Vector3.Lerp(legR, new Vector3(leg, 0f, 0f), crouch);
                    torso += new Vector3(Mathf.Lerp(Mathf.Lerp(0f, -12f, air), 38f, smash) * crouch, 0f, 0f);
                    head += new Vector3(Mathf.Lerp(-10f * air, 16f, smash) * crouch, 0f, 0f);
                    hipsOffset += new Vector3(0f, Mathf.Lerp(Mathf.Lerp(-0.28f, 0f, air), -0.22f, smash) * crouch, 0f);
                    glow = 1f + 0.8f * smash;
                    break;
                }

                case RigAction.Kneel:
                {
                    float kneel = Ease(t / 0.15f) * (1f - Ease((t - 0.88f) / 0.12f));
                    float shiver = Mathf.Sin(Time.time * 9f * Mathf.PI * 2f) * 2f;
                    legL = Vector3.Lerp(legL, new Vector3(-85f, 0f, 0f), kneel);
                    legR = Vector3.Lerp(legR, new Vector3(12f, 0f, 0f), kneel);
                    hipsOffset += new Vector3(0f, -0.38f, 0f) * kneel;
                    torso += new Vector3(28f + shiver, 0f, 0f) * kneel;
                    head += new Vector3(20f, 0f, 0f) * kneel;
                    armR = Vector3.Lerp(armR, new Vector3(-20f + shiver, 15f * swingSide, 25f), kneel);
                    armL = Vector3.Lerp(armL, new Vector3(-50f - shiver, 0f, -10f), kneel);
                    glow = Mathf.Lerp(1f, 0.3f, kneel);
                    break;
                }

                case RigAction.Grab:
                {
                    float reach = Ease(t / 0.5f), clamp = Ease((t - 0.5f) / 0.12f), heft = Ease((t - 0.62f) / 0.28f), slam = Ease((t - 0.9f) / 0.1f);
                    float armX = Mathf.Lerp(Mathf.Lerp(-85f, -140f, heft), -60f, slam), yaw = Mathf.Lerp(28f, 4f, clamp);
                    armR = Vector3.Lerp(armR, new Vector3(armX, yaw, 0f), reach);
                    armL = Vector3.Lerp(armL, new Vector3(armX, -yaw, 0f), reach);
                    torso += new Vector3(Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(12f, 18f, clamp), -15f, heft), 20f, slam) * reach, 0f, 0f);
                    head += new Vector3(-10f * heft * (1f - slam), 0f, 0f);
                    legR += new Vector3(-20f, 0f, 0f) * reach * (1f - heft);
                    glow = Mathf.Lerp(1f, 1.6f, clamp);
                    break;
                }

                case RigAction.Transform:
                {
                    float hunch = Ease(t / 0.3f), burst = Ease((t - 0.55f) / 0.15f), w = hunch * (1f - Ease((t - 0.85f) / 0.15f));
                    float shake = t > 0.3f && t < 0.55f ? Mathf.Sin(Time.time * 60f) * 4f : 0f;
                    armR = Vector3.Lerp(armR, Vector3.Lerp(new Vector3(-55f + shake, -35f, 10f), new Vector3(10f, 0f, 80f), burst), w);
                    armL = Vector3.Lerp(armL, Vector3.Lerp(new Vector3(-55f - shake, 35f, -10f), new Vector3(10f, 0f, -80f), burst), w);
                    torso += new Vector3(Mathf.Lerp(40f + Mathf.Sin(80f * Mathf.PI * t) * 6f + shake, -25f, burst), 0f, 0f) * w;
                    head += new Vector3(Mathf.Lerp(30f, -35f, burst), 0f, 0f) * w;
                    hipsOffset += new Vector3(0f, Mathf.Lerp(-0.2f, 0.04f, burst), 0f) * w;
                    glow = 1f + 0.8f * Ease((t - 0.3f) / 0.25f) * (1f - Ease((t - 0.85f) / 0.15f));
                    break;
                }

                case RigAction.Backhand:
                {
                    float sweep = Ease(Mathf.Clamp01(t / 0.55f));
                    float overshoot = Mathf.Sin(Mathf.Clamp01((t - 0.55f) / 0.45f) * Mathf.PI) * 0.15f;
                    float rest = Ease((t - 0.85f) / 0.15f);
                    var arm = Vector3.LerpUnclamped(new Vector3(-80f, 70f * swingSide, 0f), new Vector3(-80f, -100f * swingSide, 0f), sweep + overshoot);
                    armR = Vector3.Lerp(arm, armR, rest);
                    torso += new Vector3(0f, Mathf.LerpUnclamped(40f, -50f, sweep + overshoot) * swingSide, 0f) * (1f - rest);
                    hipsOffset += new Vector3(0f, 0f, 0.05f) * Mathf.Sin(sweep * Mathf.PI) * (1f - rest);
                    break;
                }

                case RigAction.HopBack:
                {
                    float crouch = Ease(t / 0.3f), hop = Ease((t - 0.3f) / 0.3f), w = crouch * (1f - Ease((t - 0.6f) / 0.4f));
                    float leg = Mathf.Lerp(-40f, 20f, hop);
                    legL = Vector3.Lerp(legL, new Vector3(leg, 0f, 0f), w);
                    legR = Vector3.Lerp(legR, new Vector3(leg, 0f, 0f), w);
                    hipsOffset += Vector3.Lerp(new Vector3(0f, -0.15f, 0f), new Vector3(0f, 0.1f, -0.25f), hop) * w;
                    torso += new Vector3(Mathf.Lerp(15f, -5f, hop), 0f, 0f) * w;
                    armR = Vector3.Lerp(armR, new Vector3(-60f, -15f, 0f), w);
                    armL = Vector3.Lerp(armL, new Vector3(-60f, 15f, 0f), w);
                    break;
                }

                case RigAction.Retch:
                {
                    float on = Ease(t / 0.2f) * (1f - Ease((t - 0.85f) / 0.15f));
                    float heave = Mathf.Sin(Time.time * 6f * Mathf.PI * 2f) * 5f;
                    float jerk = t >= 0.6f && t <= 0.7f ? Mathf.Sin((t - 0.6f) / 0.1f * Mathf.PI) * 10f : 0f;
                    torso += new Vector3(38f + heave + jerk, 0f, 0f) * on;
                    head += new Vector3(28f, 0f, 0f) * on;
                    armR = Vector3.Lerp(armR, new Vector3(-20f, 0f, 30f), on);
                    armL = Vector3.Lerp(armL, new Vector3(-20f, 0f, -30f), on);
                    hipsOffset += new Vector3(0f, 0f, -0.05f) * on;
                    glow = 1f + 0.06f * jerk;
                    break;
                }

                case RigAction.Conduct:
                {
                    float beat = Mathf.Abs(Mathf.Sin(4f * Mathf.PI * t));
                    armL = new Vector3(-70f, 0f, -20f);
                    armR = new Vector3(-90f + 50f * beat, 0f, 10f);
                    head += new Vector3(4f * beat, 0f, 0f);
                    glow = 0.6f + 0.8f * (1f - beat);
                    break;
                }

                case RigAction.Wobble:
                {
                    float decay = Mathf.Exp(-actionTime * 5f), ring = Mathf.Sin(actionTime * 24f);
                    torso += new Vector3(6f * ring, 0f, 8f * ring) * decay;
                    armR += new Vector3(0f, 0f, 25f * ring) * decay;
                    armL += new Vector3(0f, 0f, -25f * ring) * decay;
                    hipsOffset += new Vector3(0f, 0.1f * Mathf.Max(0f, ring) * decay, 0f);
                    glow = 1f + 1.5f * decay;
                    break;
                }

                case RigAction.Cataclysm:
                {
                    float gather = Ease(t / 0.35f), release = Ease((t - 0.5f) / 0.12f), recover = Ease((t - 0.75f) / 0.25f), hold = 1f - recover;
                    float shake = Mathf.Sin(Time.time * 70f) * 3f * gather * (1f - release);
                    var restR = armR;
                    var restL = armL;
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(restR, new Vector3(-175f + shake, 0f, 35f), gather), new Vector3(-30f, 0f, 12f), release), restR, recover);
                    armL = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(restL, new Vector3(-175f - shake, 0f, -35f), gather), new Vector3(-30f, 0f, -12f), release), restL, recover);
                    torso += new Vector3(-18f * gather * (1f - release) + 40f * release, 0f, 0f) * hold;
                    head += new Vector3(-30f * gather * (1f - release) + 22f * release, 0f, 0f) * hold;
                    legL += new Vector3(-14f, 0f, -10f) * gather * hold;
                    legR += new Vector3(-14f, 0f, 10f) * gather * hold;
                    hipsOffset += new Vector3(0f, -0.1f * gather - 0.18f * release, 0f) * hold;
                    glow = 1f + 5f * gather * (1f - release) + 2f * release * hold;
                    break;
                }

                case RigAction.Release:
                {
                    float rlAim = Ease(t / 0.2f), rlLoose = Ease((t - 0.2f) / 0.1f), rlNock = Ease((t - 0.55f) / 0.45f), rlHold = 1f - rlNock;
                    var rlRestR = armR;
                    var rlRestL = armL;
                    armL = Vector3.Lerp(rlRestL, new Vector3(-88f, 0f, 0f), rlAim * rlHold);
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(rlRestR, new Vector3(-95f, -60f, 0f), rlAim), new Vector3(-82f, -22f, 38f), rlLoose), rlRestR, rlNock);
                    torso += new Vector3(-5f * rlLoose, -25f * rlAim + 9f * rlLoose, 0f) * rlHold;
                    head += new Vector3(0f, 20f * rlAim, 0f) * rlHold;
                    legL += new Vector3(-8f, 0f, 0f) * rlAim * rlHold;
                    glow = 1f + 3f * rlAim * (1f - rlLoose);
                    break;
                }

                case RigAction.Whirl:
                {
                    float whSpin = Mathf.Clamp01(t / 0.7f), whCrack = Ease((t - 0.7f) / 0.1f), whCalm = Ease((t - 0.86f) / 0.14f), whLive = 1f - whCalm;
                    float whPhase = whSpin * Mathf.PI * 4f, whRaise = Ease(whSpin * 4f) * (1f - whCrack), whTwist = Mathf.Sin(whPhase - 0.6f);
                    var whRestR = armR;
                    var whCircle = new Vector3(-160f + 14f * Mathf.Cos(whPhase), 38f * Mathf.Sin(whPhase), 22f);
                    armR = Vector3.Lerp(Vector3.Lerp(whRestR, whCircle, whRaise), new Vector3(-58f, 14f, 4f), whCrack);
                    armR = Vector3.Lerp(armR, whRestR, whCalm);
                    armL = Vector3.Lerp(armL, new Vector3(-30f, 15f, -30f), whRaise * whLive);
                    torso += new Vector3(-6f * whRaise + 20f * whCrack, 40f * whTwist * whRaise + 24f * whCrack, 0f) * whLive;
                    head += new Vector3(-8f * whRaise + 8f * whCrack, -14f * whTwist * whRaise, 0f) * whLive;
                    legL += new Vector3(-16f, 0f, 0f) * whCrack * whLive;
                    hipsOffset += new Vector3(0f, -0.05f * Mathf.Max(whRaise, whCrack), 0f) * whLive;
                    glow = 1f + 2.5f * whRaise + 2f * whCrack;
                    break;
                }

                case RigAction.Hoist:
                {
                    float hsLift = Ease(Mathf.Clamp01(t / 0.3f)), hsShake = Mathf.Sin(Time.time * 22f) * Ease(Mathf.Clamp01((t - 0.3f) / 0.15f)), hsDown = Ease(Mathf.Clamp01((t - 0.8f) / 0.2f)), hsW = hsLift * (1f - hsDown);
                    armR = Vector3.Lerp(armR, new Vector3(-172f + 5f * hsShake, 0f, -8f), hsW);
                    armL = Vector3.Lerp(armL, new Vector3(-40f, 0f, -30f), hsW * 0.6f);
                    torso += new Vector3(-14f, 0f, 0f) * hsW;
                    head += new Vector3(-26f, 0f, 0f) * hsW;
                    glow = 1f + 2.5f * hsW;
                    break;
                }

                case RigAction.Scramble:
                {
                    float scCower = Ease(Mathf.Clamp01(t / 0.2f)) * (1f - Ease(Mathf.Clamp01((t - 0.75f) / 0.25f))), scShake = Mathf.Sin(Time.time * 38f);
                    armR = Vector3.Lerp(armR, new Vector3(-120f, 20f, -30f), scCower);
                    armL = Vector3.Lerp(armL, new Vector3(-120f, -20f, 30f), scCower);
                    torso += new Vector3(36f + 2f * scShake, 0f, 0f) * scCower;
                    head += new Vector3(30f, 8f * scShake, 0f) * scCower;
                    legL += new Vector3(-24f, 0f, 0f) * scCower;
                    legR += new Vector3(-24f, 0f, 0f) * scCower;
                    hipsOffset += new Vector3(0f, -0.2f, 0f) * scCower;
                    glow = 1f - 0.6f * scCower;
                    break;
                }

                case RigAction.Breach:
                {
                    float brUnfold = Ease(Mathf.Clamp01(t * 1.15f)), brCurl = 1f - brUnfold, brTremor = Mathf.Sin(Time.time * 31f);
                    armR = Vector3.Lerp(armR, new Vector3(-60f, -20f, 70f), brCurl);
                    armL = Vector3.Lerp(armL, new Vector3(-60f, 20f, -70f), brCurl);
                    torso += new Vector3(62f * brCurl + 3f * brTremor * brCurl, 0f, 0f);
                    head += new Vector3(-48f * brCurl, 10f * brTremor * brCurl, 0f);
                    legL += new Vector3(-30f, 0f, 0f) * brCurl;
                    legR += new Vector3(-30f, 0f, 0f) * brCurl;
                    hipsOffset += new Vector3(0f, -0.34f, 0f) * brCurl;
                    glow = 1f + 2.5f * brCurl;
                    break;
                }

                case RigAction.Withdraw:
                {
                    float wdFold = Ease(Mathf.Clamp01(t / 0.6f)), wdTremor = Mathf.Sin(Time.time * 27f);
                    armR = Vector3.Lerp(armR, new Vector3(-130f, 25f, -35f), wdFold);
                    armL = Vector3.Lerp(armL, new Vector3(-130f, -25f, 35f), wdFold);
                    torso += new Vector3(58f + 3f * wdTremor, 0f, 0f) * wdFold;
                    head += new Vector3(40f, 8f * wdTremor, 0f) * wdFold;
                    legL += new Vector3(-36f, 0f, 0f) * wdFold;
                    legR += new Vector3(-36f, 0f, 0f) * wdFold;
                    hipsOffset += new Vector3(0f, -0.38f, 0f) * wdFold;
                    glow = 1f - 0.7f * wdFold;
                    break;
                }

                case RigAction.Hook:
                {
                    float hkCoil = Ease(Mathf.Clamp01(t / 0.7f)), hkFling = Ease(Mathf.Clamp01((t - 0.7f) / 0.12f)), hkRec = Ease(Mathf.Clamp01((t - 0.86f) / 0.14f)), hkHold = 1f - hkRec;
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(armR, new Vector3(-40f, -80f, 30f), hkCoil), new Vector3(-95f, 10f, 5f), hkFling), armR, hkRec);
                    armL = Vector3.Lerp(armL, new Vector3(-25f, 40f, -20f), hkCoil * hkHold);
                    torso += new Vector3(-6f * hkCoil + 18f * hkFling, -38f * hkCoil + 52f * hkFling, 0f) * hkHold;
                    head += new Vector3(-8f, 10f * hkCoil - 14f * hkFling, 0f) * hkHold;
                    legL += new Vector3(-14f, 0f, 0f) * hkCoil * hkHold;
                    legR += new Vector3(12f, 0f, 0f) * hkCoil * hkHold;
                    hipsOffset += new Vector3(0f, -0.1f, 0f) * hkCoil * hkHold;
                    glow = 1f + 2f * hkCoil * hkHold;
                    break;
                }

                case RigAction.Haul:
                {
                    float hlGrip = Ease(t / 0.1f) * (1f - Ease((t - 0.9f) / 0.1f)), hlPull = Mathf.Sin(t * Mathf.PI * 4f), hlAlt = -hlPull;
                    armR = Vector3.Lerp(armR, new Vector3(-70f + 40f * hlPull, -8f, 8f), hlGrip);
                    armL = Vector3.Lerp(armL, new Vector3(-70f + 40f * hlAlt, 8f, -8f), hlGrip);
                    torso += new Vector3(-16f - 8f * Mathf.Abs(hlPull), 0f, 0f) * hlGrip;
                    legL += new Vector3(-22f, 0f, 0f) * hlGrip;
                    legR += new Vector3(20f, 0f, 0f) * hlGrip;
                    hipsOffset += new Vector3(0f, -0.12f, -0.05f) * hlGrip;
                    glow = 1f + 2f * hlGrip;
                    break;
                }

                case RigAction.Reel:
                {
                    float rlGrip = Ease(t / 0.1f) * (1f - Ease((t - 0.88f) / 0.12f)), rlHaul = Mathf.Sin(t * Mathf.PI * 7f);
                    armR = Vector3.Lerp(armR, new Vector3(-78f + 34f * rlHaul, -12f, 8f), rlGrip);
                    armL = Vector3.Lerp(armL, new Vector3(-78f - 34f * rlHaul, 12f, -8f), rlGrip);
                    torso += new Vector3(-10f + 5f * rlHaul, 0f, 0f) * rlGrip;
                    legL += new Vector3(-18f, 0f, 0f) * rlGrip;
                    legR += new Vector3(16f, 0f, 0f) * rlGrip;
                    hipsOffset += new Vector3(0f, -0.07f, -0.03f) * rlGrip;
                    break;
                }

                case RigAction.Pick:
                {
                    float pkSet = Ease(t / 0.2f) * (1f - Ease((t - 0.85f) / 0.15f)), pkWork = Mathf.Sin(Time.time * 26f), pkTurn = Mathf.Sin(Time.time * 7f);
                    armR = Vector3.Lerp(armR, new Vector3(-70f + 5f * pkWork, -12f + 8f * pkTurn, 8f), pkSet);
                    armL = Vector3.Lerp(armL, new Vector3(-66f - 4f * pkWork, 14f, -8f), pkSet);
                    torso += new Vector3(16f, 6f * pkTurn, 0f) * pkSet;
                    head += new Vector3(14f, 0f, 0f) * pkSet;
                    legL += new Vector3(-30f, 0f, 0f) * pkSet;
                    legR += new Vector3(-30f, 0f, 0f) * pkSet;
                    hipsOffset += new Vector3(0f, -0.14f, 0.03f) * pkSet;
                    break;
                }

                case RigAction.Crank:
                {
                    float crSet = Ease(t / 0.15f) * (1f - Ease((t - 0.85f) / 0.15f)), crPhase = t * Mathf.PI * 3f;
                    armR = Vector3.Lerp(armR, new Vector3(-72f + 28f * Mathf.Cos(crPhase), 12f + 10f * Mathf.Sin(crPhase), 6f), crSet);
                    armL = Vector3.Lerp(armL, new Vector3(-72f - 28f * Mathf.Cos(crPhase), -12f - 10f * Mathf.Sin(crPhase), -6f), crSet);
                    torso += new Vector3(12f + 5f * Mathf.Sin(crPhase), 7f * Mathf.Cos(crPhase), 0f) * crSet;
                    head += new Vector3(6f, 0f, 0f) * crSet;
                    legL += new Vector3(-18f, 0f, 0f) * crSet;
                    legR += new Vector3(12f, 0f, 0f) * crSet;
                    hipsOffset += new Vector3(0f, -0.06f, 0.03f) * crSet;
                    break;
                }

                case RigAction.Pull:
                {
                    float plReach = Ease(t / 0.3f), plYank = Ease((t - 0.3f) / 0.22f), plBack = Ease((t - 0.75f) / 0.25f), plLive = 1f - plBack;
                    var plRest = armR;
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(plRest, new Vector3(-100f, 8f, 4f), plReach), new Vector3(-20f, 4f, 6f), plYank), plRest, plBack);
                    armL = Vector3.Lerp(armL, new Vector3(-60f, 10f, -8f), plReach * plLive);
                    torso += new Vector3(10f * plReach - 22f * plYank, 8f * plReach, 0f) * plLive;
                    head += new Vector3(-4f * plReach + 6f * plYank, 0f, 0f) * plLive;
                    legL += new Vector3(-14f, 0f, 0f) * plReach * plLive;
                    legR += new Vector3(10f, 0f, 0f) * plYank * plLive;
                    hipsOffset += new Vector3(0f, -0.05f * plYank, 0f) * plLive;
                    break;
                }

                case RigAction.Pour:
                {
                    float prLift = Ease(t / 0.25f) * (1f - Ease((t - 0.85f) / 0.15f)), prTip = Ease((t - 0.25f) / 0.3f) * (1f - Ease((t - 0.8f) / 0.2f));
                    armR = Vector3.Lerp(armR, new Vector3(-92f - 18f * prTip, -18f, 10f), prLift);
                    armL = Vector3.Lerp(armL, new Vector3(-78f, 14f, -12f), prLift);
                    torso += new Vector3(10f + 6f * prTip, 0f, 0f) * prLift;
                    head += new Vector3(14f * prTip, 0f, 0f);
                    legL += new Vector3(-10f, 0f, 0f) * prLift;
                    break;
                }

                case RigAction.Reach:
                {
                    float rcOut = Ease(t / 0.3f) * (1f - Ease((t - 0.6f) / 0.4f));
                    armR = Vector3.Lerp(armR, new Vector3(-84f, -8f, 4f), rcOut);
                    torso += new Vector3(8f, -6f, 0f) * rcOut;
                    head += new Vector3(4f, 0f, 0f) * rcOut;
                    legL += new Vector3(-10f, 0f, 0f) * rcOut;
                    hipsOffset += new Vector3(0f, -0.02f, 0.03f) * rcOut;
                    break;
                }

                case RigAction.Land:
                {
                    float ldDip = Ease(t / 0.25f) * (1f - Ease((t - 0.25f) / 0.75f));
                    legL += new Vector3(-38f, 0f, -8f) * ldDip;
                    legR += new Vector3(-24f, 0f, 8f) * ldDip;
                    torso += new Vector3(24f, 0f, 0f) * ldDip;
                    head += new Vector3(-14f, 0f, 0f) * ldDip;
                    armR += new Vector3(-30f, 0f, 24f) * ldDip;
                    armL += new Vector3(-30f, 0f, -24f) * ldDip;
                    hipsOffset += new Vector3(0f, -0.22f, 0.04f) * ldDip;
                    break;
                }

                case RigAction.Swap:
                {
                    float swBack = Ease(t / 0.4f), swDraw = Ease((t - 0.4f) / 0.3f), swSet = Ease((t - 0.7f) / 0.3f), swLive = 1f - swSet;
                    var swRest = armR;
                    armR = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(swRest, new Vector3(34f, 10f, 34f), swBack), new Vector3(-70f, 18f, 8f), swDraw), swRest, swSet);
                    torso += new Vector3(-4f, -14f * swBack * (1f - swDraw) + 10f * swDraw, 0f) * swLive;
                    head += new Vector3(0f, 10f * swBack * (1f - swDraw), 0f) * swLive;
                    glow = 1f + 1.5f * swDraw * swLive;
                    break;
                }

                case RigAction.Revive:
                {
                    float rvKneel = Ease(t / 0.2f) * (1f - Ease((t - 0.88f) / 0.12f)), rvPress = Mathf.Max(0f, Mathf.Sin(Time.time * 8f));
                    legL = Vector3.Lerp(legL, new Vector3(-85f, 0f, 0f), rvKneel);
                    legR = Vector3.Lerp(legR, new Vector3(12f, 0f, 0f), rvKneel);
                    hipsOffset += new Vector3(0f, -0.38f, 0f) * rvKneel;
                    torso += new Vector3(30f + 8f * rvPress, 0f, 0f) * rvKneel;
                    head += new Vector3(18f, 0f, 0f) * rvKneel;
                    armR = Vector3.Lerp(armR, new Vector3(-62f - 10f * rvPress, 6f, 6f), rvKneel);
                    armL = Vector3.Lerp(armL, new Vector3(-62f - 10f * rvPress, -6f, -6f), rvKneel);
                    break;
                }

                case RigAction.Dodge:
                {
                    float dgTuck = Ease(t / 0.2f) * (1f - Ease((t - 0.45f) / 0.55f));
                    torso += new Vector3(34f, 0f, 0f) * dgTuck;
                    head += new Vector3(-20f, 0f, 0f) * dgTuck;
                    armR += new Vector3(40f, 0f, 30f) * dgTuck;
                    armL += new Vector3(40f, 0f, -30f) * dgTuck;
                    legL += new Vector3(-50f, 0f, 0f) * dgTuck;
                    legR += new Vector3(-30f, 0f, 0f) * dgTuck;
                    hipsOffset += new Vector3(0f, -0.3f, 0.05f) * dgTuck;
                    break;
                }

                case RigAction.CrushWind:
                {
                    float cwRise = Ease(Mathf.Clamp01(t / 0.6f)), cwCoil = Ease(Mathf.Clamp01((t - 0.6f) / 0.4f));
                    float cwShake = Mathf.Sin(Time.time * 48f) * (1.2f + 3.2f * cwCoil);
                    float cwRock = Mathf.Sin(Time.time * 5f) * 2f * cwRise;
                    armR = Vector3.Lerp(armR, new Vector3(-176f + cwShake, -8f, 14f + cwCoil * 10f), cwRise);
                    armL = Vector3.Lerp(armL, new Vector3(-176f - cwShake, 8f, -14f - cwCoil * 10f), cwRise);
                    torso += new Vector3(-16f * cwRise - 14f * cwCoil + cwRock, 0f, cwShake * 0.4f);
                    head += new Vector3(-10f * cwRise - 6f * cwCoil, 0f, 0f);
                    legL += new Vector3(-8f, 0f, -12f) * cwRise;
                    legR += new Vector3(6f, 0f, 12f) * cwRise;
                    hipsOffset += new Vector3(0f, 0.07f * cwRise - 0.05f * cwCoil, -0.05f * cwCoil);
                    glow = 1f + 4.5f * t;
                    break;
                }

                case RigAction.CrushSlam:
                {
                    float csDrive = Ease(Mathf.Clamp01(t / 0.22f)), csHold = 1f - Ease(Mathf.Clamp01((t - 0.55f) / 0.45f));
                    armR = Vector3.Lerp(armR, new Vector3(-176f, 0f, 12f), 1f - csDrive);
                    armL = Vector3.Lerp(armL, new Vector3(-176f, 0f, -12f), 1f - csDrive);
                    armR = Vector3.Lerp(armR, new Vector3(-24f, 0f, 8f), csDrive * csHold);
                    armL = Vector3.Lerp(armL, new Vector3(-24f, 0f, -8f), csDrive * csHold);
                    torso += new Vector3(Mathf.Lerp(-28f, 46f, csDrive), 0f, 0f) * csHold;
                    head += new Vector3(Mathf.Lerp(-14f, 18f, csDrive), 0f, 0f) * csHold;
                    legL += new Vector3(-34f, 0f, -10f) * csDrive * csHold;
                    legR += new Vector3(-34f, 0f, 10f) * csDrive * csHold;
                    hipsOffset += new Vector3(0f, Mathf.Lerp(0.06f, -0.26f, csDrive), 0.08f * csDrive) * csHold;
                    glow = 1f + 3f * (1f - csDrive);
                    break;
                }

                case RigAction.Wrench:
                {
                    float wrGrip = Ease(t / 0.2f) * (1f - Ease((t - 0.85f) / 0.15f)), wrHeave = Mathf.Max(0f, Mathf.Sin(Time.time * 7f));
                    armR = Vector3.Lerp(armR, new Vector3(-82f + 46f * wrHeave, -12f, 6f), wrGrip);
                    armL = Vector3.Lerp(armL, new Vector3(-82f + 46f * wrHeave, 12f, -6f), wrGrip);
                    torso += new Vector3(-8f - 16f * wrHeave, 0f, 0f) * wrGrip;
                    head += new Vector3(6f, 0f, 0f) * wrGrip;
                    legL += new Vector3(-22f, 0f, 0f) * wrGrip;
                    legR += new Vector3(14f, 0f, 0f) * wrGrip;
                    hipsOffset += new Vector3(0f, -0.08f - 0.04f * wrHeave, -0.03f * wrHeave) * wrGrip;
                    break;
                }

                case RigAction.Charm:
                {
                    float cmUp = Ease(t / 0.3f) * (1f - Ease((t - 0.6f) / 0.4f));
                    armR = Vector3.Lerp(armR, new Vector3(-118f, -52f, -22f), cmUp);
                    torso += new Vector3(5f, 0f, 0f) * cmUp;
                    head += new Vector3(12f, 0f, 0f) * cmUp;
                    glow = 1f + 2.5f * cmUp;
                    break;
                }

                case RigAction.Death:
                {
                    float d = Ease(t);
                    float depth = hipsRest.y > 0f ? hipsRest.y / 0.95f : 1f;
                    if (deathStyle == 1)
                    {
                        float airborne = Mathf.Sin(Mathf.Clamp01(t / 0.45f) * Mathf.PI);
                        legL = new Vector3(-24f, 0f, -14f) * d;
                        legR = new Vector3(-10f, 0f, 16f) * d;
                        torso += new Vector3(-78f, 8f * (seed - 0.5f), 10f * (seed - 0.5f)) * d;
                        head += new Vector3(-34f, 14f * (seed - 0.5f), 10f) * d;
                        armR = new Vector3(-104f, 0f, 72f) * d;
                        armL = new Vector3(-84f, 0f, -70f) * d;
                        hipsOffset = new Vector3(0f, -0.55f * d * depth + 0.14f * airborne, -0.34f * d);
                    }
                    else if (deathStyle == 2)
                    {
                        float kneelIn = Ease(t / 0.45f), topple = Ease((t - 0.5f) / 0.5f);
                        legL = new Vector3(Mathf.Lerp(-85f, -70f, topple), 0f, -6f) * kneelIn;
                        legR = new Vector3(Mathf.Lerp(12f, -62f, topple), 0f, 8f) * kneelIn;
                        torso += new Vector3(12f * kneelIn + 62f * topple, 8f * (seed - 0.5f), 8f * (seed - 0.5f) * topple);
                        head += new Vector3(14f * kneelIn + 22f * topple, 20f * (seed - 0.5f) * topple, 0f);
                        armR = Vector3.Lerp(new Vector3(6f, 0f, 10f) * kneelIn, new Vector3(-20f, 0f, 35f), topple);
                        armL = Vector3.Lerp(new Vector3(8f, 0f, -10f) * kneelIn, new Vector3(-10f, 0f, -40f), topple);
                        hipsOffset = new Vector3(0f, -0.38f * kneelIn - 0.17f * topple, 0.04f * topple) * depth;
                    }
                    else
                    {
                        float fold = lastPush.z < -0.35f ? -40f : lastPush.z > 0.35f ? 55f : seed < 0.35f ? -40f : 55f;
                        legL = new Vector3(-70f, 0f, -6f) * d;
                        legR = new Vector3(-62f, 0f, 8f) * d;
                        torso += new Vector3(fold, 10f * (seed - 0.5f), 12f * (seed - 0.5f) - 18f * lastPush.x) * d;
                        head += new Vector3(fold > 0 ? 30f : -35f, 25f * (seed - 0.5f), 20f) * d;
                        armR = new Vector3(-20f, 0f, 35f) * d;
                        armL = new Vector3(-10f, 0f, -40f) * d;
                        hipsOffset = new Vector3(0f, -0.55f, 0f) * d * depth;
                    }
                    glow = 1f - d;
                    break;
                }
            }

            if (Bond != BondKind.None && action == RigAction.None && !Downed) PoseBond(ref armR, ref armL, ref torso, ref head, ref legL, ref legR, ref hipsOffset, ref glow);

            if (Held && Strains(action))
            {
                float tremble = Mathf.Sin(Time.time * 55f) * HoldTremble;
                armR.x += tremble;
                armL.x += tremble;
                TickHoldSound();
            }

            if (Blocking && action == RigAction.None)
            {
                armL = new Vector3(-70f, 16f, 0f);
                torso += new Vector3(5f, 8f, 0f);
            }
            else if (LowGuard && action == RigAction.None)
            {
                armL = new Vector3(-28f, 30f, 0f);
                torso += new Vector3(2f, 6f, 0f);
            }

            PoseCarry(ref armR, ref armL);

            if (EmoteNow != Emote.None)
            {
                if (Time.time > emoteUntil || Downed || action == RigAction.Death || (walkAmount > 0.45f && EmoteNow != Emote.Dance)) EmoteNow = Emote.None;
                else
                {
                    PoseEmote(Time.time - emoteStart, ref armL, ref armR, ref torso, ref head, ref legL, ref legR, ref hipsOffset);
                    if (EmoteNow == Emote.Sleep) glow = Mathf.Lerp(1f, 0.15f, Smooth((Time.time - emoteStart) / EmoteBlend));
                }
            }
            if (EmoteNow == Emote.None) CloakLift = Mathf.MoveTowards(CloakLift, 0f, dt * 90f);

            if (Drunk > 0 && !Downed)
            {
                float k = Drunk / 3f, tt = Time.time + seed * 7f;
                torso += new Vector3(3f * Mathf.Sin(tt * 0.7f) * k, 0f, 9f * Mathf.Sin(tt * 1.1f) * k);
                head += new Vector3(6f * Mathf.Sin(tt * 0.9f + 1f) * k, 0f, 12f * Mathf.Sin(tt * 1.1f - 0.6f) * k);
            }

            if (Downed)
            {
                legL = new Vector3(-90f, 0f, 0f);
                legR = new Vector3(-60f, 0f, 10f);
                torso = new Vector3(30f, 0f, 0f);
                float crawl = Mathf.Clamp01(walkAmount * 6f), reach = Mathf.Sin(walkPhase * 2.5f);
                armR = new Vector3(-10f - 120f * crawl * Mathf.Max(0f, reach), 0f, 0f);
                armL = new Vector3(-10f - 120f * crawl * Mathf.Max(0f, -reach), 0f, 0f);
                legL += new Vector3(12f * crawl * reach, 0f, 0f);
                hipsOffset = new Vector3(0f, -0.4f, 0f);
            }

            if (OffhandItem != null) OffhandItem.localRotation = Quaternion.Euler(action == RigAction.Draw ? 90f * Ease(t * 2f) : 0f, 0f, 0f);

            if (Agitation > 0f && action == RigAction.None && !Downed)
            {
                float jitter = Mathf.Sin(Time.time * (22f + 14f * Agitation) + seed * 9f) * Agitation;
                torso += new Vector3(7f * Agitation + 1.2f * jitter, 0f, 2.2f * jitter);
                head += new Vector3(-6f * Agitation, 3f * jitter, 0f);
                armR += new Vector3(-14f * Agitation + 3f * jitter, 0f, 4f * Agitation);
                armL += new Vector3(-14f * Agitation - 3f * jitter, 0f, -4f * Agitation);
                hipsOffset += new Vector3(0f, 0.012f * jitter, 0f);
                glow += 0.6f * Agitation * (0.5f + 0.5f * Mathf.Sin(Time.time * 8f));
            }

            if (Soft)
            {
                float target = SoftSquash(t, breath);
                softSquash = Mathf.Lerp(softSquash, target, 1f - Mathf.Exp(-dt * 18f));
                if (action == RigAction.Death)
                {
                    torso *= 0.25f;
                    head *= 0.25f;
                }
            }

            torso += flinch;
            head += flinch * 0.6f;
            float flinchMag = flinch.magnitude;
            armR += new Vector3(-flinch.x * 1.1f, 0f, flinchMag * 0.8f);
            armL += new Vector3(-flinch.x * 1.1f, 0f, -flinchMag * 0.8f);
            flinch = Vector3.Lerp(flinch, Vector3.zero, 1f - Mathf.Exp(-dt * 9f));
            if (knock > 0.01f)
            {
                float step = Mathf.Sin(Mathf.Clamp01(1f - knock) * Mathf.PI);
                hipsOffset += new Vector3(lastPush.x, 0f, lastPush.z) * (0.16f * knock);
                legL += new Vector3(-24f * knock, 0f, 0f);
                legR += new Vector3(14f * knock * step, 0f, 0f);
                knock *= Mathf.Exp(-dt * 4.5f);
            }

            float yawTarget = 0f, pitchTarget = 0f;
            bool alive = action != RigAction.Death && !Downed;
            if (alive && Gazing && Head != null)
            {
                var to = GazePoint - Head.position;
                var flat = new Vector3(to.x, 0f, to.z);
                if (flat.sqrMagnitude > 0.04f)
                {
                    yawTarget = Mathf.Clamp(Vector3.SignedAngle(transform.forward, flat, Vector3.up), -GazeYawLimit, GazeYawLimit);
                    pitchTarget = Mathf.Clamp(-Mathf.Atan2(to.y, flat.magnitude) * Mathf.Rad2Deg, -GazePitchLimit, GazePitchLimit);
                }
            }
            else if (alive && WatchViewer)
            {
                var cam = ViewCamera.Current;
                if (cam != null)
                {
                    var to = cam.transform.position - transform.position;
                    to.y = 0f;
                    if (to.sqrMagnitude < 14f * 14f && to.sqrMagnitude > 0.25f)
                        yawTarget = Mathf.Clamp(Vector3.SignedAngle(transform.forward, to, Vector3.up), -55f, 55f);
                }
            }
            else if (alive && Head != null)
            {
                yawTarget = GlanceYaw;
                pitchTarget = GlancePitch;
            }
            if (alive && HeadBob > 0f) head.x += HeadBob * Mathf.Abs(Mathf.Sin((Time.time + seed * 5f) * 4.5f));
            float gazeK = 1f - Mathf.Exp(-dt * (Gazing ? GazeRate : WatchViewer ? 4f : GlanceRate));
            headYaw = Mathf.Lerp(headYaw, yawTarget, gazeK);
            headPitch = Mathf.Lerp(headPitch, pitchTarget, gazeK);
            if (WatchViewer && !Gazing) head.y += headYaw;
            else
            {
                head += new Vector3(headPitch, headYaw * (1f - GazeTorsoShare), 0f);
                torso.y += headYaw * GazeTorsoShare;
            }

            bool lying = Downed || action == RigAction.Death;
            restBody = Mathf.MoveTowards(restBody, lying ? 0f : 1f, dt * 4f);
            restArms = Mathf.MoveTowards(restArms, action == RigAction.None && !lying ? 1f : 0f, dt * 6f);
            float restLegs = restBody * (1f - walkAmount);
            torso += Rest.Torso * restBody;
            head += Rest.Head * restBody;
            armR += Rest.ArmR * restArms;
            armL += Rest.ArmL * restArms;
            legR += Rest.LegR * restLegs;
            legL += Rest.LegL * restLegs;
            hipsOffset += Rest.Hips * restBody;

            float rate = action == RigAction.Swing || action == RigAction.Slam || action == RigAction.Bash || action == RigAction.Lob || action == RigAction.Thrust || action == RigAction.Fan || action == RigAction.Lash
                || action == RigAction.Stomp || action == RigAction.JumpSlam || action == RigAction.Grab || action == RigAction.Backhand
                || action == RigAction.Release || action == RigAction.Hook || action == RigAction.Whirl || action == RigAction.Pull || action == RigAction.Land || action == RigAction.Dodge || action == RigAction.CrushSlam ? 28f : action == RigAction.Death ? 10f : 14f;
            float a = poseKnown ? 1f - Mathf.Exp(-dt * rate) : 1f;
            Ease(ArmR, armR, 0, a); Ease(ArmL, armL, 1, a); Ease(Torso, torso, 2, a); Ease(Head, head, 3, a);
            Ease(LegL, legL, 4, a); Ease(LegR, legR, 5, a);
            if (Hips != null) Hips.localPosition = poseKnown ? Vector3.Lerp(Hips.localPosition, hipsRest + hipsOffset, Mathf.Max(a, 0.5f)) : hipsRest + hipsOffset;
            poseKnown = true;
            if (Pirouette) transform.localRotation = Quaternion.Euler(0f, action == RigAction.SweepStrike ? 360f * swingSide * Ease(t * 1.7f) : 0f, 0f);
            if (Soft && Torso != null) Torso.localScale = new Vector3(1f - softSquash * 0.6f, 1f + softSquash, 1f - softSquash * 0.6f);
            PoseGuardShield(dt, Blocking && action == RigAction.None && !Downed);
            PlaceLoad();

            ApplyGlow(glow);
        }

        private void PoseLocomotion(float run, float bob, ref Vector3 armR, ref Vector3 armL, ref Vector3 torso, ref Vector3 head, ref Vector3 legL, ref Vector3 legR, ref Vector3 hips)
        {
            float w = walkAmount;
            float back = Mathf.Clamp01(-fwdK * 1.4f), side = Mathf.Clamp(sideK, -1f, 1f), sa = Mathf.Abs(side);
            float legK = Mathf.Lerp(1f, -0.7f, back) * (1f - 0.35f * sa) * (1f - 0.4f * Crouch);
            float armK = 1f + 0.35f * run - 0.3f * back;
            float sine = Mathf.Sin(walkPhase), half = Mathf.Sin(walkPhase * 0.5f);

            switch (Gait)
            {
                case GaitKind.Lurch:
                    legK *= 0.75f;
                    torso += new Vector3(14f, 0f, 9f * half) * w;
                    head += new Vector3(8f, 10f * half, -8f * half) * w;
                    armL += new Vector3(-48f, 0f, 6f) * w;
                    armR += new Vector3(20f + 14f * sine, 0f, 0f) * w;
                    hips += new Vector3(0f, -0.05f * Mathf.Max(0f, sine), 0f) * w;
                    break;
                case GaitKind.Stomp:
                    legK *= 0.8f;
                    armK *= 1.3f;
                    torso += new Vector3(8f, 0f, 7f * sine) * w;
                    head += new Vector3(8f, 0f, 0f) * w;
                    hips += new Vector3(0f, -0.06f * Mathf.Pow(Mathf.Abs(sine), 6f), 0f) * w;
                    break;
                case GaitKind.Glide:
                    legK *= 0.15f;
                    armK *= 0.2f;
                    torso += new Vector3(16f * w + 3f * Mathf.Sin(Time.time * 1.3f + seed * 5f), 0f, 5f * Mathf.Sin(Time.time * 1.1f + seed * 3f)) * (0.4f + 0.6f * w);
                    armR += new Vector3(28f + 6f * Mathf.Sin(Time.time * 2f), 0f, 10f) * w;
                    armL += new Vector3(28f - 6f * Mathf.Sin(Time.time * 2f), 0f, -10f) * w;
                    hips += new Vector3(0f, -bob * 0.85f + (0.08f + 0.05f * Mathf.Sin(Time.time * 1.7f + seed * 4f)) * w, 0f);
                    break;
                case GaitKind.Knuckle:
                {
                    float hunch = Mathf.Max(w, 0.7f);
                    legK *= 0.7f;
                    armR.x = Mathf.Lerp(armR.x, -50f + 30f * sine * w, hunch);
                    armL.x = Mathf.Lerp(armL.x, -50f - 30f * sine * w, hunch);
                    armR.z += 6f * hunch;
                    armL.z -= 6f * hunch;
                    torso += new Vector3(46f * hunch, 0f, 7f * sine * w);
                    head += new Vector3(-40f * hunch, 6f * half * w + 4f * Mathf.Sin(Time.time * 0.7f + seed * 3f) * (1f - w), 0f);
                    hips += new Vector3(0f, -0.2f * hunch - 0.05f * Mathf.Abs(sine) * w, 0.04f * hunch);
                    break;
                }
                case GaitKind.Shamble:
                    legR.x *= 0.75f;
                    torso += new Vector3(7f, 0f, 5f * sine) * w;
                    head += new Vector3(6f, 0f, 8f * half) * w;
                    armR += new Vector3(-10f, 0f, 0f) * w;
                    hips += new Vector3(0f, -bob * 0.4f, 0f);
                    break;
            }

            legL.x *= legK;
            legR.x *= legK;
            armR.x *= armK;
            armL.x *= armK;

            torso += new Vector3(8f * run - 5f * back, 0f, -7f * side);
            head += new Vector3(-8f * run, 0f, 0f);
            legL.z += -8f * sa + 10f * side * Mathf.Max(0f, sine);
            legR.z += 8f * sa + 10f * side * Mathf.Max(0f, -sine);

            if (Crouch > 0.01f)
            {
                legL.x += -24f * Crouch;
                legR.x += -24f * Crouch;
                torso.x += 14f * Crouch;
                head.x += -10f * Crouch;
                armR.x += -20f * Crouch;
                armL.x += -20f * Crouch;
                hips.y -= 0.1f * Crouch;
            }

            float still = 1f - w;
            if (Menace > 0.01f)
            {
                float slow = Mathf.Sin(Time.time * 0.6f + seed * 6f), calm = Menace * (1f - 0.6f * w);
                torso += new Vector3(-7f, 9f * slow, 0f) * calm;
                head += new Vector3(-5f, -14f * slow, 0f) * calm;
                armR += new Vector3(-8f, 0f, 14f) * calm;
                armL += new Vector3(-8f, 0f, -14f) * calm;
                legL.z += -6f * Menace;
                legR.z += 6f * Menace;
                hips.y += 0.05f * Menace;
            }
            float shuffle = Mathf.Clamp01(Mathf.Abs(turnK) / 90f) * still;
            if (shuffle > 0.01f)
            {
                float step = Mathf.Sin(Time.time * 11f);
                legL.x += 16f * step * shuffle;
                legR.x -= 16f * step * shuffle;
                hips.y += 0.012f * Mathf.Abs(step) * shuffle;
            }
            torso.y -= Mathf.Clamp(turnK * 0.05f, -10f, 10f);
            head.y += Mathf.Clamp(turnK * 0.05f, -10f, 10f) * still;

            if (rise > 0.01f)
            {
                armR.x += -60f * rise;
                armL.x += -60f * rise;
                legL.x += -35f * rise;
                legR.x += 10f * rise;
                torso.x += -6f * rise;
                hips.y += 0.05f * rise;
            }
            if (fall > 0.01f)
            {
                armR += new Vector3(-20f, 0f, 50f) * fall;
                armL += new Vector3(-20f, 0f, -50f) * fall;
                legL += new Vector3(-12f, 0f, -8f) * fall;
                legR += new Vector3(18f, 0f, 8f) * fall;
                torso.x += 4f * fall;
            }
        }

        private void PoseBond(ref Vector3 armR, ref Vector3 armL, ref Vector3 torso, ref Vector3 head, ref Vector3 legL, ref Vector3 legR, ref Vector3 hips, ref float glow)
        {
            float tt = Time.time + seed * 9f;
            switch (Bond)
            {
                case BondKind.Hauling:
                {
                    float heave = Mathf.Sin(tt * 5f);
                    float front = 0.5f;
                    if (BondPartner != null) front = Mathf.Clamp01(0.5f + Mathf.Clamp(transform.InverseTransformPoint(BondPartner.position).z, -1f, 1f) * 0.5f);
                    float reach = Mathf.Lerp(30f, -78f, front);
                    armR = new Vector3(reach + 10f * heave, -8f, 6f);
                    armL = new Vector3(reach - 10f * heave, 8f, -6f);
                    torso += new Vector3(Mathf.Lerp(28f, -16f, front) + 5f * heave, 0f, 0f);
                    head += new Vector3(10f, 0f, 0f);
                    legL += new Vector3(-12f, 0f, -8f);
                    legR += new Vector3(10f, 0f, 8f);
                    hips += new Vector3(0f, -0.1f - 0.03f * heave, 0f);
                    break;
                }
                case BondKind.Pinning:
                {
                    float press = Mathf.Max(0f, Mathf.Sin(tt * 3f));
                    armR = new Vector3(-96f + 16f * press, -10f, 6f);
                    armL = new Vector3(-96f + 16f * press, 10f, -6f);
                    torso += new Vector3(40f + 8f * press, 0f, 0f);
                    head += new Vector3(18f, 0f, 0f);
                    legL = new Vector3(-18f, 0f, -9f);
                    legR = new Vector3(12f, 0f, 9f);
                    hips += new Vector3(0f, -0.2f - 0.04f * press, 0.05f);
                    glow = Mathf.Max(glow, 1.6f);
                    break;
                }
                case BondKind.Dragged:
                {
                    float claw = Mathf.Sin(tt * 11f), kick = Mathf.Sin(tt * 13f);
                    armR = new Vector3(-140f + 26f * claw, 0f, 10f);
                    armL = new Vector3(-140f - 26f * claw, 0f, -10f);
                    torso = new Vector3(32f + 8f * claw, 6f * kick, 4f * claw);
                    head += new Vector3(-24f, 12f * kick, 6f * claw);
                    legL = new Vector3(-90f + 32f * kick, 0f, 0f);
                    legR = new Vector3(-60f - 32f * kick, 0f, 10f);
                    hips = new Vector3(0f, -0.4f, 0f);
                    break;
                }
                case BondKind.Pinned:
                {
                    float push = Mathf.Max(0f, Mathf.Sin(tt * 9f)), kick = Mathf.Sin(tt * 12f);
                    armR = new Vector3(-150f + 22f * push, -10f, 12f);
                    armL = new Vector3(-150f + 22f * (1f - push), 10f, -12f);
                    torso = new Vector3(-20f, 5f * kick, 0f);
                    head += new Vector3(-12f, 16f * kick, 12f * kick);
                    legL = new Vector3(-72f + 36f * kick, 0f, -8f);
                    legR = new Vector3(-72f - 36f * kick, 0f, 8f);
                    hips = new Vector3(0f, -0.42f, 0f);
                    break;
                }
            }
        }

        private float SoftSquash(float t, float breath)
        {
            float s = 0.05f * breath + 0.04f * Mathf.Sin(Time.time * 5f + seed * 10f) * (1f - walkAmount) + 0.1f * Mathf.Abs(Mathf.Cos(walkPhase)) * walkAmount - Mathf.Min(0.22f, flinch.magnitude * 0.012f);
            switch (action)
            {
                case RigAction.Windup: case RigAction.WindHeavy: case RigAction.WindSweep: case RigAction.Charge: case RigAction.Cast: case RigAction.Channel:
                case RigAction.Summon: case RigAction.Roar: case RigAction.Pray: case RigAction.Cataclysm: case RigAction.Retch: case RigAction.Draw: case RigAction.CrushWind:
                    s -= 0.2f * Ease(t * 1.5f);
                    break;
                case RigAction.Swing: case RigAction.Cleave: case RigAction.SweepStrike: case RigAction.Slam: case RigAction.Bash: case RigAction.Lash: case RigAction.Thrust:
                case RigAction.Stomp: case RigAction.JumpSlam: case RigAction.Backhand: case RigAction.Grab: case RigAction.Hurl: case RigAction.Lob: case RigAction.Fan: case RigAction.Alarm: case RigAction.CrushSlam:
                    s += 0.26f * Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI);
                    break;
                case RigAction.Stagger:
                    s += Mathf.Sin(actionTime * 30f) * 0.14f * (1f - t);
                    break;
                case RigAction.Wobble:
                    s -= 0.3f * Mathf.Exp(-actionTime * 4.5f) * Mathf.Cos(actionTime * 24f);
                    break;
                case RigAction.Recover: case RigAction.Kneel: case RigAction.Plant:
                    s -= 0.1f * Ease(t * 4f);
                    break;
                case RigAction.Death:
                    s = Mathf.Lerp(s, -0.8f, Ease(t * 1.5f));
                    break;
            }
            return s;
        }

        private static float Smooth(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        private void PoseEmote(float e, ref Vector3 armL, ref Vector3 armR, ref Vector3 torso, ref Vector3 head, ref Vector3 legL, ref Vector3 legR, ref Vector3 hips)
        {
            float left = emoteUntil - Time.time;
            float into = Smooth(e / EmoteBlend) * Smooth(left / EmoteBlend);
            float wind = Mathf.Sin(Smooth(e / (EmoteBlend * 0.8f)) * Mathf.PI) * (1f - Smooth(e / EmoteBlend));
            float breathe = Mathf.Sin(e * 2.1f + seed);
            torso += new Vector3(3f * breathe + 6f * wind, 2.5f * Mathf.Sin(e * 0.9f + seed), 0f) * Mathf.Max(into, wind);
            head += new Vector3(-2f * breathe, 4f * Mathf.Sin(e * 0.7f + seed * 2f), 0f) * into;
            hips += new Vector3(0.015f * Mathf.Sin(e * 0.9f + seed), -0.03f * wind, 0f);
            float lift = 0f;
            switch (EmoteNow)
            {
                case Emote.Wave:
                    armR = Vector3.Lerp(armR, new Vector3(-150f, 0f, 30f + 22f * Mathf.Sin(e * 12f)), into);
                    head += new Vector3(-6f, 0f, 0f) * into;
                    break;
                case Emote.Cheer:
                {
                    float pump = Mathf.Abs(Mathf.Sin(e * 7f));
                    armR = Vector3.Lerp(armR, new Vector3(-165f + 25f * pump, 0f, 18f), into);
                    armL = Vector3.Lerp(armL, new Vector3(-165f + 25f * pump, 0f, -18f), into);
                    head += new Vector3(-22f, 0f, 0f) * into;
                    torso += new Vector3(-8f, 0f, 0f) * into;
                    hips += new Vector3(0f, 0.07f * pump, 0f) * into;
                    break;
                }
                case Emote.Bow:
                {
                    float b = Mathf.Sin(Mathf.Clamp01(e / 1.6f) * Mathf.PI);
                    lift = 22f * b;
                    torso += new Vector3(52f, 0f, 0f) * b;
                    head += new Vector3(20f, 0f, 0f) * b;
                    armR = Vector3.Lerp(armR, new Vector3(-45f, 0f, -55f), b);
                    armL = Vector3.Lerp(armL, new Vector3(25f, 0f, -10f), b);
                    break;
                }
                case Emote.Laugh:
                {
                    float shake = Mathf.Sin(e * 26f);
                    torso += new Vector3(-14f + 4f * shake, 0f, 0f) * into;
                    head += new Vector3(-26f + 6f * shake, 0f, 0f) * into;
                    armR = Vector3.Lerp(armR, new Vector3(-30f, 0f, -40f), into);
                    armL = Vector3.Lerp(armL, new Vector3(-30f, 0f, 40f), into);
                    break;
                }
                case Emote.Dance:
                {
                    float beat = e * 7.2f;
                    float s = Mathf.Sin(beat);
                    armR = new Vector3(-120f - 40f * s, 0f, 30f);
                    armL = new Vector3(-120f + 40f * s, 0f, -30f);
                    torso += new Vector3(0f, 18f * s, 10f * s);
                    head += new Vector3(-8f, -10f * s, 0f);
                    legL = new Vector3(-35f * Mathf.Max(0f, s), 0f, -8f);
                    legR = new Vector3(-35f * Mathf.Max(0f, -s), 0f, 8f);
                    lift = 18f;
                    hips += new Vector3(0.05f * s, 0.06f * Mathf.Abs(Mathf.Cos(beat)), 0f);
                    break;
                }
                case Emote.Point:
                    armR = Vector3.Lerp(armR, new Vector3(-92f, 0f, 0f), into);
                    head += new Vector3(-4f, 0f, 0f) * into;
                    torso += new Vector3(4f, 0f, 0f) * into;
                    break;
                case Emote.Beckon:
                {
                    float curl = Mathf.Abs(Mathf.Sin(e * 6f));
                    armR = Vector3.Lerp(armR, new Vector3(-80f + 40f * curl, -20f, 0f), into);
                    torso += new Vector3(-10f, 0f, 0f) * into;
                    head += new Vector3(-10f, 0f, 6f) * into;
                    break;
                }
                case Emote.Sit:
                    lift = 42f * into;
                    legL = Vector3.Lerp(legL, new Vector3(-85f, 0f, -10f), into);
                    legR = Vector3.Lerp(legR, new Vector3(-85f, 0f, 10f), into);
                    torso += new Vector3(-6f, 0f, 0f) * into;
                    armR = Vector3.Lerp(armR, new Vector3(-40f, 0f, 10f), into);
                    armL = Vector3.Lerp(armL, new Vector3(-40f, 0f, -10f), into);
                    hips += new Vector3(0f, -0.5f * (hipsRest.y > 0f ? hipsRest.y / 0.95f : 1f), 0.12f) * into;
                    break;
                case Emote.Salute:

                    armR = Vector3.Lerp(armR, new Vector3(-150f, 30f, 75f), into);
                    head += new Vector3(-8f, 0f, 0f) * into;
                    torso += new Vector3(-4f, 0f, 0f) * into;
                    break;
                case Emote.Kneel:
                    lift = 36f * into;

                    legL = Vector3.Lerp(legL, new Vector3(-88f, 0f, -6f), into);
                    legR = Vector3.Lerp(legR, new Vector3(30f, 0f, 6f), into);
                    hips += new Vector3(0f, -0.38f * (hipsRest.y > 0f ? hipsRest.y / 0.95f : 1f), 0.05f) * into;
                    torso += new Vector3(14f, 0f, 0f) * into;
                    head += new Vector3(24f, 0f, 0f) * into;
                    armL = Vector3.Lerp(armL, new Vector3(-50f, 0f, -12f), into);
                    armR = Vector3.Lerp(armR, new Vector3(10f, 0f, 8f), into);
                    break;
                case Emote.Sleep:
                {
                    float breathe2 = Mathf.Sin(e * 1.5f + seed * 6f);
                    float drop = hipsRest.y > 0f ? hipsRest.y / 0.95f : 1f;
                    legL = Vector3.Lerp(legL, new Vector3(-100f, 0f, -14f), into);
                    legR = Vector3.Lerp(legR, new Vector3(-105f, 0f, 16f), into);
                    hips += new Vector3(0f, -0.52f * drop + 0.012f * breathe2, -0.05f) * into;
                    torso += new Vector3(62f + 2.5f * breathe2, 0f, 6f) * into;
                    head += new Vector3(38f + 1.5f * breathe2, 0f, 12f) * into;
                    armR = Vector3.Lerp(armR, new Vector3(-50f, 0f, -25f + 1.5f * breathe2), into);
                    armL = Vector3.Lerp(armL, new Vector3(-50f, 0f, 25f - 1.5f * breathe2), into);
                    break;
                }
                case Emote.Shrug:
                {
                    float up = Mathf.Sin(Mathf.Clamp01(e / 1.4f) * Mathf.PI);
                    armR = Vector3.Lerp(armR, new Vector3(-35f, 0f, 55f), up);
                    armL = Vector3.Lerp(armL, new Vector3(-35f, 0f, -55f), up);
                    head += new Vector3(0f, 0f, 14f) * up;
                    hips += new Vector3(0f, 0.04f, 0f) * up;
                    break;
                }
                case Emote.Clap:
                {
                    float c = Mathf.Abs(Mathf.Sin(e * 9f));
                    armR = Vector3.Lerp(armR, new Vector3(-82f, -18f + 14f * c, 8f), into);
                    armL = Vector3.Lerp(armL, new Vector3(-82f, 18f - 14f * c, -8f), into);
                    head += new Vector3(-6f, 0f, 0f) * into;
                    break;
                }
            }
            CloakLift = Mathf.MoveTowards(CloakLift, lift, Time.deltaTime * 120f);
        }

        private void Ease(Transform t, Vector3 euler, int slot, float a)
        {
            if (t == null) return;
            var target = Quaternion.Euler(euler);
            current[slot] = a >= 1f ? target : Quaternion.Slerp(current[slot], target, a);
            t.localRotation = current[slot];
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private float lastGlow = -1f;

        public float CastGlow { get; private set; } = 1f;

        public void RefreshGlow() { float l = lastGlow; lastGlow = -1f; ApplyGlow(l < 0f ? 1f : l); }

        private void ApplyGlow(float intensity)
        {
            CastGlow = intensity;
            if (GlowRenderers == null || Mathf.Abs(intensity - lastGlow) < 0.02f) return;
            lastGlow = intensity;
            foreach (var r in GlowRenderers)
            {
                if (r != null) ArtLibrary.SetGlow(r, GlowColor * (1.5f * intensity));
            }
        }
    }
}
