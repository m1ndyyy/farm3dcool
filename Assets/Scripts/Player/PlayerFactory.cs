using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Player
{
    /// <summary>
    /// Creates the Stage 1 player: a capsule with a CharacterController,
    /// a small direction marker and a straw hat.
    /// </summary>
    public static class PlayerFactory
    {
        public static PlayerController Create(Transform parent, Vector3 position)
        {
            var playerGo = new GameObject("Player");
            playerGo.transform.SetParent(parent, false);
            playerGo.transform.position = position;

            var controller = playerGo.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, 0.9f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.3f;

            var player = playerGo.AddComponent<PlayerController>();
            MassBody.Attach(playerGo, 70f, false, false);

            GameObject farmer = ModelLibrary.Attach("Models/Farmer", playerGo.transform);
            if (farmer != null)
            {
                farmer.name = "Farmer Visual";
                RuntimeAnimatorController animatorController =
                    Resources.Load<RuntimeAnimatorController>("Models/FarmerController");
                var visual = farmer.AddComponent<PlayerVisual>();
                visual.Initialize(player, animatorController);
            }
            else
            {
                CreateBody(playerGo.transform);
                CreateNose(playerGo.transform);
                CreateHat(playerGo.transform);
            }

            return player;
        }

        private static void CreateBody(Transform parent)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body";
            body.transform.SetParent(parent, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            body.GetComponent<Renderer>().sharedMaterial = Palette.Player;
            RuntimeUtility.Destroy(body.GetComponent<Collider>());
        }

        private static void CreateNose(Transform parent)
        {
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Direction";
            nose.transform.SetParent(parent, false);
            nose.transform.localPosition = new Vector3(0f, 1.15f, 0.36f);
            nose.transform.localScale = new Vector3(0.12f, 0.12f, 0.18f);
            nose.GetComponent<Renderer>().sharedMaterial = Palette.Dark;
            RuntimeUtility.Destroy(nose.GetComponent<Collider>());
        }

        private static void CreateHat(Transform parent)
        {
            var brim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            brim.name = "Hat Brim";
            brim.transform.SetParent(parent, false);
            brim.transform.localPosition = new Vector3(0f, 1.83f, 0f);
            brim.transform.localScale = new Vector3(0.48f, 0.02f, 0.48f);
            brim.GetComponent<Renderer>().sharedMaterial = Palette.PlayerAccent;
            RuntimeUtility.Destroy(brim.GetComponent<Collider>());

            var top = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            top.name = "Hat Top";
            top.transform.SetParent(parent, false);
            top.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            top.transform.localScale = new Vector3(0.3f, 0.07f, 0.3f);
            top.GetComponent<Renderer>().sharedMaterial = Palette.PlayerAccent;
            RuntimeUtility.Destroy(top.GetComponent<Collider>());
        }
    }
}
