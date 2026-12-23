using Farm3D.Core;
using UnityEngine;

namespace Farm3D.Fields
{
    // One lazily created pool per silhouette, shared by every field and tool.
    public sealed class HarvestEffects : MonoBehaviour
    {
        private enum Shape { Dust, Straw, Husk, Leaf, Petal, Seed, Clod, Pod, Count }
        private readonly ParticleSystem[] _pools = new ParticleSystem[(int)Shape.Count];
        private readonly System.Random _random = new System.Random(814);
        private float Range(float min, float max) => Mathf.Lerp(min,max,(float)_random.NextDouble());

        private static Texture2D Silhouette(Shape shape)
        {
            const int size = 32;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false)
                { name = shape.ToString(), wrapMode = TextureWrapMode.Clamp };
            for (int row = 0; row < size; row++)
            for (int col = 0; col < size; col++)
            {
                float x = (col + .5f) / 16 - 1, y = (row + .5f) / 16 - 1;
                float r = Mathf.Sqrt(x*x + y*y);
                float tone = 1, edge;
                switch (shape)
                {
                    case Shape.Dust:
                        texture.SetPixel(col,row,new Color(1,1,1,1-Mathf.SmoothStep(0,1,r)));
                        continue;
                    case Shape.Straw:
                        edge = Mathf.Max(Mathf.Abs(x)*1.12f, Mathf.Abs(y + .09f*x));
                        break;
                    case Shape.Husk:
                        edge = Mathf.Abs(x-.32f*y*y)*1.45f + y*y;
                        break;
                    case Shape.Leaf:
                        edge = Mathf.Abs(x+.19f*y*y)*1.15f + Mathf.Abs(y*y*y);
                        tone = x < -.04f ? .69f : 1;
                        break;
                    case Shape.Petal:
                        edge = x*x + y*y - .45f*y;
                        edge = Mathf.Max(edge, Mathf.Abs(y));
                        break;
                    case Shape.Clod:
                        float angle = Mathf.Atan2(y,x);
                        edge = r*(1.16f+.12f*Mathf.Cos(5*angle)+.09f*Mathf.Sin(3*angle));
                        tone = y > x*.55f ? 1 : .65f;
                        break;
                    case Shape.Pod:
                        edge = Mathf.Abs(x+.4f*y*y) + .21f*Mathf.Cos(10*y) + Mathf.Pow(y,6);
                        tone = .88f-.12f*Mathf.Cos(10*y);
                        break;
                    default:
                        edge = r;
                        tone = 1-.27f*r;
                        break;
                }
                texture.SetPixel(col,row,new Color(tone,tone,tone,Mathf.Clamp01((1-edge)*16)));
            }
            texture.Apply(false,true);
            return texture;
        }

