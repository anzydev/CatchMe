using UnityEngine;

namespace CatchMe
{
    /// <summary>
    /// Shared base for anything that catches shots at the mouth line.
    /// </summary>
    public abstract class Catcher : MonoBehaviour
    {
        public Team Team;
        public float X;
        public float HalfWidth = Cfg.CatchHalf;
        public bool Stunned;
        public bool Ghost;
        public bool ShowLabel;
        public float StunTimer;
        public float BounceAmt;
        public Color BodyColor;

        public Transform VisualRoot { get; private set; }

        protected GameManager _gm;
        Transform _bodyT, _rimT, _glowT;
        MeshRenderer _bodyR, _rimR, _glowR;
        GameObject _label;
        MaterialPropertyBlock _bodyMpb, _rimMpb, _glowMpb;

        public virtual void Init(GameManager gm, Team team)
        {
            _gm = gm;
            Team = team;
            if (!Ghost) ShowLabel = true;
            switch (team)
            {
                case Team.Player: BodyColor = Pal.Cyan; break;
                case Team.Rival: BodyColor = Pal.Magenta; break;
                default: BodyColor = Pal.Dim; break;
            }
            _bodyMpb = new MaterialPropertyBlock();
            _rimMpb = new MaterialPropertyBlock();
            _glowMpb = new MaterialPropertyBlock();
            BuildVisual();
            ApplyColors();
            ApplySize();
        }

        void BuildVisual()
        {
            VisualRoot = new GameObject("Visual").transform;
            VisualRoot.SetParent(transform, false);

            Material bodyMat = Ghost ? MatLib.Unlit(new Color(0.3f, 0.9f, 1f, 0.35f)) : MatLib.EmissiveWhite();
            MeshRenderer br;
            _bodyT = MeshChild("Body", MeshLib.Prim("sphere"), bodyMat, out br);
            _bodyR = br;

            Material rimMat = Ghost ? MatLib.Unlit(new Color(0.4f, 0.95f, 1f, 0.6f)) : MatLib.Unlit(Color.white);
            MeshRenderer rr;
            _rimT = MeshChild("Rim", MeshLib.Prim("sphere"), rimMat, out rr);
            _rimR = rr;

            MeshRenderer gr;
            _glowT = MeshChild("Glow", MeshLib.Quad, MatLib.Glow(Color.white), out gr);
            _glowR = gr;

            GameObject labelGo = new GameObject("Label");
            labelGo.transform.SetParent(VisualRoot, false);
            labelGo.transform.localPosition = new Vector3(0f, Cfg.MouthY + 0.9f, -0.4f);
            TextMesh tm = labelGo.AddComponent<TextMesh>();
            tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.fontSize = 40;
            tm.characterSize = 0.08f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.text = Team == Team.Rival ? "RIVAL" : "YOU";
            tm.color = BodyColor;
            MeshRenderer lr = labelGo.GetComponent<MeshRenderer>();
            if (lr == null) lr = labelGo.AddComponent<MeshRenderer>();
            if (tm.font != null) lr.sharedMaterial = tm.font.material;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            _label = labelGo;
            _label.SetActive(ShowLabel);
        }

