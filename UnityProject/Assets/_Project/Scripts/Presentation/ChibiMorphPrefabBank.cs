using System;
using UnityEngine;
using Chu2uDungeon.Battle;

namespace Chu2uDungeon.Presentation
{
    /// <summary>
    /// Shared single-source mapping from FanMorphVariant / FanMascotSpecies to runtime 3D prefabs
    /// reused across Dungeon Exploration Lead Swap, 3D Battle Stage, and the Roster 3D Studio Preview.
    /// </summary>
    [Serializable]
    public class ChibiMorphPrefabBank
    {
        [Header("Unique Streamers")]
        public GameObject chu2u;
        public GameObject komatsuMidori;
        public GameObject sumire;

        [Header("Cosmic Cat Variants")]
        public GameObject cosmicCatGreen;
        public GameObject cosmicCatBlue;
        public GameObject cosmicCatPurple;
        public GameObject cosmicCatRed;
        public GameObject cosmicCatYellow;
        public GameObject cosmicCatGhostWave;

        [Header("Chlorophyll Variants")]
        public GameObject chlorophyllStandard;
        public GameObject chlorophyllEmoDark;
        public GameObject chlorophyllGoldenSprout;
        public GameObject chlorophyllMossBoss;

        [Header("Pink Axolotl Variants")]
        public GameObject pinkAxolotlHatchEggSakura;
        public GameObject pinkAxolotlBabySakura;
        public GameObject pinkAxolotlBabyLavender;
        public GameObject pinkAxolotlAdultSakura;
        public GameObject pinkAxolotlAdultLavender;
        public GameObject pinkAxolotlAdultInkNight;
        public GameObject pinkAxolotlAdultCherryBoss;

        public GameObject ResolvePrefab(FanMorphVariant variant, FanMascotSpecies fallbackSpecies = FanMascotSpecies.Chu2u)
        {
            GameObject exact = variant switch
            {
                FanMorphVariant.StreamerChu2u              => chu2u,
                FanMorphVariant.StreamerKomatsuMidori      => komatsuMidori,
                FanMorphVariant.StreamerSumire             => sumire,
                FanMorphVariant.CosmicCatGreen             => cosmicCatGreen,
                FanMorphVariant.CosmicCatBlue              => cosmicCatBlue,
                FanMorphVariant.CosmicCatPurple            => cosmicCatPurple,
                FanMorphVariant.CosmicCatRed               => cosmicCatRed,
                FanMorphVariant.CosmicCatYellow            => cosmicCatYellow,
                FanMorphVariant.CosmicCatGhostWave         => cosmicCatGhostWave,
                FanMorphVariant.ChlorophyllStandard        => chlorophyllStandard,
                FanMorphVariant.ChlorophyllEmoDark         => chlorophyllEmoDark,
                FanMorphVariant.ChlorophyllGoldenSprout    => chlorophyllGoldenSprout,
                FanMorphVariant.ChlorophyllMossBoss        => chlorophyllMossBoss,
                FanMorphVariant.PinkAxolotlHatchEggSakura  => pinkAxolotlHatchEggSakura,
                FanMorphVariant.PinkAxolotlBabySakura      => pinkAxolotlBabySakura,
                FanMorphVariant.PinkAxolotlBabyLavender    => pinkAxolotlBabyLavender,
                FanMorphVariant.PinkAxolotlAdultSakura     => pinkAxolotlAdultSakura,
                FanMorphVariant.PinkAxolotlAdultLavender   => pinkAxolotlAdultLavender,
                FanMorphVariant.PinkAxolotlAdultInkNight   => pinkAxolotlAdultInkNight,
                FanMorphVariant.PinkAxolotlAdultCherryBoss => pinkAxolotlAdultCherryBoss,
                _                                          => null
            };
            if (exact != null) return exact;

            return fallbackSpecies switch
            {
                FanMascotSpecies.Chu2u              => chu2u,
                FanMascotSpecies.KomatsuMidori      => komatsuMidori != null ? komatsuMidori : chu2u,
                FanMascotSpecies.Sumire             => sumire != null ? sumire : chu2u,
                FanMascotSpecies.CosmicCatGreen     => cosmicCatGreen,
                FanMascotSpecies.CosmicCatBlue      => cosmicCatBlue,
                FanMascotSpecies.CosmicCatPurple    => cosmicCatPurple,
                FanMascotSpecies.CosmicCatRed       => cosmicCatRed,
                FanMascotSpecies.CosmicCatYellow    => cosmicCatYellow,
                FanMascotSpecies.CosmicCatGhostWave => cosmicCatGhostWave != null ? cosmicCatGhostWave : cosmicCatPurple,
                FanMascotSpecies.ChlorophyllChicken => chlorophyllStandard != null ? chlorophyllStandard : cosmicCatGreen,
                FanMascotSpecies.PinkAxolotl        => pinkAxolotlAdultSakura != null ? pinkAxolotlAdultSakura : cosmicCatRed,
                _                                   => cosmicCatGreen
            };
        }
    }
}
