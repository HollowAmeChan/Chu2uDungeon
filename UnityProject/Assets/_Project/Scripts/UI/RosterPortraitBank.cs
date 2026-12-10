using System;
using UnityEngine;
using UnityEngine.EventSystems;
using Chu2uDungeon.Battle;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// Click-and-drag surface forwarding horizontal pointer drags to RosterStudioPreviewController.
    /// </summary>
    public class RosterPreviewDragSurface : MonoBehaviour, IBeginDragHandler, IDragHandler
    {
        public event Action<float> OnDragDeltaX;

        public void OnBeginDrag(PointerEventData eventData) { }

        public void OnDrag(PointerEventData eventData)
        {
            OnDragDeltaX?.Invoke(eventData.delta.x);
        }
    }

    [Serializable]
    public struct VariantPortraitEntry
    {
        public FanMorphVariant Variant;
        public Sprite Full;
        public Sprite Breakout;
        public Sprite Small;
    }

    /// <summary>
    /// Shared portrait resolver across PartyMenuController, BattleHudController, and DungeonExplorationHud,
    /// supporting all 20 FanMorphVariants with clean fallback to FanMascotSpecies.
    /// </summary>
    [Serializable]
    public class RosterPortraitBank
    {
        public VariantPortraitEntry[] entries;

        public Sprite ResolveFull(FanMorphVariant variant, FanMascotSpecies fallbackSpecies)
        {
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].Variant == variant && entries[i].Full != null)
                        return entries[i].Full;
                }
            }
            return ResolveBySpecies(fallbackSpecies, wantSmall: false, wantBreakout: false);
        }

        public Sprite ResolveBreakout(FanMorphVariant variant, FanMascotSpecies fallbackSpecies)
        {
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].Variant == variant)
                    {
                        if (entries[i].Breakout != null) return entries[i].Breakout;
                        if (entries[i].Full != null) return entries[i].Full;
                    }
                }
            }
            return ResolveBySpecies(fallbackSpecies, wantSmall: false, wantBreakout: true);
        }

        public Sprite ResolveSmall(FanMorphVariant variant, FanMascotSpecies fallbackSpecies)
        {
            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].Variant == variant)
                    {
                        if (entries[i].Small != null) return entries[i].Small;
                        if (entries[i].Full != null) return entries[i].Full;
                    }
                }
            }
            return ResolveBySpecies(fallbackSpecies, wantSmall: true, wantBreakout: false);
        }

        private Sprite ResolveBySpecies(FanMascotSpecies species, bool wantSmall, bool wantBreakout)
        {
            FanMorphVariant mapped = species switch
            {
                FanMascotSpecies.Chu2u              => FanMorphVariant.StreamerChu2u,
                FanMascotSpecies.KomatsuMidori      => FanMorphVariant.StreamerKomatsuMidori,
                FanMascotSpecies.Sumire             => FanMorphVariant.StreamerSumire,
                FanMascotSpecies.CosmicCatGreen     => FanMorphVariant.CosmicCatGreen,
                FanMascotSpecies.CosmicCatBlue      => FanMorphVariant.CosmicCatBlue,
                FanMascotSpecies.CosmicCatPurple    => FanMorphVariant.CosmicCatPurple,
                FanMascotSpecies.CosmicCatRed       => FanMorphVariant.CosmicCatRed,
                FanMascotSpecies.CosmicCatYellow    => FanMorphVariant.CosmicCatYellow,
                FanMascotSpecies.CosmicCatGhostWave => FanMorphVariant.CosmicCatGhostWave,
                FanMascotSpecies.ChlorophyllChicken => FanMorphVariant.ChlorophyllStandard,
                FanMascotSpecies.PinkAxolotl        => FanMorphVariant.PinkAxolotlAdultSakura,
                _                                   => FanMorphVariant.CosmicCatGreen
            };

            if (entries != null)
            {
                for (int i = 0; i < entries.Length; i++)
                {
                    if (entries[i].Variant != mapped) continue;
                    if (wantSmall && entries[i].Small != null) return entries[i].Small;
                    if (wantBreakout && entries[i].Breakout != null) return entries[i].Breakout;
                    if (entries[i].Full != null) return entries[i].Full;
                }
            }
            return null;
        }
    }
}
