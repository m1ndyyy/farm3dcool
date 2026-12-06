using UnityEngine;

namespace Farm3D.Core
{
    /// <summary>
    /// Shared physics materials. Low friction and a little bounce keep loose
    /// props from gluing themselves to the ground, fences or each other.
    /// </summary>
    public static class PhysicsMaterials
    {
        private static PhysicsMaterial _prop;
        private static PhysicsMaterial _vehicle;
        private static PhysicsMaterial _ground;

        public static PhysicsMaterial Prop => _prop != null
            ? _prop
            : _prop = Create("Farm3D Prop", 0.16f, 0.22f, 0.12f);

        public static PhysicsMaterial Vehicle => _vehicle != null
            ? _vehicle
            : _vehicle = Create("Farm3D Vehicle", 0.32f, 0.38f, 0.03f);

        public static PhysicsMaterial Ground => _ground != null
            ? _ground
            : _ground = Create("Farm3D Ground", 0.42f, 0.5f, 0f);

        private static PhysicsMaterial Create(
            string name,
            float dynamicFriction,
            float staticFriction,
            float bounciness)
        {
            return new PhysicsMaterial(name)
            {
                dynamicFriction = dynamicFriction,
                staticFriction = staticFriction,
                bounciness = bounciness,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Average
            };
        }
    }
}
