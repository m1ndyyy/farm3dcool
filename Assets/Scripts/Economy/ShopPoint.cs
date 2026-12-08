using Farm3D.Core;
using Farm3D.Player;
using Farm3D.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace Farm3D.Economy
{
    /// <summary>
    /// Walk-up machinery shop at the farmyard. Opens the Stage 5 shop panel
    /// with F, matching the sell point interaction style.
    /// </summary>
    public sealed class ShopPoint : MonoBehaviour
    {
        private GameContext _context;
        private PlayerController _player;

        public float Radius { get; private set; } = 5f;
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
            BuildVisuals();
        }

        private void BuildVisuals()
        {
            var counter = GameObject.CreatePrimitive(PrimitiveType.Cube);
            counter.name = "Shop Counter";
            counter.transform.SetParent(transform, false);
            counter.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            counter.transform.localScale = new Vector3(4.2f, 1.2f, 1.2f);
            counter.GetComponent<Renderer>().sharedMaterial = Palette.Wood;

            var leftPost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            leftPost.name = "Shop Post L";
            leftPost.transform.SetParent(transform, false);
            leftPost.transform.localPosition = new Vector3(-1.9f, 1.8f, 0f);
            leftPost.transform.localScale = new Vector3(0.2f, 3.6f, 0.2f);
            leftPost.GetComponent<Renderer>().sharedMaterial = Palette.Wood;
            RuntimeUtility.Destroy(leftPost.GetComponent<Collider>());

            var rightPost = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rightPost.name = "Shop Post R";
            rightPost.transform.SetParent(transform, false);
            rightPost.transform.localPosition = new Vector3(1.9f, 1.8f, 0f);
            rightPost.transform.localScale = new Vector3(0.2f, 3.6f, 0.2f);
            rightPost.GetComponent<Renderer>().sharedMaterial = Palette.Wood;
            RuntimeUtility.Destroy(rightPost.GetComponent<Collider>());

            var roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Shop Roof";
            roof.transform.SetParent(transform, false);
            roof.transform.localPosition = new Vector3(0f, 3.75f, 0f);
            roof.transform.localScale = new Vector3(4.8f, 0.22f, 2.2f);
            roof.GetComponent<Renderer>().sharedMaterial = Palette.SellPad;
            roof.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            RuntimeUtility.Destroy(roof.GetComponent<Collider>());

            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Shop Crate";
            crate.transform.SetParent(transform, false);
            crate.transform.localPosition = new Vector3(2.6f, 0.4f, 0.6f);
            crate.transform.localScale = new Vector3(0.9f, 0.8f, 0.9f);
            crate.GetComponent<Renderer>().sharedMaterial = Palette.Straw;
            RuntimeUtility.Destroy(crate.GetComponent<Collider>());

            WorldLabel.Create(
                transform,
                "МАГАЗИН",
                new Vector3(0f, 4.6f, 0f),
                new Color(0.95f, 0.78f, 0.24f),
                5f);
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
            return "F — магазин техники\nСтартовый набор уже в хозяйстве";
        }
    }
}