        private ParticleSystem Pool(Shape shape)
        {
            int index = (int)shape;
            if (_pools[index] != null) return _pools[index];
            bool dust = shape == Shape.Dust;
            bool light = shape == Shape.Petal || shape == Shape.Leaf || shape == Shape.Husk;
            var root = new GameObject("Harvest " + shape);
            root.transform.SetParent(transform,false);
            var system = root.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = dust ? 144 : 384;
            main.gravityModifier = dust ? 0f : light ? .42f : shape == Shape.Clod ? 1.28f : .91f;
            main.startSize3D = true;
            main.playOnAwake = false;
            var emission = system.emission;
            emission.enabled = false;
            var source = system.shape;
            source.enabled = false;
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = new Material(Shader.Find("Sprites/Default")) { mainTexture = Silhouette(shape) };
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            var fade = system.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white,0), new GradientColorKey(Color.white,1) },
                new[] { new GradientAlphaKey(1,0), new GradientAlphaKey(1,dust ? .08f : .56f), new GradientAlphaKey(0,1) });
            fade.color = gradient;
            fade.enabled = true;
            if (dust)
            {
                var size = system.sizeOverLifetime;
                size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0,.35f,1,1));
                size.enabled = true;
            }
            if (light)
            {
                var noise = system.noise;
                noise.enabled = true;
                noise.quality = ParticleSystemNoiseQuality.Low;
                noise.strength = .36f;
                noise.frequency = 1.8f;
                noise.scrollSpeed = 1.2f;
            }
            system.Play();
            _pools[index] = system;
            return system;
        }

        private void Scatter(Vector3 center, Shape shape, int count, Color32 color,
            float width, float length, float lift, float spread)
        {
            var pool = Pool(shape);
            bool dust = shape == Shape.Dust;
            float gravity = pool.main.gravityModifier.constant * -Physics.gravity.y;
            for (int i=0; i<count; i++)
            {
                float scale = Range(.72f,1.28f);
                float speed = Range(.65f,1.15f)*lift;
                // Stop debris at ground level. Light husks drift longer than soil.
                float life = dust ? Range(.74f,1.25f) :
                    (speed + Mathf.Sqrt(speed*speed+2*gravity*center.y))/Mathf.Max(.1f,gravity);
                Color tint = (Color)color * Range(.78f,1.12f);
                tint.a = color.a / 255f;
                var piece = new ParticleSystem.EmitParams {
                    position = center + new Vector3(Range(-.88f,.88f),0,Range(-.88f,.88f)),
                    velocity = new Vector3(Range(-spread,spread)+(dust ? .55f : 0),speed,Range(-spread,spread)),
                    startColor = tint,
                    startSize3D = new Vector3(width*scale,length*scale,1),
                    rotation = Range(-180,180), angularVelocity = dust ? 0 : Range(-520,520),
                    startLifetime = Mathf.Min(1.45f,life)
                };
                pool.Emit(piece,1);
            }
        }

        public void Emit(Vector3 center, string id)
        {
            bool roots = id == "grass" || id == "beet";
            Vector3 cut = center + Vector3.up*(roots ? .15f : id == "corn" || id == "sunflower" ? .92f : .56f);
            switch (id)
            {
                case "barley":
                    Scatter(cut,Shape.Straw,10,new Color32(217,133,48,255),.048f,.41f,2.7f,1.9f);
                    Scatter(cut,Shape.Husk,6,new Color32(252,204,120,255),.085f,.21f,1.9f,1.6f);
                    break;
                case "oats":
                    Scatter(cut,Shape.Husk,14,new Color32(255,235,190,255),.105f,.24f,2.3f,1.25f);
                    break;
                case "corn":
                    Scatter(cut,Shape.Leaf,7,new Color32(120,176,49,255),.16f,.56f,2.1f,1.65f);
                    Scatter(cut,Shape.Seed,9,new Color32(255,183,25,255),.115f,.135f,2.85f,1.3f);
                    break;
                case "sunflower":
                    Scatter(cut,Shape.Petal,11,new Color32(255,185,19,255),.14f,.28f,2.25f,1.85f);
                    Scatter(cut,Shape.Seed,7,new Color32(48,34,32,255),.08f,.16f,2.6f,1.1f);
                    break;
                case "canola":
                    Scatter(cut,Shape.Petal,18,new Color32(255,242,57,255),.105f,.12f,1.5f,1.48f);
                    Scatter(cut,Shape.Pod,4,new Color32(138,172,49,255),.058f,.23f,2.1f,1.05f);
                    break;
                case "sorghum":
                    Scatter(cut,Shape.Seed,19,new Color32(194,64,28,255),.115f,.12f,3.8f,1.3f);
                    Scatter(cut,Shape.Straw,4,new Color32(231,162,94,255),.06f,.19f,2.3f,1);
                    break;
                case "soy":
                    Scatter(cut,Shape.Pod,7,new Color32(177,211,74,255),.15f,.34f,2.75f,1.7f);
                    Scatter(cut,Shape.Seed,6,new Color32(245,224,152,255),.13f,.13f,2.08f,1.1f);
                    break;
                case "grass": // Potato keeps the original save identifier.
                    Scatter(cut,Shape.Clod,11,new Color32(119,74,44,255),.21f,.19f,3.15f,1.5f);
                    Scatter(cut,Shape.Leaf,4,new Color32(105,139,47,255),.17f,.26f,1.45f,.87f);
                    break;
                case "beet":
                    Scatter(cut,Shape.Clod,6,new Color32(87,52,37,255),.17f,.15f,2.45f,1.22f);
                    Scatter(cut,Shape.Leaf,7,new Color32(80,161,75,255),.24f,.37f,1.92f,1.45f);
                    Scatter(cut,Shape.Straw,5,new Color32(204,45,91,255),.084f,.29f,2.55f,1.32f);
                    break;
                default: // Wheat
                    Scatter(cut,Shape.Straw,10,new Color32(255,202,84,255),.072f,.28f,3.2f,1.35f);
                    Scatter(cut,Shape.Husk,5,new Color32(253,226,137,255),.11f,.17f,1.65f,1.55f);
                    break;
            }
            if (roots)
                Scatter(center+Vector3.up*.22f,Shape.Dust,4,new Color32(161,110,71,140),2.35f,1.65f,.7f,.63f);
            else if (id=="wheat" || id=="barley" || id=="oats" || id=="sorghum")
                Scatter(center+Vector3.up*.4f,Shape.Dust,3,new Color32(242,211,148,91),2.3f,2.1f,1.08f,.45f);
        }

        private void OnDestroy()
        {
            foreach (var pool in _pools)
            {
                if (pool == null) continue;
                var material = pool.GetComponent<ParticleSystemRenderer>().sharedMaterial;
                if (material == null) continue;
                RuntimeUtility.Destroy(material.mainTexture);
                RuntimeUtility.Destroy(material);
            }
        }
    }
}
