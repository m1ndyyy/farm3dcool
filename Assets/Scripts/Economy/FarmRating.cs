using System;
using System.Collections.Generic;
using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// One row of the farm rating: a bot that earns money over the in-game
    /// days or the player competing with them.
    /// </summary>
    public sealed class FarmRatingEntry
    {
        public string Name;
        public int Balance;
        public int DailyIncomeRubles;
        public bool IsPlayer;
        public int Rank;
    }

    /// <summary>
    /// Competes bots that steadily earn money during the in-game days. The
    /// player takes part in the same ranking by balance, so the leaderboard
    /// always answers who is currently first.
    /// </summary>
    public sealed class FarmRating : MonoBehaviour
    {
        public const int BotCount = 5;

        public event Action OnStandingsChanged;

        private readonly List<Bot> _bots = new List<Bot>(BotCount);
        private GameClock _clock;
        private Wallet _wallet;
        private float _accumulatedDayIncome;

        public sealed class Bot
        {
            public string Name;
            public int Balance;
            public int DailyIncomeRubles;
            public float Accumulated;
        }

        public List<Bot> Bots => _bots;

        public FarmRating()
        {
            string[] names = { "Кузнецов", "Соколов", "Мельников", "Волков", "Петров" };
            for (int i = 0; i < BotCount; i++)
            {
                _bots.Add(new Bot
                {
                    Name = names[i],
                    // Spread around an average balance of ~40k rubles so the
                    // player always has a believable rival to overtake.
                    Balance = 20000 + (i * 10000),
                    DailyIncomeRubles = 900 + ((i * 931) % 4500)
                });
            }
        }

        public void Initialize(GameClock clock, Wallet wallet)
        {
            _clock = clock;
            _wallet = wallet;
        }

        public int GetPlayerBalance()
        {
            return _wallet != null ? _wallet.Money : 0;
        }

        public int GetPlayerRank()
        {
            List<FarmRatingEntry> standings = GetStandings();
            for (int i = 0; i < standings.Count; i++)
            {
                if (standings[i].IsPlayer)
                {
                    return i + 1;
                }
            }

            return standings.Count;
        }

        public bool IsPlayerFirst => GetPlayerRank() <= 1;

        public List<FarmRatingEntry> GetStandings()
        {
            List<FarmRatingEntry> standings = new List<FarmRatingEntry>(
                _bots.Count + 1);
            for (int i = 0; i < _bots.Count; i++)
            {
                Bot bot = _bots[i];
                standings.Add(new FarmRatingEntry
                {
                    Name = bot.Name,
                    Balance = bot.Balance,
                    DailyIncomeRubles = bot.DailyIncomeRubles,
                    IsPlayer = false
                });
            }

            standings.Add(new FarmRatingEntry
            {
                Name = "Фермер",
                Balance = GetPlayerBalance(),
                DailyIncomeRubles = 0,
                IsPlayer = true
            });

            standings.Sort((left, right) => right.Balance.CompareTo(left.Balance));
            for (int i = 0; i < standings.Count; i++)
            {
                standings[i].Rank = i + 1;
            }

            return standings;
        }

        private void Tick(float deltaTime)
        {
            if (_clock == null || deltaTime <= 0f)
            {
                return;
            }

            float hours = deltaTime
                          * Mathf.Max(0f, _clock.TimeScale)
                          / Mathf.Max(0.5f, _clock.SecondsPerHour);
            if (hours <= 0f)
            {
                return;
            }

            _accumulatedDayIncome += hours;
            float wholeDays = Mathf.Floor(_accumulatedDayIncome);
            if (wholeDays > 0.0001f)
            {
                int days = Mathf.CeilToInt(wholeDays);
                for (int i = 0; i < _bots.Count; i++)
                {
                    Bot bot = _bots[i];
                    bot.Balance += bot.DailyIncomeRubles * days;
                }

                _accumulatedDayIncome -= (float)days;
                OnStandingsChanged?.Invoke();
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }
    }
}
