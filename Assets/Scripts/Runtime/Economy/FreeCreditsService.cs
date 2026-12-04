using System;
using UnityTemplate.Core;

namespace UnityTemplate.Economy
{
    /// <summary>The Store's free credits: a daily amount once per calendar day and a smaller amount every few hours; moving the clock back never makes either claimable early.</summary>
    public class FreeCreditsService : ISaveable
    {
        private const int NeverClaimedDay = -1;
        private readonly SaveService saveService;
        private readonly CreditsService credits;
        private int lastDailyClaimDay = NeverClaimedDay;
        private DateTime lastHourlyClaim;

        public int DailyCredits { get; }
        public int HourlyCredits { get; }
        public TimeSpan HourlyInterval { get; }

        /// <summary>Creates the service with the designer-set amounts and interval from GameInitialiser.</summary>
        public FreeCreditsService(SaveService saveService, CreditsService credits, int dailyCredits, int hourlyCredits, TimeSpan hourlyInterval)
        {
            this.saveService = saveService;
            this.credits = credits;
            DailyCredits = dailyCredits;
            HourlyCredits = hourlyCredits;
            HourlyInterval = hourlyInterval;
        }

        /// <summary>Returns how long until the daily credits can be claimed, or zero when they can be now.</summary>
        public TimeSpan TimeUntilDaily(DateTime now)
        {
            return ToDayNumber(now) > lastDailyClaimDay ? TimeSpan.Zero : now.Date.AddDays(1) - now;
        }

        /// <summary>Returns how long until the hourly credits can be claimed, or zero when they can be now; never more than one interval, even if the clock was moved back.</summary>
        public TimeSpan TimeUntilHourly(DateTime now)
        {
            if (lastHourlyClaim == default)
            {
                return TimeSpan.Zero;
            }
            var remaining = lastHourlyClaim + HourlyInterval - now;
            if (remaining <= TimeSpan.Zero)
            {
                return TimeSpan.Zero;
            }
            return remaining > HourlyInterval ? HourlyInterval : remaining;
        }

        /// <summary>Pays the daily credits if they are claimable and returns whether it did.</summary>
        public bool ClaimDaily(DateTime now)
        {
            if (TimeUntilDaily(now) > TimeSpan.Zero)
            {
                return false;
            }
            lastDailyClaimDay = ToDayNumber(now);
            credits.Add(Currency.Credits, DailyCredits);
            return true;
        }

        /// <summary>Pays the hourly credits if they are claimable and returns whether it did; the next interval starts now, or from the remaining wait if the clock was moved back.</summary>
        public bool ClaimHourly(DateTime now)
        {
            if (TimeUntilHourly(now) > TimeSpan.Zero)
            {
                return false;
            }
            lastHourlyClaim = now;
            credits.Add(Currency.Credits, HourlyCredits);
            return true;
        }

        /// <summary>Restores both claim times from the save file.</summary>
        public void Load(SaveData data)
        {
            lastDailyClaimDay = data.lastDailyCreditsDay;
            lastHourlyClaim = data.lastHourlyCreditsTicks > 0 ? new DateTime(data.lastHourlyCreditsTicks) : default;
        }

        /// <summary>Writes both claim times to the save file.</summary>
        public void Save(SaveData data)
        {
            data.lastDailyCreditsDay = lastDailyClaimDay;
            data.lastHourlyCreditsTicks = lastHourlyClaim.Ticks;
        }

        /// <summary>Converts a date to a whole day number for comparing calendar days.</summary>
        private static int ToDayNumber(DateTime date)
        {
            return (int)(date.Date.Ticks / TimeSpan.TicksPerDay);
        }
    }
}
