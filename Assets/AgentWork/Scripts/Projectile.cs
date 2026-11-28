using UnityEngine;

namespace CatchMe
{
    /// <summary>
    /// Pooled falling shot: coins, gems, powerups, bombs, cursed and golden coins.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        public bool Active { get; private set; }
        public SpawnPlan Plan;
        public float VX, VY, Age, Radius, Seed;
        public float X, Y;

        GameManager _gm;
        Transform _bodyT, _glowT, _shadowT;
        MeshFilter _bodyMf;
        MeshRenderer _bodyR, _glowR, _shadowR;
        MaterialPropertyBlock _bodyMpb, _glowMpb, _shadowMpb;
        TrailRenderer _trail;
        Vector3 _baseScale;
        Color _color;
        bool _bounced;
        float _bounceAge;

        public static float RadiusFor(SpawnPlan plan)
        {
            switch (plan.Kind)
            {
                case ShotKind.Coin: return 0.3f;
                case ShotKind.Gem: return 0.34f;
                case ShotKind.Powerup: return 0.4f;
                case ShotKind.Bomb: return 0.42f;
                case ShotKind.Cursed: return 0.34f;
                case ShotKind.Golden: return 0.55f;
                default: return 0.3f;
            }
        }

        public static Color ColorFor(SpawnPlan plan)
        {
            switch (plan.Kind)
            {
                case ShotKind.Coin: return Pal.Cyan;
                case ShotKind.Gem: return Pal.Purple;
                case ShotKind.Powerup: return Pal.RarityColor(plan.Rarity);
                case ShotKind.Bomb: return Pal.Red;
                case ShotKind.Cursed: return Pal.DeepPurple;
                case ShotKind.Golden: return Pal.Gold;
                default: return Pal.Cyan;
            }
        }

        public void Build(GameManager gm)
        {
            _gm = gm;
            _bodyMpb = new MaterialPropertyBlock();
            _glowMpb = new MaterialPropertyBlock();
            _shadowMpb = new MaterialPropertyBlock();

            MeshRenderer br;
            _bodyT = MeshChild("Body", MeshLib.Prim("sphere"), MatLib.EmissiveWhite(), out br);
            _bodyR = br;
            _bodyMf = _bodyT.GetComponent<MeshFilter>();

            MeshRenderer gr;
            _glowT = MeshChild("Glow", MeshLib.Quad, MatLib.Glow(Color.white), out gr);
            _glowR = gr;

            MeshRenderer sr;
            _shadowT = MeshChild("Shadow", MeshLib.QuadXZ, MatLib.Shadow(), out sr);
            _shadowR = sr;

            _trail = gameObject.AddComponent<TrailRenderer>();
            _trail.time = 0.22f;
            _trail.minVertexDistance = 0.08f;
            _trail.numCapVertices = 2;
            _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _trail.receiveShadows = false;
            _trail.material = MatLib.Unlit(Color.white);
            _trail.emitting = false;
            _trail.autodestruct = false;
        }

        Transform MeshChild(string name, Mesh mesh, Material mat, out MeshRenderer renderer)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        public void Launch(SpawnPlan plan, Vector3 from, float vx, float vy)
        {
            Plan = plan;
            X = from.x;
            Y = from.y;
            VX = vx;
            VY = vy;
            Age = 0f;
            Seed = Random.value * 100f;
            Radius = RadiusFor(plan);
            _color = ColorFor(plan);
            _bounced = false;
            _bounceAge = 0f;
            Active = true;
            gameObject.SetActive(true);
            transform.position = new Vector3(X, Y, 0f);

            Mesh mesh;
            switch (plan.Kind)
            {
                case ShotKind.Coin:
                case ShotKind.Golden:
                    mesh = MeshLib.Prim("cylinder");
                    break;
                case ShotKind.Gem:
                case ShotKind.Cursed:
                case ShotKind.Powerup:
                    mesh = MeshLib.Gem;
                    break;
                default:
                    mesh = MeshLib.Prim("sphere");
                    break;
            }
            _bodyMf.sharedMesh = mesh;

            switch (plan.Kind)
            {
                case ShotKind.Coin:
                    _baseScale = new Vector3(Radius * 2f, 0.045f, Radius * 2f);
                    break;
                case ShotKind.Golden:
                    _baseScale = new Vector3(Radius * 2.2f, 0.05f, Radius * 2.2f);
                    break;
                default:
                    _baseScale = Vector3.one * (Radius * 2f);
                    break;
            }
            _bodyT.localScale = _baseScale;

            _bodyMpb.SetColor("_BaseColor", _color);
            _bodyMpb.SetColor("_Color", _color);
            _bodyMpb.SetColor("_EmissionColor", _color * 1.6f);
            _bodyR.SetPropertyBlock(_bodyMpb);

            _trail.Clear();
            _trail.startWidth = Radius * 0.9f;
            _trail.endWidth = 0f;
            _trail.startColor = new Color(_color.r, _color.g, _color.b, 0.6f);
            _trail.endColor = new Color(_color.r, _color.g, _color.b, 0f);
            _trail.emitting = true;

            UpdateVisuals();
        }

