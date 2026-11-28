using UnityEngine;

namespace CatchMe
{
    /// <summary>
    /// Decides when and what the cannons fire, and keeps a light ambient
    /// drizzle running behind the menus.
    /// </summary>
    public class SpawnDirector : MonoBehaviour
    {
        GameManager _gm;
        float _timer;
        float _ambientTimer;

        public bool FiringEnabled;

        static readonly int[] BaseWeights = { 62, 9, 9, 14, 6, 0 };

        public void Init(GameManager gm)
        {
            _gm = gm;
            FiringEnabled = false;
            _timer = 1f;
            _ambientTimer = 0.5f;
        }

        public void ResetForMatch()
        {
            FiringEnabled = false;
            _timer = 0.8f;
        }

        public void Tick(float dt)
        {
            if (_gm == null) return;

            if (_gm.AmbientActive)
            {
                _ambientTimer -= dt;
                if (_ambientTimer <= 0f)
                {
                    _ambientTimer = Random.Range(1.6f, 2.1f);
                    AmbientDrop();
                }
                return;
            }

            _ambientTimer = 0.5f;

            if (_gm.State != GameState.Playing || !FiringEnabled) return;
            if (_gm.Powers != null && _gm.Powers.Has(PowerKind.Freeze)) return;

            _timer -= dt;
            if (_timer <= 0f)
            {
                _timer = NextInterval();
                FireOne();
            }
        }

        void AmbientDrop()
        {
            float x = Random.Range(-6f, 6f);
            SpawnPlan plan = new SpawnPlan();
            plan.Kind = Random.value < 0.8f ? ShotKind.Coin : ShotKind.Gem;
            plan.Phys = ShotPhysicsKind.GravityG;
            plan.Team = Team.Neutral;
            plan.Cannon = CannonKind.Standard;
            plan.Value = plan.Kind == ShotKind.Coin ? 10 : 50;
            plan.X = x;
            _gm.SpawnDrop(plan, x, 11.5f);
        }

        float NextInterval()
        {
            float t;
            if (_gm.Mode == MatchMode.Duel)
                t = Mathf.Lerp(1.05f, 0.5f, _gm.Elapsed / Cfg.DuelTime);
            else
                t = Mathf.Lerp(1.1f, 0.38f, (_gm.Level - 1) / 9f);

            if (_gm.Diff == Difficulty.Easy) t *= 1.12f;
            else if (_gm.Diff == Difficulty.Hard) t *= 0.88f;

            t *= Random.Range(0.85f, 1.15f);

            if (_gm.Events != null) t *= _gm.Events.Jam;

            return Mathf.Max(0.25f, t);
        }

        void FireOne()
        {
            int[] w = _gm.Events != null ? _gm.Events.Weights : null;
            if (w == null || w.Length < 6) w = BaseWeights;

            int total = 0;
            for (int i = 0; i < 6; i++) total += w[i];
            int roll = Random.Range(0, total);
            int index = 0;
            for (int i = 0; i < 6; i++)
            {
                if (roll < w[i])
                {
                    index = i;
                    break;
                }
                roll -= w[i];
            }

            ShotKind kind = (ShotKind)index;
            if (kind == ShotKind.Golden) kind = ShotKind.Powerup;

            Team team;
            if (kind == ShotKind.Bomb || kind == ShotKind.Cursed)
            {
                team = Random.value < 0.65f ? Team.Player : Team.Rival;
            }
            else if (kind == ShotKind.Powerup)
            {
                team = Random.value < 0.85f ? Team.Player : Team.Rival;
            }
            else if (_gm.Mode == MatchMode.Endless)
            {
                team = Random.value < 0.8f ? Team.Player : Team.Rival;
            }
            else
            {
                float r = Random.value;
                team = r < 0.65f ? Team.Player : r < 0.85f ? Team.Rival : Team.Neutral;
            }

            float tx;
            if (_gm.Decoy != null && _gm.Decoy.ActiveDecoy && Random.value < 0.5f)
            {
                team = Team.Player;
                tx = _gm.Decoy.X + Random.Range(-0.4f, 0.4f);
            }
            else if (team == Team.Player)
            {
                tx = (_gm.Player != null ? _gm.Player.X : 0f) + Random.Range(-0.5f, 0.5f);
            }
            else if (team == Team.Rival)
            {
                tx = (_gm.Rival != null ? _gm.Rival.X : 0f) + Random.Range(-0.9f, 0.9f);
            }
            else
            {
                tx = Random.Range(-6.2f, 6.2f);
            }

            tx = Mathf.Clamp(tx, -6.8f, 6.8f);

            SpawnPlan plan = new SpawnPlan();
            plan.Kind = kind;
            plan.Phys = ShotPhysicsKind.GravityG;
            plan.Team = team;
            plan.X = tx;
            plan.Value = ValueFor(kind);
            plan.Cannon = CannonKind.Standard;

            if (kind == ShotKind.Powerup)
            {
                Rarity rarity;
                PowerDef def = PowerTable.Roll(out rarity);
                plan.Power = def.Kind;
                plan.Rarity = rarity;
            }

            Cannon cannon = PickCannon(tx);
            if (cannon != null) cannon.Fire(plan);
            else _gm.SpawnDrop(plan, tx, Cfg.CeilingY);
        }

        static int ValueFor(ShotKind kind)
        {
            switch (kind)
            {
                case ShotKind.Gem: return 50;
                case ShotKind.Powerup: return 25;
                case ShotKind.Bomb: return 0;
                case ShotKind.Cursed: return 0;
                case ShotKind.Golden: return 100;
                default: return 10;
            }
        }

