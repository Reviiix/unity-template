using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Accessibility;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Engagement;
using UnityTemplate.Localisation;

namespace UnityTemplate.UserInterface.ConditionalMenus
{
    /// <summary>The daily bonus popup: shows the streak bonus, spins the prize wheel and pays both out in premium credits on CLAIM.</summary>
    public class DailyLogInPopUp : PopUpWindow
    {
        private const float RollUpSeconds = 101 / 30f;
        [SerializeField] private SpinningWheel bonusWheel;
        [SerializeField] private Button proceedButton;
        [SerializeField] private TMP_Text buttonText;
        [SerializeField] private TMP_Text consecutiveOpensDisplay;
        [SerializeField] private TMP_Text wheelWinDisplay;
        private EngagementService engagement;
        private CreditsService credits;
        private LocalisationService localisation;
        private Tween rollUp;
        private int wheelWinnings;
        private bool hasSpun;

        /// <summary>Resolves services, wires the wheel and button and shows today's streak bonus.</summary>
        protected override void Awake()
        {
            base.Awake();
            engagement = ServiceLocator.Get<EngagementService>();
            credits = ServiceLocator.Get<CreditsService>();
            bonusWheel.SpinEnded += OnWheelSpinEnded;
            proceedButton.onClick.AddListener(OnProceedPressed);
            localisation = ServiceLocator.Get<LocalisationService>();
            buttonText.text = localisation.Get(TextKeys.SpinWheel);
            consecutiveOpensDisplay.SetText(localisation.Get(TextKeys.ConsecutiveBonus, engagement.GetDailyBonusCredits(DateTime.Now)));
            wheelWinDisplay.SetText(localisation.Get(TextKeys.WheelWin, 0));
        }

        /// <summary>Stops the roll-up before the popup is destroyed.</summary>
        protected override void OnDestroy()
        {
            rollUp?.Kill();
            base.OnDestroy();
        }

        /// <summary>The X button claims the streak bonus without spinning and slides the popup away.</summary>
        protected override void OnCloseButtonPressed()
        {
            Claim();
            CloseWithSlide();
        }

        /// <summary>Spins the wheel on the first press and claims on the second.</summary>
        private void OnProceedPressed()
        {
            if (hasSpun) ClaimAndClose();
            else StartSpin();
        }

        /// <summary>Hides X, decides the result (reusing one saved before a relaunch) and spins to it.</summary>
        private void StartSpin()
        {
            hasSpun = true;
            closeButton.gameObject.SetActive(false);
            proceedButton.interactable = false;
            buttonText.text = localisation.Get(TextKeys.Claim);

            var segment = engagement.PendingWheelSegment;
            if (segment == EngagementService.NoPendingWheelSegment)
            {
                segment = bonusWheel.PickRandomSegment();
                engagement.SetPendingWheelSegment(segment);
            }
            bonusWheel.SpinTo(segment);
        }

        /// <summary>Rolls up the wheel win (and has a screen reader say it), then allows claiming.</summary>
        private void OnWheelSpinEnded(int segmentValue)
        {
            wheelWinnings = segmentValue;
            ServiceLocator.Get<ScreenReaderService>().Announce(localisation.Get(TextKeys.WheelWinSpoken, segmentValue));
            RollUpWheelWin(0, segmentValue, () => proceedButton.interactable = true);
        }

        /// <summary>Claims, rolls the win back down and hides the popup.</summary>
        private void ClaimAndClose()
        {
            SetContentInteractable(false);
            var payout = Claim();
            RollUpWheelWin(payout, 0, CloseImmediately);
        }

        /// <summary>Pays the streak bonus plus the wheel win once per day, flying stars from the wheel win, and returns the payout.</summary>
        private int Claim()
        {
            var today = DateTime.Now;
            var payout = engagement.GetDailyBonusCredits(today) + wheelWinnings;
            if (engagement.ClaimDailyBonus(today))
            {
                credits.Add(Currency.PremiumCredits, payout);
                ServiceLocator.Get<UserInterfaceManager>().PlayRewardEffect(Currency.PremiumCredits, payout, (RectTransform)wheelWinDisplay.transform);
            }
            return payout;
        }

        /// <summary>Counts the WHEEL WIN text from one value to another over the roll-up time (at once with reduced motion).</summary>
        private void RollUpWheelWin(int from, int to, Action onComplete)
        {
            rollUp?.Kill();
            float shown = from;
            rollUp = DOTween.To(() => shown, value =>
                {
                    shown = value;
                    wheelWinDisplay.SetText(localisation.Get(TextKeys.WheelWin, Mathf.RoundToInt(shown)));
                }, to, ServiceLocator.Get<AccessibilityService>().MotionSeconds(RollUpSeconds))
                .SetEase(Ease.Linear)
                .SetLink(gameObject)
                .OnComplete(() => onComplete());
        }
    }
}
