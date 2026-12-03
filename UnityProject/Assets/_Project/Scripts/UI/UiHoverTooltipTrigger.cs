using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Chu2uDungeon.UI
{
    /// <summary>
    /// Lightweight hover tooltip trigger for pure icon-only cartography buttons (Etrian Odyssey / Refrain style).
    /// Reports a concise status hint on pointer enter and clears it on pointer exit or disable.
    /// </summary>
    public class UiHoverTooltipTrigger : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private string tooltipText;

        public string TooltipText
        {
            get => tooltipText;
            set => tooltipText = value;
        }

        public event Action<string> OnHoverTooltip;

        public void Configure(string text)
        {
            tooltipText = text;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            OnHoverTooltip?.Invoke(tooltipText);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            OnHoverTooltip?.Invoke(null);
        }

        private void OnDisable()
        {
            OnHoverTooltip?.Invoke(null);
        }
    }
}
