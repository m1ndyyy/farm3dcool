using Farm3D.Core;
using Farm3D.UI;
using Farm3D.Vehicles;

namespace Farm3D.Economy
{
    /// <summary>
    /// Machinery purchases and farm prize draws.
    /// </summary>
    public sealed class ShopSystem
    {
        private readonly GameContext _context;
        private readonly MachineCatalog _catalog;
        private readonly Wallet _wallet;
        private readonly VehicleManager _vehicles;
        private readonly HUD _hud;

        public MachineCatalog Catalog => _catalog;
        public int HangarCount => _vehicles != null ? _vehicles.HangarCount : 0;
        public int ClearHangars => _vehicles != null ? _vehicles.ClearHangarCount : 0;

        private ShopSystem(GameContext context, MachineCatalog catalog)
        {
            _context = context;
            _catalog = catalog;
            _wallet = context.Wallet;
            _vehicles = context.Vehicles;
            _hud = context.UI != null ? context.UI.Hud : null;
        }

        public static ShopSystem Create(GameContext context)
        {
            return new ShopSystem(context, MachineCatalog.Load());
        }

        public const int DrawPrice = 10000;
        public int DrawCount { get; private set; }
        public int LastPrize { get; private set; }

        public string LastVehicle { get; private set; }
        public bool Pending => !string.IsNullOrEmpty(LastVehicle) && OwnedCount(LastVehicle) == 0;
        public bool HasCar => _vehicles.Car != null;
        public bool HasTractorPrize => OwnedCount(MachineCatalog.Rusty) > 0;
        public bool Guaranteed => !HasCar && HasTractorPrize;

        public static string VehiclePrize(bool hasCar, bool hasTractor, bool carRoll)
        {
            if (hasCar) return hasTractor ? null : MachineCatalog.Rusty;
            return hasTractor || carRoll ? MachineCatalog.Lamba : MachineCatalog.Rusty;
        }

        public bool Claim()
        {
            if (!Pending) return false;
            if (!_vehicles.Purchase(_catalog.Get(LastVehicle), out string reason))
            {
                _hud?.ShowToast(reason);
                return false;
            }
            _context.Audio?.PlaySale();
            _context.SaveManager?.RequestAutoSave();
            return true;
        }

        public void RestoreDraws(int count, int prize, string vehicle = null)
        {
            LastVehicle = vehicle == MachineCatalog.Lamba || vehicle == MachineCatalog.Rusty ? vehicle : null;
            DrawCount = System.Math.Max(0, count);
            LastPrize = System.Math.Max(0, prize);
        }

        public static int PrizeForRoll(int roll)
        {
            if (roll < 60) return 300;
            if (roll < 90) return 1000;
            if (roll < 99) return 3000;
            return 15000;
        }

        public bool Draw()
        {
            if (Pending || !_wallet.Spend(DrawPrice)) return false;
            int roll = UnityEngine.Random.Range(0, 100);
            LastVehicle = roll == 99
                ? VehiclePrize(HasCar, HasTractorPrize, UnityEngine.Random.Range(0, 2) == 0)
                : null;
            LastPrize = LastVehicle != null ? 0 : PrizeForRoll(roll);
            DrawCount++;
            _wallet.Add(LastPrize);
            _context.Finance?.Expense(FinanceCategory.Other, DrawPrice);
            if (LastPrize > 0) _context.Finance?.Income(FinanceCategory.Other, LastPrize);
            _context.SaveManager?.RequestAutoSave();
            return true;
        }

        public bool Buy(string machineId)
        {
            MachineDefinition definition = _catalog != null ? _catalog.Get(machineId) : null;
            if (definition == null || machineId == MachineCatalog.Lamba || machineId == MachineCatalog.Rusty)
            {
                _hud?.ShowToast("Такая техника не продаётся.");
                _context?.Audio?.PlayError();
                return false;
            }

            if (_wallet != null && !_wallet.CanAfford(definition.Price))
            {
                _hud?.ShowToast("Недостаточно денег: нужно " + Format.Money(definition.Price));
                _context?.Audio?.PlayError();
                return false;
            }

            if (_vehicles == null)
            {
                _hud?.ShowToast("Техника недоступна.");
                _context?.Audio?.PlayError();
                return false;
            }

            if (!_vehicles.Purchase(definition, out string failureReason))
            {
                _hud?.ShowToast(string.IsNullOrEmpty(failureReason)
                    ? "Не удалось купить " + definition.DisplayName + "."
                    : failureReason);
                _context?.Audio?.PlayError();
                return false;
            }

            _wallet?.Spend(definition.Price);
            _context?.Finance?.Expense(FinanceCategory.Machinery, definition.Price);
            _hud?.ShowToast("Куплено: " + definition.DisplayName + " · -" + Format.Money(definition.Price));
            _context?.Audio?.PlayConfirm();
            _context?.SaveManager?.RequestAutoSave();
            return true;
        }

        public int OwnedCount(string machineId)
        {
            return _vehicles != null ? _vehicles.OwnedCount(machineId) : 0;
        }

        public bool CanAfford(MachineDefinition definition)
        {
            return definition != null && (_wallet == null || _wallet.CanAfford(definition.Price));
        }
    }
}