        Transform MeshChild(string name, Mesh mesh, Material mat, out MeshRenderer renderer)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(VisualRoot, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        protected virtual void ApplySize()
        {
            float w = HalfWidth;
            float b = BounceAmt;
            if (_bodyT != null)
            {
                _bodyT.localPosition = new Vector3(0f, Cfg.MouthY - 0.3f, 0f);
                _bodyT.localScale = new Vector3(w * 1.6f * (1f + b * 0.15f), 0.55f * (1f - b * 0.25f), 0.9f);
            }
            if (_rimT != null)
            {
                _rimT.localPosition = new Vector3(0f, Cfg.MouthY, 0f);
                _rimT.localScale = new Vector3(w * 2f, 0.07f, 0.14f);
            }
            if (_glowT != null)
            {
                _glowT.localPosition = new Vector3(0f, Cfg.MouthY - 0.1f, 0.5f);
                _glowT.localScale = new Vector3(w * 3.2f, w * 3.2f * 0.55f, 1f);
            }
        }

        protected void ApplyColors()
        {
            if (_glowR == null) return;
            if (Ghost)
            {
                _glowMpb.SetColor("_Color", new Color(0.35f, 0.95f, 1f, 0.18f));
                _glowR.SetPropertyBlock(_glowMpb);
                return;
            }
            _bodyMpb.SetColor("_BaseColor", BodyColor);
            _bodyMpb.SetColor("_Color", BodyColor);
            _bodyMpb.SetColor("_EmissionColor", BodyColor * 0.35f);
            _bodyR.SetPropertyBlock(_bodyMpb);
            _rimMpb.SetColor("_Color", BodyColor);
            _rimR.SetPropertyBlock(_rimMpb);
            _glowMpb.SetColor("_Color", new Color(BodyColor.r, BodyColor.g, BodyColor.b, 0.5f));
            _glowR.SetPropertyBlock(_glowMpb);
        }

        public void Stun(float seconds)
        {
            StunTimer = Mathf.Max(StunTimer, seconds);
        }

        public virtual void Tick(float dt)
        {
            if (StunTimer > 0f)
            {
                StunTimer -= dt;
                if (StunTimer < 0f) StunTimer = 0f;
            }
            Stunned = StunTimer > 0f;
            if (_bodyR != null && !Ghost)
                _bodyR.enabled = !Stunned || Mathf.Repeat(Time.time * 12f, 1f) > 0.5f;
            BounceAmt = Mathf.MoveTowards(BounceAmt, 0f, 6f * dt);
            transform.position = new Vector3(X, 0f, 0f);
            ApplySize();
            ApplyColors();
        }
    }

    public class PlayerCatcher : Catcher
    {
        public bool Dashing { get; private set; }
        public bool DashReady { get { return _dashCooldown <= 0f; } }
        public float DashReady01 { get { return Mathf.Clamp01(1f - _dashCooldown / Cfg.DashCooldown); } }

        float _dashTimer;
        float _dashCooldown;
        float _dashDir;

        public override void Tick(float dt)
        {
            if (_gm != null && _gm.MatchRunning && !Stunned)
            {
                if (_dashTimer > 0f)
                {
                    _dashTimer -= dt;
                    X += _dashDir * Cfg.DashSpeed * dt;
                    Dashing = _dashTimer > 0f;
                }
                else
                {
                    Dashing = false;
                    float axis = InputProxy.MoveAxis;
                    if (Mathf.Abs(axis) > 0.01f)
                    {
                        X += axis * Cfg.PlayerSpeed * dt;
                    }
                    else if (Time.unscaledTime - InputProxy.LastPointerMove < 2.5f)
                    {
                        X = Mathf.MoveTowards(X, _gm.PointerWorldX(), Cfg.PlayerSpeed * 1.15f * dt);
                    }

                    if (InputProxy.DashPressed && _dashCooldown <= 0f)
                    {
                        _dashDir = Mathf.Abs(axis) > 0.01f ? Mathf.Sign(axis) : (_gm.PointerWorldX() >= X ? 1f : -1f);
                        _dashTimer = Cfg.DashTime;
                        _dashCooldown = Cfg.DashCooldown;
                        Dashing = true;
                        if (_gm.Audio != null) _gm.Audio.Play(Sfx.Dash);
                    }
                }
            }
            else
            {
                Dashing = false;
            }

            _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);
            X = Mathf.Clamp(X, -7.4f, 7.4f);
            base.Tick(dt);
        }

        protected override void ApplySize()
        {
            HalfWidth = Cfg.CatchHalf * (_gm != null && _gm.Powers != null ? _gm.Powers.CatchWidthMult : 1f);
            base.ApplySize();
        }
    }

    public class RivalAI : Catcher
    {
        public bool Rage { get { return _gm != null && _gm.Events != null && _gm.Events.Rage; } }

        Projectile _target;
        float _retarget;
        float _retargetEvery = 0.24f;
        float _errMax = 0.65f;
        float _err;
        float _speed = 9.2f;

        public override void Init(GameManager gm, Team team)
        {
            base.Init(gm, team);
            RefreshStats();
        }

