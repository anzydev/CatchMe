using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatchMe
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        public GameState State = GameState.Menu;
        public MatchMode Mode = MatchMode.Duel;
        public Difficulty Diff = Difficulty.Normal;
        public bool InputEnabled;
        public bool Ready;
        public bool Overtime;

        public ComboSystem Combo;
        public PowerupSystem Powers;

        public int ScorePlayer;
        public int ScoreRival;
        public int Lives = 3;
        public int Level = 1;
        public float TimeLeft = Cfg.DuelTime;
        public float Elapsed;
        public int Catches;
        public int Perfects;
        public int Steals;
        public int MaxCombo;

        public PlayerCatcher Player;
        public RivalAI Rival;
        public DecoyCatcher Decoy;
        public UIManager UI;
        public AudioManager Audio;
        public FxManager Fx;
        public CameraRig Rig;
        public Camera Cam;
        public Transform ProjectilesRoot;
        public readonly List<Cannon> Cannons = new List<Cannon>();
        public SpawnDirector Spawner;
        public EventDirector Events;
        public Light KeyLight;

        public readonly List<Projectile> Pool = new List<Projectile>();

        int _bestDuel;
        int _bestEndless;
        bool _mute;
        bool _timeUpHandled;
        float _nextLifeLevel = 20f;

        public bool MatchRunning { get { return State == GameState.Playing && InputEnabled; } }

        public bool AmbientActive
        {
            get
            {
                return State == GameState.Menu || State == GameState.HowTo || State == GameState.Settings;
            }
        }

        public bool FiringEnabled { get { return Spawner != null && Spawner.FiringEnabled; } }

        public int BestDuel { get { return _bestDuel; } }
        public int BestEndless { get { return _bestEndless; } }
        public int BestScore { get { return Mode == MatchMode.Duel ? _bestDuel : _bestEndless; } }

        void Awake()
        {
            I = this;
            Combo = new ComboSystem();
            Powers = new PowerupSystem();
            LoadPrefs();
        }

        public void Begin()
        {
            Ready = true;
            State = GameState.Menu;
            InputEnabled = false;
            RefreshMute();
            SetMatchCatchersVisible(false);
            if (Decoy != null) Decoy.Deactivate();
            if (UI != null) UI.ShowMenu();
            if (Audio != null) Audio.StopMusic();
        }

        void Update()
        {
            if (!Ready) return;
            InputProxy.Ensure();

            float dt = Time.deltaTime;

            if (State == GameState.Playing || State == GameState.Countdown)
                Elapsed += dt;

            if (State == GameState.Playing)
            {
                if (Mode == MatchMode.Duel)
                {
                    TimeLeft -= dt;
                    if (TimeLeft <= 0f) HandleTimeUp();
                }
                else
                {
                    Level = Mathf.Clamp(1 + Mathf.FloorToInt(Elapsed / 20f), 1, 10);
                    if (Elapsed >= _nextLifeLevel)
                    {
                        _nextLifeLevel += 20f;
                        if (Lives < 3)
                        {
                            Lives++;
                            if (UI != null) UI.Toast("+1 LIFE");
                            if (Audio != null) Audio.Play(Sfx.LevelUp);
                        }
                    }
                }
            }

            if (Player != null) Player.Tick(dt);
            if (Rival != null) Rival.Tick(dt);
            if (Decoy != null) Decoy.Tick(dt);

            for (int i = 0; i < Cannons.Count; i++)
            {
                if (Cannons[i] != null) Cannons[i].Tick(dt);
            }

            if (Spawner != null) Spawner.Tick(dt);
            if (Events != null) Events.Tick(dt);

            if (Combo != null) Combo.Tick(dt);
            if (Powers != null) Powers.Tick(dt);

            float udt = Time.unscaledDeltaTime;
            if (Fx != null) Fx.Tick(udt);
            if (UI != null) UI.Tick(udt);

            HandleInput();
        }

        void HandleInput()
        {
            if (!InputProxy.PausePressed) return;
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
            else if (State == GameState.HowTo || State == GameState.Settings) ToMenu();
        }

        public void StartMatch(MatchMode mode, Difficulty? diff = null)
        {
            StopAllCoroutines();
            Mode = mode;
            if (diff.HasValue)
            {
                Diff = diff.Value;
                PlayerPrefs.SetInt("cm_diff", (int)Diff);
                PlayerPrefs.Save();
            }

            ScorePlayer = 0;
            ScoreRival = 0;
            Catches = 0;
            Perfects = 0;
            Steals = 0;
            MaxCombo = 0;
            Elapsed = 0f;
            TimeLeft = Cfg.DuelTime;
            Overtime = false;
            _timeUpHandled = false;
            Lives = 3;
            Level = 1;
            _nextLifeLevel = 20f;
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (Combo != null) Combo.Reset();
            if (Powers != null) Powers.Clear();
            KillAllProjectiles();
            SetMatchCatchersVisible(true);
            if (Decoy != null) Decoy.Deactivate();

            if (Player != null)
            {
                Player.X = 0f;
                Player.StunTimer = 0f;
                Player.BounceAmt = 0f;
            }
            if (Rival != null)
            {
                Rival.X = 0f;
                Rival.StunTimer = 0f;
                Rival.BounceAmt = 0f;
                Rival.RefreshStats();
            }

            SetBlackout(false);
            if (Spawner != null) Spawner.ResetForMatch();
            if (Events != null) Events.ResetForMatch();

            State = GameState.Countdown;
            InputEnabled = false;
            if (UI != null) UI.ShowHUD(mode);

            StartCoroutine(CountdownRoutine());
        }

        IEnumerator CountdownRoutine()
        {
            yield return null;

            if (UI != null) UI.SetCountdown("3");
            if (Audio != null) Audio.Play(Sfx.Beep);
            yield return new WaitForSeconds(0.75f);

            if (UI != null) UI.SetCountdown("2");
            if (Audio != null) Audio.Play(Sfx.Beep);
            yield return new WaitForSeconds(0.75f);

            if (UI != null) UI.SetCountdown("1");
            if (Audio != null) Audio.Play(Sfx.Beep);
            yield return new WaitForSeconds(0.75f);

            if (UI != null) UI.SetCountdown("GO!");
            if (Audio != null) Audio.Play(Sfx.Go);

            State = GameState.Playing;
            InputEnabled = true;
            if (Spawner != null) Spawner.FiringEnabled = true;
            if (Audio != null) Audio.PlayMusic();

            yield return new WaitForSeconds(0.5f);
            if (UI != null) UI.SetCountdown("");
        }

        public void HandleTimeUp()
        {
            if (_timeUpHandled) return;
            _timeUpHandled = true;

            if (ScorePlayer == ScoreRival)
            {
                Overtime = true;
                TimeLeft = 0f;
                if (UI != null) UI.Banner("OVERTIME", Pal.Gold);
                if (Audio != null) Audio.Play(Sfx.Event);
                SpawnGolden();
            }
            else
            {
                EndRound(ScorePlayer > ScoreRival, "TIME!");
            }
        }

        public void EndRound(bool win, string reason)
        {
            if (State == GameState.RoundOver || State == GameState.Menu) return;

            StopAllCoroutines();
            State = GameState.RoundOver;
            Time.timeScale = 0f;
            InputEnabled = false;
            if (Spawner != null) Spawner.FiringEnabled = false;
            KillAllProjectiles();
            SaveBest();

            if (UI != null)
            {
                UI.SetCountdown("");
                UI.ShowRoundOver(win, reason);
            }
            if (Audio != null)
            {
                Audio.StopMusic();
                Audio.Play(win ? Sfx.Win : Sfx.Lose);
            }
            if (Rig != null)
            {
                Rig.Shake(0.6f);
                Rig.Punch(0.7f);
            }
            AudioListener.pause = false;
        }

        public void Pause()
        {
            if (State != GameState.Playing) return;
            State = GameState.Paused;
            InputEnabled = false;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            if (UI != null) UI.ShowPause();
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Playing;
            InputEnabled = true;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            if (UI != null) UI.ShowHUD(Mode);
        }

        public void Restart()
        {
            StartMatch(Mode, Diff);
        }

        public void ToMenu()
        {
            if (State == GameState.HowTo || State == GameState.Settings || State == GameState.Menu)
            {
                State = GameState.Menu;
                InputEnabled = false;
                Time.timeScale = 1f;
                AudioListener.pause = false;
                SetMatchCatchersVisible(false);
                if (Decoy != null) Decoy.Deactivate();
                if (Audio != null) Audio.StopMusic();
                if (UI != null) UI.ShowMenu();
                return;
            }
            ReloadScene();
        }

        public void Rematch()
        {
            StartMatch(Mode, Diff);
        }

        void ReloadScene()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Scene s = SceneManager.GetActiveScene();
            if (s.buildIndex >= 0) SceneManager.LoadScene(s.buildIndex);
            else SceneManager.LoadScene(s.name);
        }

        void SetMatchCatchersVisible(bool visible)
        {
            if (Player != null && Player.VisualRoot != null)
                Player.VisualRoot.gameObject.SetActive(visible);
            if (Rival != null && Rival.VisualRoot != null)
                Rival.VisualRoot.gameObject.SetActive(visible);
        }

        public void SpawnShot(Cannon cannon, SpawnPlan plan)
        {
            if (cannon == null) return;
            Vector3 from = cannon.MuzzlePos();
            float vx, vy;
            Projectile.ComputeLaunch(plan, from, out vx, out vy);
            Launch(plan, from, vx, vy);
        }

        public void Launch(SpawnPlan plan, Vector3 from, float vx, float vy)
        {
            Projectile p = GetProjectile();
            if (p == null) return;
            p.Launch(plan, from, vx, vy);
        }

        public void Launch(SpawnPlan plan, Vector3 from)
        {
            float vx, vy;
            Projectile.ComputeLaunch(plan, from, out vx, out vy);
            Launch(plan, from, vx, vy);
        }

        public void SpawnDrop(SpawnPlan plan, float x, float y)
        {
            plan.X = x;
            Launch(plan, new Vector3(x, y, 0f), Random.Range(-0.6f, 0.6f), -1.5f);
        }

        public void SpawnGolden()
        {
            SpawnPlan plan = new SpawnPlan();
            plan.Kind = ShotKind.Golden;
            plan.Phys = ShotPhysicsKind.GravityG;
            plan.Team = Team.Neutral;
            plan.Cannon = CannonKind.Mortar;
            plan.Value = 100;
            plan.X = Random.Range(-4f, 4f);
            Launch(plan, new Vector3(plan.X, 10.5f, 0f));
        }

        IEnumerator RespawnGolden()
        {
            yield return new WaitForSeconds(1.5f);
            if (State == GameState.Playing && Overtime) SpawnGolden();
        }

        public void SpawnCoinRain(int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnPlan plan = new SpawnPlan();
                plan.Kind = ShotKind.Coin;
                plan.Phys = ShotPhysicsKind.GravityG;
                plan.Team = Team.Player;
                plan.Cannon = CannonKind.Standard;
                plan.Value = 10;
                float x = Random.Range(-6.5f, 6.5f);
                plan.X = x;
                SpawnDrop(plan, x, Random.Range(10.5f, 12.5f));
            }
        }

        public Projectile GetProjectile()
        {
            for (int i = 0; i < Pool.Count; i++)
            {
                if (!Pool[i].Active) return Pool[i];
            }
            return null;
        }

        public void KillAllProjectiles()
        {
            for (int i = 0; i < Pool.Count; i++)
            {
                if (Pool[i].Active) Pool[i].Consume();
            }
        }

        public Catcher FindCatcher(float x, float radius)
        {
            Catcher best = null;
            float bestD = float.MaxValue;

            if (Decoy != null && Decoy.ActiveDecoy)
            {
                float d = Mathf.Abs(x - Decoy.X);
                if (d <= Decoy.HalfWidth + radius * 0.5f)
                {
                    best = Decoy;
                    bestD = d;
                }
            }
            if (Player != null && !Player.Stunned)
            {
                float d = Mathf.Abs(x - Player.X);
                if (d <= Player.HalfWidth + radius * 0.5f && d < bestD)
                {
                    best = Player;
                    bestD = d;
                }
            }
            if (Rival != null && !Rival.Stunned)
            {
                float d = Mathf.Abs(x - Rival.X);
                if (d <= Rival.HalfWidth + radius * 0.5f && d < bestD)
                {
                    best = Rival;
                }
            }
            return best;
        }

        public float PointerWorldX()
        {
            if (Cam == null) return 0f;
            Vector3 sp = InputProxy.Pointer;
            sp.z = Cam.transform.position.z < 0f ? -Cam.transform.position.z : 15.5f;
            return Cam.ScreenToWorldPoint(sp).x;
        }

        public void SetBlackout(bool on)
        {
            if (KeyLight != null) KeyLight.intensity = on ? 0.12f : 0.55f;
        }

        public void ActivateDecoy(float duration)
        {
            if (Decoy != null) Decoy.Activate(duration);
        }

        public void GrantPower(PowerKind kind)
        {
            PowerDef def = PowerTable.Get(kind);

            if (kind == PowerKind.CoinRain)
            {
                SpawnCoinRain(14);
            }
            else if (kind == PowerKind.Decoy)
            {
                ActivateDecoy(def.Duration);
            }
            else
            {
                Powers.Grant(kind);
            }

            if (UI != null) UI.Toast(def.Name + "!");
            if (Fx != null)
            {
                float px = Player != null ? Player.X : 0f;
                Fx.Popup(def.Name + "!", px, 3.4f, Pal.RarityColor(def.Rarity));
            }
        }

        public void ApplyBomb(Catcher catcher)
        {
            if (catcher == null) return;

            catcher.Stun(Cfg.BombStun);
            catcher.BounceAmt = 1f;

            if (catcher is DecoyCatcher)
            {
                ((DecoyCatcher)catcher).Deactivate();
                if (UI != null) UI.Toast("DECOY LOST");
                return;
            }

            if (catcher.Team == Team.Player)
            {
                if (Mode == MatchMode.Duel)
                {
                    ScorePlayer = Mathf.Max(0, ScorePlayer - 20);
                    if (UI != null) UI.Toast("-20 BOMB");
                }
                else
                {
                    Lives--;
                    if (UI != null) UI.Toast("-1 LIFE");
                    if (Lives <= 0)
                    {
                        EndRound(false, "OUT OF LIVES");
                        return;
                    }
                }
            }
            else
            {
                ScoreRival = Mathf.Max(0, ScoreRival - 20);
                if (UI != null) UI.Toast("-20");
            }
        }

        public void ResolveCatch(Projectile p, Catcher catcher)
        {
            if (p == null || catcher == null) return;

            SpawnPlan plan = p.Plan;
            float off = Mathf.Abs(p.X - catcher.X);
            p.Consume();
            catcher.BounceAmt = 1f;

            switch (plan.Kind)
            {
                case ShotKind.Bomb:
                {
                    if (catcher is DecoyCatcher)
                    {
                        ((DecoyCatcher)catcher).Deactivate();
                        if (UI != null) UI.Toast("DECOY LOST");
                        if (Audio != null) Audio.Play(Sfx.Bomb);
                        if (Fx != null) Fx.CatchBurst(new Vector3(catcher.X, Cfg.MouthY, 0f), Pal.Red);
                        return;
                    }
                    if (catcher.Team == Team.Player && Powers.Has(PowerKind.Shield))
                    {
                        Powers.Remove(PowerKind.Shield);
                        if (UI != null) UI.Toast("SHIELD USED");
                        if (Audio != null) Audio.Play(Sfx.Shield);
                        if (Fx != null) Fx.CatchBurst(new Vector3(catcher.X, Cfg.MouthY, 0f), Pal.Cyan);
                        return;
                    }

                    ApplyBomb(catcher);
                    if (Audio != null) Audio.Play(Sfx.Bomb);
                    if (Fx != null) Fx.CatchBurst(new Vector3(catcher.X, Cfg.MouthY, 0f), Pal.Red);
                    if (Rig != null) Rig.Shake(0.4f);
                    return;
                }
                case ShotKind.Golden:
                {
                    if (Fx != null) Fx.CatchBurst(new Vector3(catcher.X, Cfg.MouthY, 0f), Pal.Gold, 22);
                    if (Audio != null) Audio.Play(Sfx.Golden);
                    if (catcher.Team == Team.Player) EndRound(true, "GOLDEN CATCH");
                    else EndRound(false, "RIVAL GOLDEN");
                    return;
                }
                case ShotKind.Cursed:
                {
                    if (catcher.Team == Team.Rival)
                    {
                        ScoreRival = Mathf.Max(0, ScoreRival - 25);
                        if (UI != null) UI.Toast("RIVAL CURSED");
                        if (Fx != null) Fx.Popup("-25", catcher.X, Cfg.MouthY + 1.2f, Pal.DeepPurple);
                    }
                    else
                    {
                        ScorePlayer = Mathf.Max(0, ScorePlayer - 25);
                        Combo.Reset();
                        if (UI != null) UI.Toast("-25 CURSED");
                        if (Fx != null) Fx.Popup("-25", catcher.X, Cfg.MouthY + 1.2f, Pal.DeepPurple);
                        if (Rig != null) Rig.Shake(0.25f);
                    }
                    if (Audio != null) Audio.Play(Sfx.Cursed);
                    if (Fx != null) Fx.CatchBurst(new Vector3(catcher.X, Cfg.MouthY, 0f), Pal.DeepPurple);
                    return;
                }
            }

            if (catcher.Team == Team.Player) CatchPlayer(catcher, plan, off);
            else CatchRival(catcher, plan);
        }

        void CatchPlayer(Catcher catcher, SpawnPlan plan, float off)
        {
            Combo.Hit();
            MaxCombo = Mathf.Max(MaxCombo, Combo.Count);

            float mult = Combo.Multiplier * Powers.ScoreMult;
            int gain = Mathf.RoundToInt(plan.Value * mult);
            bool perfect = off < 0.25f;
            bool steal = plan.Team == Team.Rival;

            if (perfect)
            {
                gain += 5;
                Perfects++;
            }

            if (steal)
            {
                gain += 5;
                ScoreRival = Mathf.Max(0, ScoreRival - plan.Value);
                Steals++;
                if (UI != null) UI.Toast("STEAL!");
                if (Audio != null) Audio.Play(Sfx.Steal);
                if (Fx != null)
                {
                    Fx.Popup("STEAL!", catcher.X, 2.8f, Pal.Cyan);
                    if (Random.value < 0.5f) Fx.RivalSays("HEY!");
                }
            }

            ScorePlayer += gain;
            Catches++;
            Powers.OnCatch();

            Color c = Projectile.ColorFor(plan);
            if (Fx != null)
            {
                Fx.CatchBurst(new Vector3(catcher.X, Cfg.MouthY, 0f), c);
                Fx.Popup("+" + gain, catcher.X, Cfg.MouthY + 1.2f, c);
            }
            if (Audio != null) Audio.Play(SfxFor(plan.Kind));

            if (plan.Kind == ShotKind.Powerup) GrantPower(plan.Power);

            if (Combo.Count > 0 && Combo.Count % 5 == 0)
            {
                if (Fx != null) Fx.Popup("COMBO x" + Combo.Count, 0f, 3.2f, Pal.Gold);
                if (Audio != null) Audio.Play(Sfx.Combo);
            }
        }

        void CatchRival(Catcher catcher, SpawnPlan plan)
        {
            if (plan.Kind == ShotKind.Powerup)
            {
                ScoreRival += 25;
                if (Fx != null)
                {
                    Fx.Popup("+25", catcher.X, Cfg.MouthY + 1.2f, Pal.Magenta);
                    Fx.RivalSays("MINE!");
                }
                if (Audio != null) Audio.Play(Sfx.Power);
                return;
            }

            if (plan.Team == Team.Player)
            {
                if (UI != null) UI.Toast("STOLEN!");
                if (Fx != null)
                {
                    Fx.Popup("STOLEN!", catcher.X, Cfg.MouthY + 1.6f, Pal.Magenta);
                    Fx.RivalSays("TOO SLOW!");
                }
                Combo.Reset();
                if (Audio != null) Audio.Play(Sfx.Steal);
                return;
            }

            ScoreRival += plan.Value;
            if (Fx != null) Fx.Popup("+" + plan.Value, catcher.X, Cfg.MouthY + 1.2f, Pal.Magenta);
            if (Audio != null) Audio.Play(SfxFor(plan.Kind));
        }

        static Sfx SfxFor(ShotKind kind)
        {
            switch (kind)
            {
                case ShotKind.Gem: return Sfx.Gem;
                case ShotKind.Powerup: return Sfx.Power;
                case ShotKind.Golden: return Sfx.Golden;
                default: return Sfx.Coin;
            }
        }

        public void OnProjectileMiss(Projectile p)
        {
            if (p == null) return;

            if (p.Plan.Kind == ShotKind.Golden)
            {
                if (Overtime && State == GameState.Playing) StartCoroutine(RespawnGolden());
                return;
            }

            if (State != GameState.Playing) return;

            if (Player != null &&
                (p.Plan.Kind == ShotKind.Coin || p.Plan.Kind == ShotKind.Gem) &&
                Mathf.Abs(p.X - Player.X) < 1.5f)
            {
                if (Audio != null) Audio.Play(Sfx.Miss);
            }
        }

        public void SaveBest()
        {
            if (Mode == MatchMode.Duel)
            {
                if (ScorePlayer > _bestDuel)
                {
                    _bestDuel = ScorePlayer;
                    PlayerPrefs.SetInt("cm_best_duel", _bestDuel);
                    PlayerPrefs.Save();
                }
            }
            else
            {
                if (ScorePlayer > _bestEndless)
                {
                    _bestEndless = ScorePlayer;
                    PlayerPrefs.SetInt("cm_best_endless", _bestEndless);
                    PlayerPrefs.Save();
                }
            }
        }

        public void SetDifficulty(Difficulty d)
        {
            Diff = d;
            PlayerPrefs.SetInt("cm_diff", (int)d);
            PlayerPrefs.Save();
            if (Rival != null) Rival.RefreshStats();
            if (UI != null) UI.RefreshDifficulty();
        }

        public bool IsMuted()
        {
            return _mute;
        }

        public void SetMuted(bool m)
        {
            _mute = m;
            PlayerPrefs.SetInt("cm_mute", m ? 1 : 0);
            PlayerPrefs.Save();
            RefreshMute();
        }

        public void RefreshMute()
        {
            AudioListener.volume = _mute ? 0f : 1f;
            if (UI != null) UI.RefreshMute();
        }

        void LoadPrefs()
        {
            _bestDuel = PlayerPrefs.GetInt("cm_best_duel", 0);
            _bestEndless = PlayerPrefs.GetInt("cm_best_endless", 0);
            Diff = (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt("cm_diff", 1), 0, 2);
            _mute = PlayerPrefs.GetInt("cm_mute", 0) == 1;
        }
    }

    public class ComboSystem
    {
        public int Count { get; private set; }
        public int Max { get; private set; }
        public float Timer { get; private set; }

        public float Multiplier
        {
            get
            {
                if (Count >= 30) return 5f;
                if (Count >= 20) return 4f;
                if (Count >= 10) return 3f;
                if (Count >= 5) return 2f;
                return 1f;
            }
        }

        public void Hit()
        {
            Count++;
            if (Count > Max) Max = Count;
            Timer = Cfg.ComboWindow;
        }

        public void Tick(float dt)
        {
            if (Count <= 0) return;
            Timer -= dt;
            if (Timer <= 0f) Count = 0;
        }

        public void Reset()
        {
            Count = 0;
            Timer = 0f;
        }
    }

    public struct ActivePower
    {
        public PowerDef Def;
        public float Remaining;
    }

    public class PowerupSystem
    {
        readonly float[] _timers = new float[10];
        int _surge;

        public bool Has(PowerKind k)
        {
            return _timers[(int)k] > 0f;
        }

        public float Remaining(PowerKind k)
        {
            return _timers[(int)k];
        }

        public void Grant(PowerKind k)
        {
            if (k == PowerKind.CoinRain || k == PowerKind.Decoy) return;
            PowerDef def = PowerTable.Get(k);
            if (k == PowerKind.Surge)
            {
                _surge = Mathf.Min(5, _surge + 3);
                _timers[(int)k] = Mathf.Max(_timers[(int)k], def.Duration);
                return;
            }
            _timers[(int)k] = Mathf.Max(_timers[(int)k], def.Duration);
        }

        public void Remove(PowerKind k)
        {
            _timers[(int)k] = 0f;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            for (int i = 0; i < _timers.Length; i++)
            {
                if (_timers[i] <= 0f) continue;
                _timers[i] -= dt;
                if (_timers[i] < 0f) _timers[i] = 0f;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < _timers.Length; i++) _timers[i] = 0f;
            _surge = 0;
        }

        public float SpeedFactor
        {
            get
            {
                if (Has(PowerKind.Freeze)) return 0f;
                if (Has(PowerKind.SlowMo)) return 0.45f;
                return 1f;
            }
        }

        public float CatchWidthMult { get { return Has(PowerKind.Grow) ? 1.6f : 1f; } }

        public float ScoreMult
        {
            get
            {
                float m = Has(PowerKind.Double) ? 2f : 1f;
                if (Has(PowerKind.Surge)) m *= 5f;
                return m;
            }
        }

        public void OnCatch()
        {
            if (_surge <= 0) return;
            _surge--;
            if (_surge <= 0) Remove(PowerKind.Surge);
        }

        public List<ActivePower> CollectActive()
        {
            List<ActivePower> list = new List<ActivePower>();
            for (int i = 0; i < _timers.Length; i++)
            {
                if (_timers[i] <= 0f) continue;
                ActivePower ap;
                ap.Def = PowerTable.Get((PowerKind)i);
                ap.Remaining = _timers[i];
                list.Add(ap);
            }
            return list;
        }
    }

    public class CameraRig : MonoBehaviour
    {
        Camera _cam;
        Vector3 _basePos;
        float _trauma;
        float _punch;
        float _seed;

        public void Init(Camera cam)
        {
            _cam = cam;
            _basePos = transform.position;
            _seed = Random.value * 100f;
        }

        public void Shake(float amount)
        {
            _trauma = Mathf.Clamp01(_trauma + amount);
        }

        public void Punch(float amount)
        {
            _punch = Mathf.Clamp01(_punch + amount);
        }

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            _trauma = Mathf.MoveTowards(_trauma, 0f, 1.8f * dt);
            _punch = Mathf.MoveTowards(_punch, 0f, 14f * dt);

            float shake = _trauma * _trauma;
            float t = Time.unscaledTime;
            Vector3 offset = new Vector3(
                (Mathf.PerlinNoise(_seed, t * 30f) - 0.5f) * 1.1f * shake,
                (Mathf.PerlinNoise(_seed + 10f, t * 30f) - 0.5f) * 1.1f * shake,
                0f);
            Vector3 sway = new Vector3(Mathf.Sin(t * 0.5f) * 0.06f, Mathf.Cos(t * 0.37f) * 0.05f, 0f);

            transform.position = _basePos + offset + sway;
            transform.rotation = Quaternion.identity;

            if (_cam != null) _cam.fieldOfView = Cfg.CamFov - _punch * 4f;
        }
    }
}
