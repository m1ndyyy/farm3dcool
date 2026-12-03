using System;
using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Compressed game clock: one game hour lasts SecondsPerHour real seconds.
    /// Systems subscribe to OnHour to grow crops and refresh UI.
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

        private float _accumulator;

        public int Year { get; private set; }
        public int Month { get; private set; }
        public int Day { get; private set; }
        public float Hour { get; private set; }
        public int DaysPerMonth { get; }
        public float SecondsPerHour { get; }
        public float TimeScale { get; set; } = 1f;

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
            Hour = Mathf.Clamp(data.Hour, 0f, 23.999f);
            TimeScale = Mathf.Clamp(data.TimeScale > 0f ? data.TimeScale : 1f, 1f, 20f);
            _accumulator = 0f;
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
                if (Month == 12 || Month <= 2)
                {
                    return 0f;
                }

                if (Month <= 5)
                {
                    return 1.2f;
                }

                return Month <= 8 ? 1.4f : 0.7f;
            }
        }

        public string DateText =>
            $"Год {Year} · {Day:00} {MonthName} · {Mathf.FloorToInt(Hour):00}:00";

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            _accumulator += deltaTime * Mathf.Max(0f, TimeScale) / Mathf.Max(0.5f, SecondsPerHour);

            while (_accumulator >= 1f)
            {
                _accumulator -= 1f;
                AdvanceOneHour();
            }
        }

        public void AdvanceHours(int hours)
        {
            for (int i = 0; i < hours; i++)
            {
                AdvanceOneHour();
            }
        }

        private void AdvanceOneHour()
        {
            Hour += 1f;

            if (Hour >= 24f)
            {
                Hour -= 24f;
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

            OnHour?.Invoke();
        }
    }
}