        public void RefreshStats()
        {
            if (_gm == null) return;
            switch (_gm.Diff)
            {
                case Difficulty.Easy:
                    _retargetEvery = 0.42f;
                    _speed = 7f;
                    _errMax = 1.3f;
                    break;
                case Difficulty.Hard:
                    _retargetEvery = 0.11f;
                    _speed = 11.5f;
                    _errMax = 0.22f;
                    break;
                default:
                    _retargetEvery = 0.24f;
                    _speed = 9.2f;
                    _errMax = 0.65f;
                    break;
            }
            _retarget = 0f;
        }

        void PickTarget()
        {
            _target = null;
            float best = 0f;
            if (_gm != null)
            {
                for (int i = 0; i < _gm.Pool.Count; i++)
                {
                    Projectile p = _gm.Pool[i];
                    if (!p.Active || p.Plan.Team != Team.Rival) continue;
                    if (p.Plan.Kind != ShotKind.Coin && p.Plan.Kind != ShotKind.Gem && p.Plan.Kind != ShotKind.Powerup) continue;
                    float eta = (p.Y - Cfg.MouthY) / Mathf.Max(1.2f, -p.VY);
                    float score = p.Plan.Value / Mathf.Max(0.1f, eta + 0.3f);
                    if (score > best)
                    {
                        best = score;
                        _target = p;
                    }
                }
            }
            _retarget = _retargetEvery;
            _err = Random.Range(-_errMax, _errMax) * (Rage ? 0.7f : 1f);
        }

        public override void Tick(float dt)
        {
            if (_gm != null && _gm.MatchRunning && !Stunned)
            {
                _retarget -= dt;
                if (_target == null || !_target.Active || _target.Plan.Team != Team.Rival ||
                    _target.Plan.Kind == ShotKind.Bomb || _target.Plan.Kind == ShotKind.Cursed ||
                    _retarget <= 0f)
                {
                    PickTarget();
                }

                float dest = X;
                if (_target != null && _target.Active) dest = _target.X + _err;

                Projectile bomb = null;
                float bestD = 2f;
                for (int i = 0; i < _gm.Pool.Count; i++)
                {
                    Projectile p = _gm.Pool[i];
                    if (!p.Active || p.Plan.Team != Team.Rival || p.Plan.Kind != ShotKind.Bomb) continue;
                    if (p.Y < 2f || p.Y > 6f) continue;
                    float d = Mathf.Abs(p.X - X);
                    if (d < bestD)
                    {
                        bestD = d;
                        bomb = p;
                    }
                }
                if (bomb != null) dest = X + (bomb.X >= X ? -1.6f : 1.6f);

                float sp = _speed * (Rage ? 1.4f : 1f);
                if (_gm.Mode == MatchMode.Duel)
                {
                    if (_gm.ScoreRival < _gm.ScorePlayer - 100f) sp *= 1.15f;
                    else if (_gm.ScoreRival > _gm.ScorePlayer + 150f) sp *= 0.92f;
                }

                X = Mathf.MoveTowards(X, dest, sp * dt);
                X = Mathf.Clamp(X, -7.4f, 7.4f);
            }
            base.Tick(dt);
        }
    }

    public class DecoyCatcher : Catcher
    {
        public bool ActiveDecoy { get; private set; }

        float _timer;

        public override void Init(GameManager gm, Team team)
        {
            Ghost = true;
            ShowLabel = false;
            base.Init(gm, team);
            if (VisualRoot != null) VisualRoot.gameObject.SetActive(false);
        }

        public void Activate(float duration)
        {
            if (_gm == null) return;
            float dir = Random.value < 0.5f ? -1f : 1f;
            float px = _gm.Player != null ? _gm.Player.X : 0f;
            if (Mathf.Abs(px) > 2f) dir = px > 0f ? -1f : 1f;
            X = Mathf.Clamp(px + dir * 2.6f, -7.5f, 7.5f);
            _timer = duration;
            ActiveDecoy = true;
            if (VisualRoot != null) VisualRoot.gameObject.SetActive(true);
            ApplyColors();
        }

        public void Deactivate()
        {
            _timer = 0f;
            ActiveDecoy = false;
            if (VisualRoot != null) VisualRoot.gameObject.SetActive(false);
        }

        public override void Tick(float dt)
        {
            if (!ActiveDecoy) return;
            _timer -= dt;
            if (_timer <= 0f)
            {
                Deactivate();
                return;
            }
            base.Tick(dt);
        }
    }
}
