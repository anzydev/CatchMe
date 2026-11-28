using System.Collections.Generic;
using UnityEngine;

namespace CatchMe
{
    public enum GameState { Menu, Countdown, Playing, Paused, RoundOver, HowTo, Settings }
    public enum MatchMode { Duel, Endless }
    public enum Difficulty { Easy, Normal, Hard }
    public enum Team { Player, Rival, Neutral }
    public enum ShotKind { Coin, Gem, Powerup, Bomb, Cursed, Golden }
    public enum ShotPhysicsKind { GravityG, Gravity2G, Constant, ConstantFast, Feather, Terminal, Drag }
    public enum PowerKind { Magnet, Grow, Double, SlowMo, Shield, CoinRain, Freeze, Repel, Surge, Decoy }
    public enum Rarity { Common, Rare, Epic }
    public enum CannonKind { Standard, Rapid, Mortar, Sniper, Glitter, Floater, Chaos }
    public enum EventKind { CoinRush, BombStorm, GemFever, CannonJam, RivalRage, Blackout }
    public enum Sfx { Coin, Gem, Power, Bomb, Cursed, Miss, Dash, Beep, Go, Combo, Button, Event, Win, Lose, Golden, Steal, Shield, Freeze, LevelUp, Tick }

    public struct SpawnPlan
    {
        public ShotKind Kind;
        public ShotPhysicsKind Phys;
        public Team Team;
        public PowerKind Power;
        public Rarity Rarity;
        public int Value;
        public float X;
        public CannonKind Cannon;
    }

    public static class Cfg
    {
        public const float HalfWidth = 8.2f;
        public const float WallX = 8.45f;
        public const float FloorY = 0f;
        public const float CeilingY = 10.6f;
        public const float MouthY = 1.02f;
        public const float CatchHalf = 1.25f;
        public const float PlayerSpeed = 9.5f;
        public const float DashSpeed = 30f;
        public const float DashTime = 0.16f;
        public const float DashCooldown = 2.5f;
        public const float BombStun = 1.2f;
        public const float DuelTime = 90f;
        public const int DuelTarget = 500;
        public const float ComboWindow = 3.5f;
        public const float FirstEvent = 16f;
        public const float EventDuration = 10f;
        public const float EventWarn = 3f;
        public static readonly Vector3 CamPos = new Vector3(0f, 5.3f, -15.5f);
        public const float CamFov = 44f;

        public static float TravelTime(CannonKind k)
        {
            switch (k)
            {
                case CannonKind.Mortar: return 1.2f;
                case CannonKind.Floater: return 1.7f;
                case CannonKind.Sniper: return 0.85f;
                case CannonKind.Glitter: return 1.9f;
                case CannonKind.Rapid: return 1.05f;
                case CannonKind.Chaos: return 1.5f;
                default: return 1.45f;
            }
        }
    }

    public static class Pal
    {
        public static readonly Color Bg = Hex("#05070F");
        public static readonly Color Cyan = Hex("#35E1FF");
        public static readonly Color Magenta = Hex("#FF3D9A");
        public static readonly Color Gold = Hex("#FFC93C");
        public static readonly Color Green = Hex("#6BFF8E");
        public static readonly Color Red = Hex("#FF5A5A");
        public static readonly Color Purple = Hex("#B06CFF");
        public static readonly Color DeepPurple = Hex("#7A3CFF");
        public static readonly Color Dim = Hex("#8FA3C8");
        public static readonly Color Amber = Hex("#FFB347");
        public static readonly Color Panel = new Color(0.05f, 0.08f, 0.16f, 0.92f);

        public static Color Hex(string hex)
        {
            Color c;
            return ColorUtility.TryParseHtmlString(hex, out c) ? c : Color.white;
        }

        public static Color RarityColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return Cyan;
                case Rarity.Rare: return Purple;
                default: return Gold;
            }
        }
    }

    public class PowerDef
    {
        public PowerKind Kind;
        public string Name;
        public string Desc;
        public Rarity Rarity;
        public float Duration;

        public PowerDef(PowerKind kind, string name, string desc, Rarity rarity, float duration)
        {
            Kind = kind;
            Name = name;
            Desc = desc;
            Rarity = rarity;
            Duration = duration;
        }
    }

    public static class PowerTable
    {
        public static readonly PowerDef[] All =
        {
            new PowerDef(PowerKind.Magnet, "MAGNET", "Pull coins toward you", Rarity.Common, 6f),
            new PowerDef(PowerKind.Grow, "GROW", "Bigger catch zone", Rarity.Common, 8f),
            new PowerDef(PowerKind.Double, "DOUBLE", "Double points", Rarity.Common, 10f),
            new PowerDef(PowerKind.SlowMo, "SLOW MO", "Slow the fall", Rarity.Common, 5f),
            new PowerDef(PowerKind.Shield, "SHIELD", "Block one bomb", Rarity.Rare, 10f),
            new PowerDef(PowerKind.CoinRain, "COIN RAIN", "Coins from the sky", Rarity.Rare, 0f),
            new PowerDef(PowerKind.Freeze, "FREEZE", "Freeze all shots", Rarity.Rare, 3f),
            new PowerDef(PowerKind.Repel, "REPEL", "Push bombs away", Rarity.Rare, 6f),
            new PowerDef(PowerKind.Surge, "SURGE", "x5 score, 3 catches", Rarity.Epic, 8f),
            new PowerDef(PowerKind.Decoy, "DECOY", "A rival-catching decoy", Rarity.Epic, 5f)
        };

        public static PowerDef Get(PowerKind k)
        {
            return All[(int)k];
        }

        public static PowerDef Roll(out Rarity rarity)
        {
            int r = Random.Range(0, 100);
            rarity = r < 62 ? Rarity.Common : r < 92 ? Rarity.Rare : Rarity.Epic;
            List<PowerDef> list = new List<PowerDef>();
            for (int i = 0; i < All.Length; i++)
            {
                if (All[i].Rarity == rarity) list.Add(All[i]);
            }
            return list[Random.Range(0, list.Count)];
        }
    }

    public static class MX
    {
        public static float Clamp01(float v)
        {
            return v < 0f ? 0f : v > 1f ? 1f : v;
        }

        public static float OutCubic(float t)
        {
            t = Clamp01(t);
            float u = 1f - t;
            return 1f - u * u * u;
        }

        public static float OutBack(float t)
        {
            float u = Clamp01(t) - 1f;
            return 1f + u * u * (2.70158f * u + 1.70158f);
        }

        public static float InOut(float t)
        {
            t = Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
