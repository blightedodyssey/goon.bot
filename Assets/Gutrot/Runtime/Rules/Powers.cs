using System.Collections.Generic;
using UnityEngine;

namespace Gutrot
{
    public enum Tier { Raw, Ripe, Rotten, Hallowed }

    /// <summary>What a beaten belly leaves in you. The heart's meal decides which one, luck and skill decide how strong.</summary>
    public readonly struct Power
    {
        public readonly FoodKind Kind;
        public readonly Tier Tier;
        public Power(FoodKind kind, Tier tier) { Kind = kind; Tier = tier; }

        public string Name => Names[(int)Kind];
        public string Says => Words[(int)Kind];

        static readonly string[] Names = { "Spore Breath", "Stone Gut", "Slipskin", "Hinge Jaw", "Barbs", "Lantern", "Old Hunger", "Echo", "Big Sneeze", "Hush" };
        static readonly string[] Words =
        {
            "your breath reaches further",
            "what you spit cracks things too big to eat",
            "you slide faster",
            "you can swallow things bigger than you",
            "the belly's first bites miss, and pods burst when you ram them",
            "danger inside you slows down, and nothing outside flees",
            "every meal makes you grow more",
            "what you knock down stays down longer",
            "your spit goes off and knocks down everything near it",
            "hunters take longer to make up their minds"
        };

        /// <summary>A fuller belly, more petals left and more dives behind you all tilt the odds. Nothing is ever certain.</summary>
        public static Power Roll(System.Random random, FoodKind kind, int rooms, int petals, int divesWon)
        {
            float luck = 0.45f * Mathf.Clamp01(rooms / (float)BellyMap.MaxRooms) + 0.25f * Mathf.Clamp01(petals / (float)DiveRun.MaxPetals)
                                                                                + 0.3f * Mathf.Clamp01(divesWon / 4f);
            float[] odds = Odds(luck);
            float pick = (float)random.NextDouble();
            for (int t = 3; t > 0; t--) if ((pick -= odds[t]) < 0f) return new Power(kind, (Tier)t);
            return new Power(kind, Tier.Raw);
        }

        /// <summary>The chance of each tier. They add up to 1.</summary>
        public static float[] Odds(float luck)
        {
            float hallowed = Mathf.Lerp(0.01f, 0.18f, luck), rotten = Mathf.Lerp(0.05f, 0.37f, luck), ripe = Mathf.Lerp(0.24f, 0.33f, luck);
            return new[] { 1f - ripe - rotten - hallowed, ripe, rotten, hallowed };
        }
    }

    /// <summary>Every power you hold, at most one of each kind, and what they add up to. Nothing else knows the numbers.</summary>
    public sealed class PowerSet
    {
        static readonly float[] BreathBy = { 1.2f, 1.35f, 1.55f, 1.85f }, CrackBy = { 0.75f, 0.65f, 0.55f, 0.4f }, StuckBy = { 0.5f, 0.9f, 1.3f, 1.8f },
            SpeedBy = { 1.12f, 1.2f, 1.3f, 1.42f }, JawBy = { 1.05f, 1.18f, 1.34f, 1.55f }, SlowBy = { 0.92f, 0.86f, 0.79f, 0.7f }, HungerBy = { 1.2f, 1.35f, 1.55f, 1.9f },
            LimpBy = { 1.35f, 1.6f, 1.9f, 2.4f }, BlastBy = { 2.5f, 3.5f, 4.5f, 6f }, HushBy = { 0.8f, 0.66f, 0.52f, 0.4f };

        readonly List<Power> _held = new List<Power>();
        public IReadOnlyList<Power> Held => _held;

        /// <summary>A second one of the same kind and tier ripens the one you have. A weaker one changes nothing but is never worse.</summary>
        public Power Add(Power power)
        {
            for (int i = 0; i < _held.Count; i++)
            {
                if (_held[i].Kind != power.Kind) continue;
                Tier tier = power.Tier == _held[i].Tier && power.Tier < Tier.Hallowed ? power.Tier + 1 : (Tier)Mathf.Max((int)power.Tier, (int)_held[i].Tier);
                return _held[i] = new Power(power.Kind, tier);
            }
            _held.Add(power);
            return power;
        }

        /// <summary>What a burst leaves you with: one power drawn at random from the best tier you held. Null if you held none.</summary>
        public Power? KeepOne(System.Random random)
        {
            Tier best = Tier.Raw;
            foreach (Power p in _held) if (p.Tier > best) best = p.Tier;
            List<Power> top = _held.FindAll(p => p.Tier == best);
            _held.Clear();
            if (top.Count == 0) return null;
            _held.Add(top[random.Next(top.Count)]);
            return _held[0];
        }

        int Of(FoodKind kind)
        {
            foreach (Power p in _held) if (p.Kind == kind) return (int)p.Tier;
            return -1;
        }

        float By(FoodKind kind, float[] table, float otherwise) { int t = Of(kind); return t < 0 ? otherwise : table[t]; }

        /// <summary>Times the normal reach of a breath.</summary>
        public float Breath => By(FoodKind.Puffcap, BreathBy, 1f);
        /// <summary>A thing too big to eat keeps this share of its size when something spat hits it.</summary>
        public float Crack => By(FoodKind.Pebblet, CrackBy, 1f);
        /// <summary>Extra seconds the guardian stays stuck.</summary>
        public float Stuck => By(FoodKind.Pebblet, StuckBy, 0f);
        public float Speed => By(FoodKind.Dewbead, SpeedBy, 1f);
        /// <summary>The largest thing that fits, as a share of your radius.</summary>
        public float Jaw => By(FoodKind.Ribcurl, JawBy, Growth.Fits);
        /// <summary>Hits that do nothing, per dive.</summary>
        public int Shields => Of(FoodKind.Thornbud) + 1;
        /// <summary>How fast the belly's dangers run.</summary>
        public float Slow => By(FoodKind.Glowgrub, SlowBy, 1f);
        public bool Calm => Of(FoodKind.Glowgrub) >= 0;
        public float Hunger => By(FoodKind.OldTooth, HungerBy, 1f);
        /// <summary>Times the normal time a hunter stays limp.</summary>
        public float Limp => By(FoodKind.Tidebell, LimpBy, 1f);
        /// <summary>How far a hit spreads, in your own radii. 0 is not at all.</summary>
        public float Blast => By(FoodKind.Sneezel, BlastBy, 0f);
        /// <summary>How fast hunters make up their minds.</summary>
        public float Hush => By(FoodKind.Hushmoth, HushBy, 1f);
        public bool CanSwallow(float radius, float size) => size <= radius * Jaw;
    }
}
