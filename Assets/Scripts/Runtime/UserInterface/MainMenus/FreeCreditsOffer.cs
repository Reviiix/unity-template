using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplate.Core;
using UnityTemplate.Economy;

namespace UnityTemplate.UserInterface.MainMenus
{
    /// <summary>One free-credits row in the Store: says how much it pays and how often, and its button reads CLAIM or counts down to the next claim.</summary>
    public class FreeCreditsOffer : MonoBehaviour
    {
        private const string ClaimText = "CLAIM";
        [SerializeField] private FreeCreditsKind kind;
        [SerializeField] private TMP_Text description;
        [SerializeField] private Button claimButton;
        [SerializeField] private TMP_Text claimLabel;
        private readonly StringBuilder textBuilder = new();
        private readonly WaitForSecondsRealtime oneSecond = new(1);
        private FreeCreditsService freeCredits;

        /// <summary>Wires the claim button.</summary>
        private void Awake()
        {
            claimButton.onClick.AddListener(Claim);
        }

        /// <summary>Writes the description and keeps the button up to date once a second while the row exists.</summary>
        private void OnEnable()
        {
            freeCredits = ServiceLocator.Get<FreeCreditsService>();
            ShowDescription();
            StartCoroutine(RefreshEverySecond());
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

        /// <summary>Writes "+250 credits once a day" or "+50 credits every 4 hours".</summary>
        private void ShowDescription()
        {
            textBuilder.Clear().Append('+');
            if (kind == FreeCreditsKind.Daily)
            {
                textBuilder.Append(freeCredits.DailyCredits).Append(" credits once a day");
            }
            else
            {
                var hours = freeCredits.HourlyInterval.TotalHours;
                textBuilder.Append(freeCredits.HourlyCredits).Append(" credits every ");
                if (Math.Abs(hours - 1) < 0.01)
                {
                    textBuilder.Append("hour");
                }
                else
                {
                    textBuilder.Append(Math.Round(hours, 1)).Append(" hours");
                }
            }
            description.SetText(textBuilder);
        }

        /// <summary>Enables the button with CLAIM when the credits are claimable, otherwise disables it and shows the time left as h:mm:ss.</summary>
        private void Refresh()
        {
            var wait = TimeUntilClaim(DateTime.Now);
            var isClaimable = wait <= TimeSpan.Zero;
            claimButton.interactable = isClaimable;
            if (isClaimable)
            {
                claimLabel.SetText(ClaimText);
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