        public void Consume()
        {
            Active = false;
            if (_trail != null)
            {
                _trail.emitting = false;
                _trail.Clear();
            }
            gameObject.SetActive(false);
        }

        void Miss()
        {
            if (_gm != null) _gm.OnProjectileMiss(this);
            Consume();
        }

        void Update()
        {
            if (!Active || _gm == null) return;
            GameState st = _gm.State;
            bool ambient = st == GameState.Menu || st == GameState.HowTo || st == GameState.Settings;
            if (st != GameState.Playing && !ambient) return;

            float speed = _gm.Powers != null ? _gm.Powers.SpeedFactor : 1f;
            float dt = Time.deltaTime * speed;
            if (dt <= 0f) return;

            Age += dt;
            if (Age > 30f)
            {
                Consume();
                return;
            }

            switch (Plan.Phys)
            {
                case ShotPhysicsKind.GravityG:
                    VY -= 9.81f * dt;
                    break;
                case ShotPhysicsKind.Gravity2G:
                    VY -= 19.62f * dt;
                    break;
                case ShotPhysicsKind.Constant:
                case ShotPhysicsKind.ConstantFast:
                    break;
                case ShotPhysicsKind.Feather:
                    VY = Mathf.MoveTowards(VY, -4.2f, 3.5f * dt);
                    VX += Mathf.Sin((Age + Seed) * 2.1f) * 1.8f * dt;
                    break;
                case ShotPhysicsKind.Terminal:
                    VY = Mathf.MoveTowards(VY, -9f, 20f * dt);
                    break;
                case ShotPhysicsKind.Drag:
                    VY -= 9.81f * dt;
                    VY *= 1f / (1f + 0.5f * dt);
                    VX *= 1f / (1f + 0.5f * dt);
                    break;
            }

            if (!ambient && _gm.Player != null)
            {
                if (Plan.Team == Team.Player && Y < 7f && _gm.Powers.Has(PowerKind.Magnet) &&
                    (Plan.Kind == ShotKind.Coin || Plan.Kind == ShotKind.Gem))
                {
                    VX += Mathf.Clamp((_gm.Player.X - X) * 2.2f, -6f, 6f) * dt;
                }
                if (Plan.Team == Team.Player && Y < 6.5f && _gm.Powers.Has(PowerKind.Repel) &&
                    (Plan.Kind == ShotKind.Bomb || Plan.Kind == ShotKind.Cursed))
                {
                    float away = X >= _gm.Player.X ? 1f : -1f;
                    VX += away * 7f * dt;
                }
            }

            X += VX * dt;
            Y += VY * dt;

            float limit = Cfg.HalfWidth - Radius;
            if (X > limit)
            {
                X = limit;
                VX = -Mathf.Abs(VX) * 0.6f;
            }
            else if (X < -limit)
            {
                X = -limit;
                VX = Mathf.Abs(VX) * 0.6f;
            }

            if (!_bounced && !ambient && Y <= Cfg.MouthY + Radius * 0.6f)
            {
                Catcher c = _gm.FindCatcher(X, Radius);
                if (c != null)
                {
                    _gm.ResolveCatch(this, c);
                    return;
                }
            }

            if (Y <= Cfg.FloorY + Radius)
            {
                Y = Cfg.FloorY + Radius;
                if (!_bounced)
                {
                    if (VY < -2.2f)
                    {
                        VY = -VY * Restitution(Plan.Phys);
                        VX *= 0.85f;
                        VX += Random.Range(-0.6f, 0.6f);
                    }
                    else
                    {
                        VY = 0f;
                        VX *= 0.9f;
                    }
                    _bounced = true;
                }
                else
                {
                    VY = 0f;
                    _bounceAge += dt;
                    if (_bounceAge > 1.2f)
                    {
                        Miss();
                        return;
                    }
                }
            }

            if (Y < Cfg.FloorY - 1f || Y < -1.5f)
            {
                Miss();
                return;
            }

            transform.position = new Vector3(X, Y, 0f);
            UpdateVisuals();
        }

