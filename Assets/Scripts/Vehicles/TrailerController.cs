using Farm3D.Economy;
using UnityEngine;

namespace Farm3D.Vehicles
{
    /// <summary>
    /// Grain trailer. It is rigidly hitched behind the tractor for the
    /// prototype and keeps its own cargo hold in liters.
    /// </summary>
    public sealed class TrailerController : MonoBehaviour
    {
        private Transform _vehiclesRoot;
        private readonly Vector3 _hitchLocal = new Vector3(0f, 0.02f, -1.35f);

        public CargoHold Cargo { get; private set; }
        public bool IsAttached { get; private set; }
        public VehicleController Tractor { get; private set; }

        public void Initialize(Transform vehiclesRoot, float capacityLiters)
        {
            _vehiclesRoot = vehiclesRoot;
            Cargo = new CargoHold(capacityLiters);
        }

        public void AttachTo(VehicleController tractor)
        {
            if (tractor == null)
            {
                return;
            }

            Tractor = tractor;
            IsAttached = true;
            transform.SetParent(tractor.transform, false);
            transform.localPosition = _hitchLocal;
            transform.localRotation = Quaternion.identity;
        }

        public void Detach()
        {
            if (!IsAttached)
            {
                return;
            }

            IsAttached = false;
            Tractor = null;

            if (_vehiclesRoot != null)
            {
                transform.SetParent(_vehiclesRoot, true);
            }
        }

        public void Teleport(Vector3 position, float yaw)
        {
            if (IsAttached)
            {
                Detach();
            }

            transform.position = new Vector3(position.x, 0.05f, position.z);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        }

        public float DistanceTo(Vector3 worldPosition)
        {
            Vector3 delta = transform.position - worldPosition;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
