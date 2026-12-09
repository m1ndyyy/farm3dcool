using System;
using Farm3D.Core;
using Farm3D.UI;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// Simple farm credit line. The player can borrow up to a limit, repay at
    /// any time, and every game day interest is capitalised into the debt.
    /// Actual cash movements are mirrored into the finance ledger.
    /// </summary>
    public sealed class LoanSystem : IDisposable
    {
        private readonly Wallet _wallet;
        private readonly FinanceSystem _finance;
        private readonly GameClock _clock;
        private readonly HUD _hud;

        public int Limit { get; }
        public float DailyInterestRate { get; }
        public int Debt { get; private set; }
        public int TotalInterestAccrued { get; private set; }
        public int AvailableToBorrow => Mathf.Max(0, Limit - Debt);
        public bool HasDebt => Debt > 0;

        public event Action OnChanged;

        public LoanSystem(
            Wallet wallet,
            FinanceSystem finance,
            GameClock clock,
            HUD hud,
            int limit,
            float dailyInterestRate)
        {
            _wallet = wallet;
            _finance = finance;
            _clock = clock;
            _hud = hud;
            Limit = Mathf.Max(0, limit);
            DailyInterestRate = Mathf.Clamp(dailyInterestRate, 0f, 0.2f);

            if (_clock != null)
            {
                _clock.OnDay += OnDay;
            }
        }

        public bool CanBorrow(int amount)
        {
            return amount > 0 && amount <= AvailableToBorrow;
        }

        public bool Borrow(int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            if (amount > AvailableToBorrow)
            {
                _hud?.ShowToast(
                    "Лимит кредита: доступно " + Format.Money(AvailableToBorrow) + ".");
                return false;
            }

            _wallet?.Add(amount);
            Debt += amount;
            _finance?.Income(FinanceCategory.Loan, amount);
            _hud?.ShowToast(
                "Кредит получен: +"
                + Format.Money(amount)
                + " · долг "
                + Format.Money(Debt));
            Game.Context?.SaveManager?.RequestAutoSave();
            OnChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Repays as much of the requested amount as the wallet allows.
        /// Returns the amount actually paid.
        /// </summary>
        public int Repay(int amount)
        {
            if (amount <= 0 || Debt <= 0)
            {
                return 0;
            }

            int requested = Mathf.Min(amount, Debt);
            int available = _wallet != null ? _wallet.Money : 0;
            int paid = Mathf.Min(requested, available);
            if (paid <= 0)
            {
                _hud?.ShowToast("Недостаточно денег для погашения кредита.");
                return 0;
            }

            _wallet.Spend(paid);
            Debt -= paid;
            _finance?.Expense(FinanceCategory.LoanRepayment, paid);

            _hud?.ShowToast(
                "Кредит погашен на "
                + Format.Money(paid)
                + (Debt > 0 ? " · осталось " + Format.Money(Debt) : " · долг закрыт"));
            Game.Context?.SaveManager?.RequestAutoSave();
            OnChanged?.Invoke();
            return paid;
        }

        public int RepayAll()
        {
            return Repay(Debt);
        }

        public LoanSaveData Capture()
        {
            return new LoanSaveData
            {
                Debt = Debt,
                TotalInterest = TotalInterestAccrued
            };
        }

        public void Restore(LoanSaveData data)
        {
            Debt = data != null ? Mathf.Max(0, data.Debt) : 0;
            TotalInterestAccrued = data != null ? Mathf.Max(0, data.TotalInterest) : 0;
            OnChanged?.Invoke();
        }

        private void OnDay()
        {
            if (Debt <= 0 || DailyInterestRate <= 0f)
            {
                return;
            }

            int interest = Mathf.Max(1, Mathf.CeilToInt(Debt * DailyInterestRate));
            Debt += interest;
            TotalInterestAccrued += interest;

            // Interest is capitalised into the debt rather than paid in cash,
            // but it still belongs in the profit and loss report.
            _finance?.Expense(FinanceCategory.Interest, interest);

            _hud?.ShowToast(
                "Кредит: начислены проценты "
                + Format.Money(interest)
                + " · долг "
                + Format.Money(Debt));
            OnChanged?.Invoke();
        }

        public void Dispose()
        {
            if (_clock != null)
            {
                _clock.OnDay -= OnDay;
            }
        }
    }
}
