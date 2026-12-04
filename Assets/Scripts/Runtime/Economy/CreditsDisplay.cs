using System;
using System.Collections.Generic;
using System.Text;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityTemplate.Accessibility;
using UnityTemplate.Core;

namespace UnityTemplate.Economy
{
    /// <summary>Shows both currency balances and rolls the number up whenever a balance changes, or jumps to it when motion is off.</summary>
    public class CreditsDisplay : MonoBehaviour
    {
        public const float RollUpSeconds = 101 / 30f;
        private const float BounceSeconds = 0.2f;
        [SerializeField] private CreditDisplay credits;
        [SerializeField] private CreditDisplay premiumCredits;
        private CreditsService creditsService;
        private AccessibilityService accessibility;

        private SaveService saveService;
        private Canvas rootCanvas;

        /// <summary>True while this display is drawn, i.e. its menu is the one showing.</summary>
        public bool IsShown
        {
            get
            {
                if (rootCanvas == null)
                {
                    rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
                }
                return isActiveAndEnabled && rootCanvas.isActiveAndEnabled;
            }
        }

        /// <summary>Returns the chip that shows a currency, where reward coins fly to.</summary>
        public RectTransform ChipFor(Currency currency)
        {
            return (currency == Currency.Credits ? credits : premiumCredits).Chip;
        }

        /// <summary>Gives a chip a short bounce, as a coin lands in it.</summary>
        public void Bounce(Currency currency)
        {
            (currency == Currency.Credits ? credits : premiumCredits).Bounce(gameObject);
        }

        /// <summary>Shows the current balances and follows changes and resets.</summary>
        private void OnEnable()
        {
            creditsService = ServiceLocator.Get<CreditsService>();
            saveService = ServiceLocator.Get<SaveService>();
            accessibility = ServiceLocator.Get<AccessibilityService>();
            creditsService.BalanceChanged += OnBalanceChanged;
            saveService.DataLoaded += ShowCurrentBalances;
            ShowCurrentBalances();
        }

        /// <summary>Stops the roll-ups and following changes.</summary>
        private void OnDisable()
        {
            credits.StopAnimation();
            premiumCredits.StopAnimation();
            creditsService.BalanceChanged -= OnBalanceChanged;
            saveService.DataLoaded -= ShowCurrentBalances;
        }

        /// <summary>Shows both balances without animating.</summary>
        private void ShowCurrentBalances()
        {
            credits.Show(creditsService.GetBalance(Currency.Credits));
            premiumCredits.Show(creditsService.GetBalance(Currency.PremiumCredits));
        }

        /// <summary>Rolls the changed balance's read-out up to its new value, or shows it at once when motion is off.</summary>
        private void OnBalanceChanged(Currency currency, ValueChange change)
        {
            var display = currency == Currency.Credits ? credits : premiumCredits;
            if (accessibility.IsMotionOff) display.Show(change.NewValue);
            else display.Animate(change, gameObject);
        }

        /// <summary>One balance read-out; changes that arrive mid-animation are queued and played afterwards.</summary>
        [Serializable]
        private class CreditDisplay
        {
            [SerializeField] private TMP_Text creditsDisplay;
            [SerializeField] private string prefix = "";
            [SerializeField] private string suffix = "";
            private readonly Queue<ValueChange> queuedChanges = new();
            private readonly StringBuilder textBuilder = new();
            private Tween rollUp;
            private Tween bounce;

            public RectTransform Chip => (RectTransform)creditsDisplay.transform.parent;

            /// <summary>Shows a value immediately, cancelling any roll-up and queued changes.</summary>
            public void Show(long value)
            {
                StopAnimation();
                queuedChanges.Clear();
                SetText(value);
            }

            /// <summary>Rolls the number from the old to the new value, or queues the change while a roll-up is running.</summary>
            public void Animate(ValueChange change, GameObject owner)
            {
                if (rollUp != null && rollUp.IsActive())
                {
                    queuedChanges.Enqueue(change);
                    return;
                }

                double shown = change.OldValue;
                rollUp = DOTween.To(() => shown, value =>
                    {
                        shown = value;
                        SetText((long)Math.Round(shown));
                    }, change.NewValue, RollUpSeconds)
                    .SetEase(Ease.Linear)
                    .SetLink(owner)
                    .OnComplete(() =>
                    {
                        SetText(change.NewValue);
                        rollUp = null;
                        if (queuedChanges.Count > 0) Animate(queuedChanges.Dequeue(), owner);
                    });
            }

            /// <summary>Scales the chip up a little and back, restarting if it is already bouncing.</summary>
            public void Bounce(GameObject owner)
            {
                bounce?.Kill();
                var chip = Chip;
                chip.localScale = Vector3.one;
                bounce = DOTween.To(() => 1.18f, scale => chip.localScale = Vector3.one * scale, 1f, BounceSeconds).SetEase(Ease.OutBack).SetLink(owner);
            }

            /// <summary>Stops the current roll-up.</summary>
            public void StopAnimation()
            {
                rollUp?.Kill();
                rollUp = null;
            }

            /// <summary>Writes prefix, value and suffix without allocating a string.</summary>
            private void SetText(long value)
            {
                textBuilder.Clear().Append(prefix).Append(value).Append(suffix);
                creditsDisplay.SetText(textBuilder);
            }
        }
    }
}
