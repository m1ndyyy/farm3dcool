using System;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Compressed game clock: one game hour lasts SecondsPerHour real seconds.
    /// Hour is fractional so lighting and the HUD move continuously; system
    /// events still fire on exact hour/day boundaries.
    /// </summary>
    public sealed class GameClock
    {
        private static readonly string[] MonthNames =
        {
            "января", "февраля", "марта", "апреля", "мая", "июня",
            "июля", "августа", "сентября", "октября", "ноября", "декабря"
        };

        private static readonly string[] MonthTitles =
        {
            "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь",
            "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь"
        };

        public int Year { get; private set; }
        public int Month { get; private set; }
        public int Day { get; private set; }

        /// <summary>Continuous hour of day in the 0..24 range.</summary>
        public float Hour { get; private set; }

        public float HourFraction => Hour - Mathf.Floor(Hour);
        public int DaysPerMonth { get; }
        public float SecondsPerHour { get; }
        public float TimeScale { get; set; } = 1f;

        /// <summary>Set by the weather system; 1 = clear, lower = slower growth.</summary>
        public float WeatherGrowthMultiplier { get; set; } = 1f;

        public event Action OnHour;
        public event Action OnDay;
        public event Action OnMonth;
        public event Action OnYear;

        public GameClock(GameConfig config)
        {
            Year = config.StartYear;
            Month = config.StartMonth;
            Day = config.StartDay;
            Hour = config.StartHour;
            DaysPerMonth = config.DaysPerMonth;
            SecondsPerHour = config.SecondsPerHour;
        }

        public string MonthName => MonthNames[Mathf.Clamp(Month - 1, 0, 11)];

        public static string MonthNameFor(int month)
        {
            return MonthNames[Mathf.Clamp(month - 1, 0, 11)];
        }

        public static string MonthTitleFor(int month)
        {
            return MonthTitles[Mathf.Clamp(month - 1, 0, 11)];
        }

        public string ClockText
        {
            get
            {
                int hours = Mathf.FloorToInt(Hour);
                int minutes = Mathf.FloorToInt((Hour - hours) * 60f);
                return hours.ToString("00") + ":" + minutes.ToString("00");
            }
        }

        public ClockSaveData Capture()
        {
            return new ClockSaveData
            {
                Year = Year,
                Month = Month,
                Day = Day,
                Hour = Hour,
                TimeScale = TimeScale
            };
        }

        /// <summary>Restores the clock without firing day/hour events.</summary>
        public void Restore(ClockSaveData data)
        {
            if (data == null)
            {
                return;
            }

            Year = Mathf.Max(1, data.Year);
            Month = Mathf.Clamp(data.Month, 1, 12);
            Day = Mathf.Clamp(data.Day, 1, DaysPerMonth);
            Hour = Mathf.Clamp(data.Hour, 0f, 23.9999f);
            TimeScale = Mathf.Clamp(data.TimeScale > 0f ? data.TimeScale : 1f, 1f, 20f);
        }

        public string SeasonName
        {
            get
            {
                if (Month == 12 || Month <= 2)
                {
                    return "Зима";
                }

                if (Month <= 5)
                {
                    return "Весна";
                }

                return Month <= 8 ? "Лето" : "Осень";
            }
        }

        /// <summary>
        /// Growth speed multiplier by season. Winter stops crop growth.
        /// </summary>
        public float GrowthFactor
        {
            get
            {
                float season;
                if (Month == 12 || Month <= 2)
                {
                    season = 0f;
                }
                else if (Month <= 5)
                {
                    season = 1.2f;
                }
                else if (Month <= 8)
                {
                    season = 1.4f;
                }
                else
                {
                    season = 0.7f;
                }

                return season * Mathf.Clamp(WeatherGrowthMultiplier, 0f, 1.5f);
            }
        }

        public string TimeOfDayName
        {
            get
            {
                if (Hour < 5f)
                {
                    return "Ночь";
                }

                if (Hour < 8f)
                {
                    return "Рассвет";
                }

                if (Hour < 18f)
                {
                    return "День";
                }

                return Hour < 21f ? "Закат" : "Ночь";
            }
        }

        public string DateText =>
            $"Год {Year} · {Day:00} {MonthName} · {ClockText}";

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            float hours = deltaTime
                          * Mathf.Max(0f, TimeScale)
                          / Mathf.Max(0.5f, SecondsPerHour);
            AdvanceContinuous(hours);
        }

        /// <summary>
        /// Fast-forwards by a fractional amount of game time. Every crossed
        /// whole hour fires OnHour exactly once, so crop growth and autosave
        /// hooks keep their original cadence while lighting stays smooth.
        /// </summary>
        public void AdvanceHours(int hours)
        {
            AdvanceContinuous(hours);
        }

        public void AdvanceContinuous(float hours)
        {
            float remaining = hours;
            if (remaining <= 0.000001f)
            {
                return;
            }

            int guard = 0;
            while (remaining > 0.000001f && guard++ < 100000)
            {
                float nextHour = Mathf.Floor(Hour) + 1f;
                float toNextHour = nextHour - Hour;
                if (remaining < toNextHour)
                {
                    Hour += remaining;
                    remaining = 0f;
                    break;
                }

                Hour = nextHour;
                remaining -= toNextHour;

                if (Hour >= 24f)
                {
                    Hour -= 24f;
                    AdvanceDate();
                }

                OnHour?.Invoke();
            }
        }

        /// <summary>Sets the time of day without firing hourly events.</summary>
        public void SetHour(float hour)
        {
            Hour = Mathf.Repeat(hour, 24f);
        }

        /// <summary>Switches to a season month while keeping the time of day.</summary>
        public void SetMonth(int month)
        {
            Month = Mathf.Clamp(month, 1, 12);
            Day = Mathf.Clamp(Day, 1, DaysPerMonth);
        }

        public void SetDate(int year, int month, int day, float hour)
        {
            Year = Mathf.Max(1, year);
            Month = Mathf.Clamp(month, 1, 12);
            Day = Mathf.Clamp(day, 1, DaysPerMonth);
            Hour = Mathf.Repeat(hour, 24f);
        }

        private void AdvanceDate()
        {
            Day++;

            if (Day > DaysPerMonth)
            {
                Day = 1;
                Month++;

                if (Month > 12)
                {
                    Month = 1;
                    Year++;
                    OnYear?.Invoke();
                }

                OnMonth?.Invoke();
            }

            OnDay?.Invoke();
        }
    }
}