        static float Restitution(ShotPhysicsKind p)
        {
            switch (p)
            {
                case ShotPhysicsKind.GravityG: return 0.45f;
                case ShotPhysicsKind.Gravity2G: return 0.5f;
                case ShotPhysicsKind.Constant: return 0.35f;
                case ShotPhysicsKind.ConstantFast: return 0.35f;
                default: return 0.35f;
            }
        }

        void UpdateVisuals()
        {
            switch (Plan.Kind)
            {
                case ShotKind.Coin:
                case ShotKind.Golden:
                    _bodyT.localRotation = Quaternion.Euler(0f, 0f, Age * 180f) * Quaternion.Euler(90f, 0f, 0f);
                    break;
                case ShotKind.Gem:
                case ShotKind.Cursed:
                case ShotKind.Powerup:
                    _bodyT.localRotation = Quaternion.Euler(Age * 90f, Age * 140f, 0f);
                    break;
                default:
                    _bodyT.localRotation = Quaternion.Euler(Age * 45f, Age * 70f, 0f);
                    break;
            }

            float pulse = 1f;
            if (Plan.Kind == ShotKind.Powerup) pulse = 1f + Mathf.Sin(Age * 6f) * 0.08f;
            else if (Plan.Kind == ShotKind.Bomb) pulse = 1f + Mathf.Sin(Age * 14f) * 0.08f;
            _bodyT.localScale = _baseScale * pulse;

            bool golden = Plan.Kind == ShotKind.Golden;
            float gs = Radius * (golden ? 7f : 5f) * (1f + Mathf.Sin(Age * 5f) * 0.12f);
            _glowT.localPosition = new Vector3(0f, 0f, 0.3f);
            _glowT.localScale = new Vector3(gs, gs, 1f);
            _glowMpb.SetColor("_Color", new Color(_color.r, _color.g, _color.b, 0.55f));
            _glowR.SetPropertyBlock(_glowMpb);

            float ss = Radius * 3.5f;
            _shadowT.localPosition = new Vector3(0f, -Y + 0.03f, 0f);
            _shadowT.localScale = new Vector3(ss, 1f, ss);
            _shadowMpb.SetColor("_Color", new Color(0f, 0f, 0f, 0.35f * Mathf.Clamp01(1f - Y / 12f)));
            _shadowR.SetPropertyBlock(_shadowMpb);
        }

        /// <summary>
        /// Solves launch velocity from a cannon muzzle to the plan's target X at mouth height.
        /// </summary>
        public static void ComputeLaunch(SpawnPlan plan, Vector3 from, out float vx, out float vy)
        {
            float dx = plan.X - from.x;
            float dy = from.y - Cfg.MouthY;
            float T = Cfg.TravelTime(plan.Cannon);

            switch (plan.Phys)
            {
                case ShotPhysicsKind.Gravity2G:
                {
                    float g = 19.62f;
                    vy = (0.5f * g * T * T - dy) / T;
                    vx = dx / T;
                    break;
                }
                case ShotPhysicsKind.Constant:
                {
                    vy = -3.4f;
                    float t = Mathf.Max(0.25f, dy / 3.4f);
                    vx = dx / t;
                    break;
                }
                case ShotPhysicsKind.ConstantFast:
                {
                    vy = -6.8f;
                    float t = Mathf.Max(0.25f, dy / 6.8f);
                    vx = dx / t;
                    break;
                }
                case ShotPhysicsKind.Feather:
                {
                    vy = 0f;
                    vx = dx / 2.4f;
                    break;
                }
                case ShotPhysicsKind.Terminal:
                {
                    float h = Mathf.Max(0.1f, dy);
                    float t = (-2f + Mathf.Sqrt(4f + 40f * h)) / 20f;
                    vy = -2f;
                    vx = dx / Mathf.Max(0.3f, t);
                    break;
                }
                case ShotPhysicsKind.Drag:
                {
                    float g = 9.81f;
                    vy = (0.5f * g * T * T - dy) / T;
                    vx = dx / T;
                    break;
                }
                default:
                {
                    float g = 9.81f;
                    vy = (0.5f * g * T * T - dy) / T;
                    vx = dx / T;
                    break;
                }
            }

            if (plan.Cannon == CannonKind.Chaos)
            {
                vx += Random.Range(-1.5f, 1.5f);
                vy += Random.Range(-1f, 1f);
            }

            vx = Mathf.Clamp(vx, -9f, 9f);
            vy = Mathf.Clamp(vy, -14f, 12f);
        }
    }
}
