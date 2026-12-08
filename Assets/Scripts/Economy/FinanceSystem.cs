using System;
using System.Collections.Generic;
using Farm3D.Core;

namespace Farm3D.Economy
{
    /// <summary>
    /// Stable category names for the finance report. Keeping them in one place
    /// stops the UI, the transactions and the save file from drifting apart.
    /// </summary>
    public static class FinanceCategory
    {
        public const string Harvest = "Урожай";
        public const string Machinery = "Техника";
        public const string Fuel = "Топливо";
        public const string Service = "Ремонт и СТО";
        public const string Seeds = "Семена";
        public const string Fertilizer = "Удобрения";
        public const string Land = "Земля";
        public const string Loan = "Кредит";
        public const string LoanRepayment = "Погашение кредита";
        public const string Interest = "Проценты по кредиту";
        public const string TestGrant = "Тестовая субсидия";
        public const string Other = "Прочее";

        /// <summary>Preferred report order; unknown categories are appended by name.</summary>
        public static readonly string[] Ordered =
        {
            Harvest,
            Loan,
            Machinery,
            Land,
            Seeds,
            Fertilizer,
            Fuel,
            Service,
            LoanRepayment,
            Interest,
            TestGrant,
            Other
        };
    }

    public sealed class FinanceCategoryTotal
    {
        public string Category;
        public int Income;
        public int Expense;
        public int Net => Income - Expense;
    }

    public sealed class FinanceDayTotal
    {
        public int Year;
        public int Month;
        public int Day;
        public int Income;
        public int Expense;
        public int Net => Income - Expense;
    }

    /// <summary>
    /// Cash-flow ledger for the farm. Every real money movement is recorded by
    /// category, aggregated per game day and exposed to the finance panel.
    /// The ledger never owns money itself: Wallet remains the source of truth.
    /// </summary>
    public sealed class FinanceSystem
    {
        private const int KeptDays = 60;

        private readonly GameClock _clock;
        private readonly Dictionary<string, FinanceCategoryTotal> _categories =
            new Dictionary<string, FinanceCategoryTotal>(StringComparer.OrdinalIgnoreCase);
        private readonly List<FinanceDayTotal> _days = new List<FinanceDayTotal>(KeptDays);

        public int TotalIncome { get; private set; }
        public int TotalExpense { get; private set; }
        public int Net => TotalIncome - TotalExpense;
        public IReadOnlyList<FinanceDayTotal> Days => _days;

        public event Action OnChanged;

        public FinanceSystem(GameClock clock)
        {
            _clock = clock;
        }

        public void Income(string category, int amount)
        {
            Record(category, amount, true);
        }

        public void Expense(string category, int amount)
        {
            Record(category, amount, false);
        }

        public void Record(string category, int amount, bool income)
        {
            if (amount <= 0)
            {
                return;
            }

            string name = string.IsNullOrWhiteSpace(category) ? FinanceCategory.Other : category;
            if (!_categories.TryGetValue(name, out FinanceCategoryTotal total))
            {
                total = new FinanceCategoryTotal { Category = name };
                _categories[name] = total;
            }

            if (income)
            {
                total.Income += amount;
                TotalIncome += amount;
            }
            else
            {
                total.Expense += amount;
                TotalExpense += amount;
            }

            FinanceDayTotal day = GetOrCreateDay();
            if (income)
            {
                day.Income += amount;
            }
            else
            {
                day.Expense += amount;
            }

            PruneDays();
            OnChanged?.Invoke();
        }

        public FinanceCategoryTotal GetCategory(string category)
        {
            if (string.IsNullOrWhiteSpace(category))
            {
                return null;
            }

            return _categories.TryGetValue(category, out FinanceCategoryTotal total) ? total : null;
        }

        public FinanceDayTotal GetDay(int year, int month, int day)
        {
            for (int i = _days.Count - 1; i >= 0; i--)
            {
                FinanceDayTotal entry = _days[i];
                if (entry != null
                    && entry.Year == year
                    && entry.Month == month
                    && entry.Day == day)
                {
                    return entry;
                }
            }

            return null;
        }

        public FinanceSaveData Capture()
        {
            var data = new FinanceSaveData
            {
                TotalIncome = TotalIncome,
                TotalExpense = TotalExpense
            };

            foreach (FinanceCategoryTotal total in _categories.Values)
            {
                if (total == null || (total.Income <= 0 && total.Expense <= 0))
                {
                    continue;
                }

                data.Categories.Add(new FinanceCategorySaveData
                {
                    Category = total.Category,
                    Income = total.Income,
                    Expense = total.Expense
                });
            }

            for (int i = 0; i < _days.Count; i++)
            {
                FinanceDayTotal day = _days[i];
                if (day == null)
                {
                    continue;
                }

                data.Days.Add(new FinanceDaySaveData
                {
                    Year = day.Year,
                    Month = day.Month,
                    Day = day.Day,
                    Income = day.Income,
                    Expense = day.Expense
                });
            }

            return data;
        }

        public void Restore(FinanceSaveData data)
        {
            _categories.Clear();
            _days.Clear();
            TotalIncome = 0;
            TotalExpense = 0;

            if (data != null)
            {
                TotalIncome = Math.Max(0, data.TotalIncome);
                TotalExpense = Math.Max(0, data.TotalExpense);

                if (data.Categories != null)
                {
                    for (int i = 0; i < data.Categories.Count; i++)
                    {
                        FinanceCategorySaveData entry = data.Categories[i];
                        if (entry == null || string.IsNullOrWhiteSpace(entry.Category))
                        {
                            continue;
                        }

                        _categories[entry.Category] = new FinanceCategoryTotal
                        {
                            Category = entry.Category,
                            Income = Math.Max(0, entry.Income),
                            Expense = Math.Max(0, entry.Expense)
                        };
                    }
                }

                if (data.Days != null)
                {
                    for (int i = 0; i < data.Days.Count; i++)
                    {
                        FinanceDaySaveData entry = data.Days[i];
                        if (entry == null)
                        {
                            continue;
                        }

                        _days.Add(new FinanceDayTotal
                        {
                            Year = Math.Max(1, entry.Year),
                            Month = Math.Max(1, entry.Month),
                            Day = Math.Max(1, entry.Day),
                            Income = Math.Max(0, entry.Income),
                            Expense = Math.Max(0, entry.Expense)
                        });
                    }
                }

                PruneDays();
            }

            OnChanged?.Invoke();
        }

        private FinanceDayTotal GetOrCreateDay()
        {
            int year = _clock != null ? _clock.Year : 1;
            int month = _clock != null ? _clock.Month : 1;
            int day = _clock != null ? _clock.Day : 1;

            for (int i = _days.Count - 1; i >= 0; i--)
            {
                FinanceDayTotal entry = _days[i];
                if (entry != null
                    && entry.Year == year
                    && entry.Month == month
                    && entry.Day == day)
                {
                    return entry;
                }
            }

            var created = new FinanceDayTotal
            {
                Year = year,
                Month = month,
                Day = day
            };
            _days.Add(created);
            return created;
        }

        private void PruneDays()
        {
            while (_days.Count > KeptDays)
            {
                _days.RemoveAt(0);
            }
        }
    }
}
