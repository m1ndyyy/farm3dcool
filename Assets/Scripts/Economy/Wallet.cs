using System;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// Player money with a change event for the HUD.
    /// </summary>
    public sealed class Wallet
    {
        public int Money { get; private set; }

        public event Action OnChanged;

        public Wallet(int startingMoney)
        {
            Money = Mathf.Max(0, startingMoney);
        }

        public bool CanAfford(int amount)
        {
            return amount <= 0 || Money >= amount;
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            Money += amount;
            OnChanged?.Invoke();
        }

        /// <summary>Replaces the balance after loading a save.</summary>
        public void Restore(int money)
        {
            Money = Mathf.Max(0, money);
            OnChanged?.Invoke();
        }

        public bool Spend(int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            if (Money < amount)
            {
                return false;
            }

            Money -= amount;
            OnChanged?.Invoke();
            return true;
        }
    }
}
