using Farm3D.Core;
using Farm3D.UI;
using Farm3D.Vehicles;

namespace Farm3D.Economy
{
    /// <summary>
    /// Stage 5 machinery shop. The starter fleet is free and already owned;
    /// every purchase adds another working unit to the farm.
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

        public bool Buy(string machineId)
        {
            MachineDefinition definition = _catalog != null ? _catalog.Get(machineId) : null;
            if (definition == null)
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