        Cannon PickCannon(float x)
        {
            if (_gm.Cannons == null || _gm.Cannons.Count == 0) return null;

            if (Random.value < 0.7f)
            {
                Cannon best = null;
                float bestD = float.MaxValue;
                for (int i = 0; i < _gm.Cannons.Count; i++)
                {
                    Cannon c = _gm.Cannons[i];
                    if (c == null) continue;
                    float d = Mathf.Abs(c.transform.position.x - x);
                    if (d < bestD)
                    {
                        bestD = d;
                        best = c;
                    }
                }
                if (best != null) return best;
            }

            return _gm.Cannons[Random.Range(0, _gm.Cannons.Count)];
        }
    }

    /// <summary>
    /// Runs the timed special events: warns the player, switches the spawn
    /// table for a while, then restores normal play.
    /// </summary>
    public class EventDirector : MonoBehaviour
    {
        GameManager _gm;
        float _nextEvent;
        bool _warned;
        EventKind _pending;
        EventKind? _last;

        int[] _weights = BaseWeights();

        public EventKind? Active { get; private set; }
        public float Remaining { get; private set; }
        public bool Rage { get; private set; }
        public float Jam { get; private set; }

        public int[] Weights { get { return _weights; } }

        public string ActiveName
        {
            get { return Active.HasValue ? NameOf(Active.Value) : ""; }
        }

        public Color ActiveColor
        {
            get { return Active.HasValue ? ColorOf(Active.Value) : Pal.Dim; }
        }

        public void Init(GameManager gm)
        {
            _gm = gm;
            Jam = 1f;
            ResetForMatch();
        }

        public void ResetForMatch()
        {
            Active = null;
            Remaining = 0f;
            Rage = false;
            Jam = 1f;
            _weights = BaseWeights();
            _nextEvent = Cfg.FirstEvent;
            _warned = false;
            _last = null;
            _pending = PickNext();
            if (_gm != null) _gm.SetBlackout(false);
        }

        public void Tick(float dt)
        {
            if (_gm == null || _gm.State != GameState.Playing) return;

            if (Active.HasValue)
            {
                Remaining -= dt;
                if (Remaining <= 0f) EndEvent();
                return;
            }

            _nextEvent -= dt;

            if (!_warned && _nextEvent <= Cfg.EventWarn)
            {
                _warned = true;
                if (_gm.UI != null) _gm.UI.Banner("!! " + NameOf(_pending) + " INCOMING", Pal.Amber);
                if (_gm.Audio != null) _gm.Audio.Play(Sfx.Event);
            }

            if (_nextEvent <= 0f) StartEvent(_pending);
        }

        void StartEvent(EventKind kind)
        {
            Active = kind;
            Remaining = Cfg.EventDuration;
            _last = kind;
            Rage = kind == EventKind.RivalRage;
            Jam = kind == EventKind.CannonJam ? 0.55f : 1f;
            _weights = WeightsFor(kind);

            if (kind == EventKind.Blackout && _gm != null) _gm.SetBlackout(true);

            if (_gm != null)
            {
                if (_gm.UI != null) _gm.UI.Banner(NameOf(kind) + "!", ColorOf(kind));
                if (_gm.Audio != null) _gm.Audio.Play(Sfx.Event);
            }
        }

        void EndEvent()
        {
            Active = null;
            Remaining = 0f;
            Rage = false;
            Jam = 1f;
            _weights = BaseWeights();
            _warned = false;

            if (_gm != null) _gm.SetBlackout(false);

            _pending = PickNext();
            _nextEvent = Random.Range(16f, 22f);
        }

        EventKind PickNext()
        {
            int[] w = { 20, 20, 20, 15, 15, 10 };
            int total = 0;
            for (int i = 0; i < w.Length; i++) total += w[i];

            EventKind pick = _pending;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                int roll = Random.Range(0, total);
                for (int i = 0; i < w.Length; i++)
                {
                    if (roll < w[i])
                    {
                        pick = (EventKind)i;
                        break;
                    }
                    roll -= w[i];
                }
                if (!_last.HasValue || pick != _last.Value) break;
            }
            return pick;
        }

        static int[] BaseWeights()
        {
            return new int[] { 62, 9, 9, 14, 6, 0 };
        }

        static int[] WeightsFor(EventKind kind)
        {
            switch (kind)
            {
                case EventKind.CoinRush: return new int[] { 90, 10, 0, 0, 0, 0 };
                case EventKind.BombStorm: return new int[] { 30, 0, 10, 60, 0, 0 };
                case EventKind.GemFever: return new int[] { 30, 60, 10, 0, 0, 0 };
                default: return BaseWeights();
            }
        }

        public static string NameOf(EventKind kind)
        {
            switch (kind)
            {
                case EventKind.CoinRush: return "COIN RUSH";
                case EventKind.BombStorm: return "BOMB STORM";
                case EventKind.GemFever: return "GEM FEVER";
                case EventKind.CannonJam: return "CANNON JAM";
                case EventKind.RivalRage: return "RIVAL RAGE";
                default: return "BLACKOUT";
            }
        }

        public static Color ColorOf(EventKind kind)
        {
            switch (kind)
            {
                case EventKind.CoinRush: return Pal.Gold;
                case EventKind.BombStorm: return Pal.Red;
                case EventKind.GemFever: return Pal.Purple;
                case EventKind.CannonJam: return Pal.Amber;
                case EventKind.RivalRage: return Pal.Magenta;
                default: return Pal.Dim;
            }
        }
    }
}
