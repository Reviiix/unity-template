using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Core;
using UnityTemplate.Economy;
using UnityTemplate.Localisation;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>One free-credits row in the Store: says how much it pays and how often, and its button reads CLAIM or counts down to the next claim.</summary>
    public class FreeCreditsOffer : MonoBehaviour
    {
        [SerializeField] private FreeCreditsKind kind;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimLabel;
        private readonly StringBuilder textBuilder = new();
        private readonly WaitForSecondsRealtime oneSecond = new(1);
        private FreeCreditsService freeCredits;
        private LocalisationService localisation;

        /// <summary>Wires the claim button.</summary>
        private void Awake()
        {
            claimButton.onClick.AddListener(Claim);
        }

        /// <summary>Writes the description and keeps the button up to date once a second while the row exists.</summary>
        private void OnEnable()
        {
            freeCredits = ServiceLocator.Get<FreeCreditsService>();
            localisation = ServiceLocator.Get<LocalisationService>();
            localisation.Changed += ShowDescription;
            ShowDescription();
            StartCoroutine(RefreshEverySecond());
        }

        /// <summary>Stops following language changes while the row is hidden.</summary>
        private void OnDisable()
        {
            if (localisation != null)
            {
                localisation.Changed -= ShowDescription;
            }
        }

        /// <summary>Refreshes the button now and then once a second.</summary>
        private IEnumerator RefreshEverySecond()
        {
            while (true)
            {
                Refresh();
                yield return oneSecond;
            }
        }

        /// <summary>Writes "+250 credits once a day" or "+50 credits every 4 hours" in the selected language.</summary>
        private void ShowDescription()
        {
            if (kind == FreeCreditsKind.Daily)
            {
                description.SetText(localisation.Get(TextKeys.DailyCreditsDescription, freeCredits.DailyCredits));
                return;
            }
            var hours = freeCredits.HourlyInterval.TotalHours;
            var isOneHour = Math.Abs(hours - 1) < 0.01;
            description.SetText(isOneHour ? localisation.Get(TextKeys.HourlyCreditsEveryHour, freeCredits.HourlyCredits) : localisation.Get(TextKeys.HourlyCreditsEveryHours, freeCredits.HourlyCredits, Math.Round(hours, 1)));
        }

        /// <summary>Enables the button with CLAIM when the credits are claimable, otherwise disables it and shows the time left as h:mm:ss.</summary>
        private void Refresh()
        {
            var wait = TimeUntilClaim(DateTime.Now);
            var isClaimable = wait <= TimeSpan.Zero;
            claimButton.interactable = isClaimable;
            if (isClaimable)
            {
                claimLabel.SetText(localisation.Get(TextKeys.Claim));
                return;
            }
            textBuilder.Clear().Append((int)wait.TotalHours).Append(':');
            AppendTwoDigits(wait.Minutes);
            textBuilder.Append(':');
            AppendTwoDigits(wait.Seconds);
            claimLabel.SetText(textBuilder);
        }

        /// <summary>Claims the credits, flies coins from the button to the balance and refreshes the button.</summary>
        private void Claim()
        {
            var now = DateTime.Now;
            var isPaid = kind == FreeCreditsKind.Daily ? freeCredits.ClaimDaily(now) : freeCredits.ClaimHourly(now);
            if (isPaid)
            {
                var amount = kind == FreeCreditsKind.Daily ? freeCredits.DailyCredits : freeCredits.HourlyCredits;
                ServiceLocator.Get<UserInterfaceManager>().PlayRewardEffect(Currency.Credits, amount, (RectTransform)claimButton.transform);
            }
            Refresh();
        }

        /// <summary>Returns the wait before this row's credits can be claimed.</summary>
        private TimeSpan TimeUntilClaim(DateTime now)
        {
            return kind == FreeCreditsKind.Daily ? freeCredits.TimeUntilDaily(now) : freeCredits.TimeUntilHourly(now);
        }

        /// <summary>Appends a number below 100 with a leading zero.</summary>
        private void AppendTwoDigits(int value)
        {
            if (value < 10)
            {
                textBuilder.Append('0');
            }
            textBuilder.Append(value);
        }
    }

    /// <summary>Which free credits a Store row offers; stored as numbers in the Store prefab, so add new kinds at the end.</summary>
    public enum FreeCreditsKind
    {
        Daily,
        Hourly,
    }
}
