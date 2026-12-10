using Farm3D.Core;
using Farm3D.Player;
using Farm3D.UI;
using UnityEngine;

namespace Farm3D.Economy
{
    /// <summary>
    /// Walk-up machinery shop counter in the separate dealership east of the
    /// farm. The office, apron and open hangars are built by ShopArea; this
    /// component only owns the F interaction and the nearby prompt.
    /// </summary>
    public sealed class ShopPoint : MonoBehaviour
    {
        private GameContext _context;
        private PlayerController _player;

        public float Radius { get; private set; } = 6f;
        public bool PlayerInRange { get; private set; }

        public static ShopPoint Create(GameContext context, Vector3 position)
        {
            var go = new GameObject("Shop Point");
            go.transform.SetParent(context.Root, false);
            go.transform.position = position;

            var shop = go.AddComponent<ShopPoint>();
            shop.Initialize(context);
            return shop;
        }

        private void Initialize(GameContext context)
        {
            _context = context;
            _player = context.Player;
        }

        private void Update()
        {
            if (_player == null)
            {
                return;
            }

            Vector3 delta = _player.transform.position - transform.position;
            delta.y = 0f;
            PlayerInRange = delta.sqrMagnitude <= Radius * Radius;

            bool driving = _context != null
                           && _context.Vehicles != null
                           && _context.Vehicles.IsDriving;

            if (PlayerInRange
                && !driving
                && !UIManager.IsModalOpen
                && Input.GetKeyDown(KeyCode.F)
                && _context != null
                && _context.UI != null)
            {
                _context.UI.Panels.OpenShop();
            }
        }

        public string GetPrompt()
        {
            return "F — магазин техники\nВыдача из свободного ангара";
        }
    }
}
