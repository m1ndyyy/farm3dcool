using System.Collections.Generic;
using UnityEngine;

namespace Farm3D.UI
{
    /// <summary>Icons of the farm UI.</summary>
    public enum FarmIcon
    {
        Coin,
        Wheat,
        Corn,
        Canola,
        Potato,
        Barley,
        Oats,
        Sorghum,
        Sunflower,
        Soy,
        Beet,
        Fuel,
        Wrench,
        Gear,
        Trailer,
        Silo,
        Sun,
        Cloud,
        Rain,
        Snow,
        Fog,
        Clock,
        Thermometer,
        Calendar,
        ArrowUp,
        ArrowDown,
        Tractor,
        MapPin,
        Save,
        Help,
        Play,
        Exit
    }

    /// <summary>
    /// Code-generated farm icons in the flat pack style: a rounded silhouette,
    /// a dark outline and one or two flat colours. Every icon is drawn with
    /// signed distance functions, so the project keeps its promise of no extra
    /// art assets and the icons stay crisp at any size. Sprites are cached for
    /// the whole session.
    /// </summary>
    public static class FarmIcons
    {
        private const int Size = 96;

        // Outline thickness in icon units (1.0 = full icon width).
        private const float Stroke = 0.055f;

        private static readonly Dictionary<FarmIcon, Sprite> Cache =
            new Dictionary<FarmIcon, Sprite>(24);

        private static readonly Color Outline = new Color32(19, 26, 22, 255);
        private static readonly Color Leaf = UITheme.Green;
        private static readonly Color LeafLight = UITheme.GreenLight;
        private static readonly Color Gold = UITheme.OrangeLight;
        private static readonly Color GoldDeep = UITheme.Orange;
        private static readonly Color Bone = UITheme.Cream;
        private static readonly Color BoneSoft = UITheme.CreamSoft;
        private static readonly Color Water = new Color32(112, 164, 224, 255);
        private static readonly Color Metal = new Color32(178, 188, 184, 255);
        private static readonly Color Shadow = new Color32(24, 32, 28, 255);
        private static readonly Color Alert = UITheme.Bad;

        public static Sprite Get(FarmIcon icon)
        {
            if (Cache.TryGetValue(icon, out Sprite cached) && cached != null)
            {
                return cached;
            }

            var canvas = new Canvas();
            switch (icon)
            {
                case FarmIcon.Coin:
                    DrawCoin(canvas);
                    break;
                case FarmIcon.Wheat:
                    DrawWheat(canvas);
                    break;
                case FarmIcon.Corn:
                    DrawCorn(canvas);
                    break;
                case FarmIcon.Canola:
                    DrawCanola(canvas);
                    break;
                case FarmIcon.Potato:
                    DrawPotato(canvas);
                    break;
                case FarmIcon.Barley: DrawBarley(canvas); break;
                case FarmIcon.Oats: DrawOats(canvas); break;
                case FarmIcon.Sorghum: DrawSorghum(canvas); break;
                case FarmIcon.Sunflower: DrawSunflower(canvas); break;
                case FarmIcon.Soy: DrawSoy(canvas); break;
                case FarmIcon.Beet: DrawBeet(canvas); break;
                case FarmIcon.Fuel:
                    DrawFuel(canvas);
                    break;
                case FarmIcon.Wrench:
                    DrawWrench(canvas);
                    break;
                case FarmIcon.Gear:
                    DrawGear(canvas);
                    break;
                case FarmIcon.Trailer:
                    DrawTrailer(canvas);
                    break;
                case FarmIcon.Silo:
                    DrawSilo(canvas);
                    break;
                case FarmIcon.Sun:
                    DrawSun(canvas);
                    break;
                case FarmIcon.Cloud:
                    DrawCloud(canvas);
                    break;
                case FarmIcon.Rain:
                    DrawRain(canvas);
                    break;
                case FarmIcon.Snow:
                    DrawSnow(canvas);
                    break;
                case FarmIcon.Fog:
                    DrawFog(canvas);
                    break;
                case FarmIcon.Clock:
                    DrawClock(canvas);
                    break;
                case FarmIcon.Thermometer:
                    DrawThermometer(canvas);
                    break;
                case FarmIcon.Calendar:
                    DrawCalendar(canvas);
                    break;
                case FarmIcon.ArrowUp:
                    DrawArrow(canvas, true);
                    break;
                case FarmIcon.ArrowDown:
                    DrawArrow(canvas, false);
                    break;
                case FarmIcon.Tractor:
                    DrawTractor(canvas);
                    break;
                case FarmIcon.MapPin:
                    DrawMapPin(canvas);
                    break;
                case FarmIcon.Save:
                    DrawSave(canvas);
                    break;
                case FarmIcon.Help:
                    DrawHelp(canvas);
                    break;
                case FarmIcon.Play:
                    DrawPlay(canvas);
                    break;
                case FarmIcon.Exit:
                    DrawExit(canvas);
                    break;
            }

            Sprite sprite = canvas.ToSprite(icon.ToString());
            Cache[icon] = sprite;
            return sprite;
        }

        /// <summary>Maps the weather of the environment system to an icon.</summary>
        public static FarmIcon ForWeather(Core.FarmWeather weather)
        {
            switch (weather)
            {
                case Core.FarmWeather.Cloudy:
                    return FarmIcon.Cloud;
                case Core.FarmWeather.Rain:
                    return FarmIcon.Rain;
                case Core.FarmWeather.Fog:
                    return FarmIcon.Fog;
                case Core.FarmWeather.Snow:
                    return FarmIcon.Snow;
                default:
                    return FarmIcon.Sun;
            }
        }

        // ---------------------------------------------------------------- icons

        private static void DrawCoin(Canvas canvas)
        {
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.37f), Gold);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.27f), GoldDeep);
            // Rouble mark: a stem and a round bowl.
            canvas.Fill((x, y) => Segment(x, y, 0.44f, 0.28f, 0.44f, 0.72f, 0.045f), Bone);
            canvas.Fill((x, y) => Ring(x, y, 0.55f, 0.61f, 0.11f, 0.042f), Bone);
            canvas.Fill((x, y) => Segment(x, y, 0.36f, 0.28f, 0.58f, 0.28f, 0.035f), Bone);
        }

        private static void DrawWheat(Canvas canvas)
        {
            canvas.Fill((x, y) => Segment(x, y, 0.5f, 0.06f, 0.5f, 0.52f, 0.032f), Leaf, Outline, 0.028f);

            for (int i = 0; i < 3; i++)
            {
                float cy = 0.56f + i * 0.13f;
                canvas.Fill((x, y) => RotatedEllipse(x, y, 0.5f - 0.105f, cy, 0.075f, 0.115f, 26f), Gold);
                canvas.Fill((x, y) => RotatedEllipse(x, y, 0.5f + 0.105f, cy, 0.075f, 0.115f, -26f), Gold);
            }

            canvas.Fill((x, y) => RotatedEllipse(x, y, 0.5f, 0.94f, 0.075f, 0.11f, 0f), Gold);
        }

        private static void DrawCorn(Canvas canvas)
        {
            canvas.Fill((x, y) => RotatedEllipse(x, y, 0.31f, 0.28f, 0.085f, 0.24f, -28f), Leaf);
            canvas.Fill((x, y) => RotatedEllipse(x, y, 0.69f, 0.28f, 0.085f, 0.24f, 28f), Leaf);
            canvas.Fill((x, y) => Ellipse(x, y, 0.5f, 0.56f, 0.19f, 0.34f), Gold);

            for (int row = 0; row < 4; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    float cx = 0.42f + column * 0.08f;
                    float cy = 0.42f + row * 0.11f;
                    canvas.Fill((x, y) => Circle(x, y, cx, cy, 0.035f), GoldDeep, Outline, 0.012f);
                }
            }
        }

        private static void DrawCanola(Canvas canvas)
        {
            canvas.Fill((x, y) => Segment(x, y, 0.5f, 0.06f, 0.5f, 0.52f, 0.032f), Leaf, Outline, 0.028f);
            canvas.Fill(
                (x, y) => RotatedEllipse(x, y, 0.38f, 0.30f, 0.10f, 0.055f, -30f),
                LeafLight);
            canvas.Fill(
                (x, y) => RotatedEllipse(x, y, 0.62f, 0.24f, 0.10f, 0.055f, 30f),
                Leaf);

            // Four petals share one outline, otherwise the dark stroke would
            // draw seams between them.
            canvas.Fill(
                (x, y) => Mathf.Min(
                    Mathf.Min(
                        Circle(x, y, 0.5f, 0.57f, 0.10f),
                        Circle(x, y, 0.5f, 0.77f, 0.10f)),
                    Mathf.Min(
                        Circle(x, y, 0.40f, 0.67f, 0.10f),
                        Circle(x, y, 0.60f, 0.67f, 0.10f))),
                Gold);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.67f, 0.055f), GoldDeep, Outline, 0f);
        }

        private static void DrawPotato(Canvas canvas)
        {
            Color skin = new Color32(222, 164, 83, 255);
            Color eye = new Color32(124, 73, 35, 255);
            canvas.Fill((x,y) => RotatedEllipse(x,y,.5f,.5f,.40f,.29f,32f), skin, Outline, .04f);
            canvas.Fill((x,y) => RotatedEllipse(x,y,.43f,.65f,.14f,.042f,32f), Bone);
            canvas.Fill((x,y) => Circle(x,y,.32f,.42f,.035f), eye);
            canvas.Fill((x,y) => Circle(x,y,.55f,.38f,.031f), eye);
            canvas.Fill((x,y) => Circle(x,y,.68f,.60f,.04f), eye);
        }

        private static void DrawBarley(Canvas c)
        {
            Color amber = new Color32(239,150,56,255);
            c.Fill((x,y) => Segment(x,y,.23f,.08f,.63f,.73f,.033f), Gold,Outline,.02f);
            for (int i=0; i<3; i++)
            {
                float a=.34f+i*.095f, b=.32f+i*.145f;
                c.Fill((x,y) => Segment(x,y,a-.07f,b+.04f,a+.03f,b+.34f,.018f),Gold,Outline,.009f);
                c.Fill((x,y) => Segment(x,y,a+.10f,b-.03f,a+.37f,b+.18f,.018f),Gold,Outline,.009f);
                c.Fill((x,y) => RotatedEllipse(x,y,a-.045f,b+.05f,.064f,.113f,8),Gold,Outline,.014f);
                c.Fill((x,y) => RotatedEllipse(x,y,a+.10f,b-.035f,.12f,.064f,18),amber,Outline,.014f);
            }
        }

        private static void DrawOats(Canvas c)
        {
            c.Fill((x,y) => Segment(x,y,.5f,.07f,.5f,.85f,.027f),Gold,Outline,.016f);
            foreach (int side in new[] {-1,1})
            for (int i=0; i<2; i++)
            {
                float a=.5f+side*(.29f-i*.11f), b=.32f+i*.3f;
                c.Fill((x,y) => Segment(x,y,.5f,b+.23f,a,b+.09f,.022f),Gold,Outline,.013f);
                c.Fill((x,y) => RotatedEllipse(x,y,a,b,.084f,.15f,side*16),new Color32(247,228,175,255),Outline,.024f);
            }
        }

        private static void DrawSorghum(Canvas c)
        {
            c.Fill((x,y) => Segment(x,y,.5f,.08f,.5f,.6f,.035f),LeafLight);
            c.Fill((x,y) => RotatedEllipse(x,y,.32f,.25f,.235f,.074f,-37),LeafLight,Outline,.02f);
            for (int row=0; row<4; row++)
            for (int i=0;i<4-row;i++)
            {
                float a=.5f+(i-(3-row)*.5f)*.143f, b=.47f+row*.126f;
                c.Fill((x,y) => Circle(x,y,a,b,.098f), (i+row)%2==0
                    ? new Color32(211,82,45,255) : new Color32(252,145,73,255),Outline,.017f);
            }
        }

        private static void DrawSunflower(Canvas c)
        {
            for (int i=0; i<12; i++)
            {
                float angle=i*30f, rad=angle*Mathf.Deg2Rad;
                c.Fill((x,y) => RotatedEllipse(x,y,.5f+.31f*Mathf.Cos(rad),.5f+.31f*Mathf.Sin(rad),
                    .155f,.089f,angle), i%2==0 ? Gold : GoldDeep,Outline,.012f);
            }
            c.Fill((x,y) => Circle(x,y,.5f,.5f,.225f),new Color32(99,55,34,255),Outline,.024f);
            c.Fill((x,y) => Circle(x,y,.45f,.56f,.071f),new Color32(153,89,43,255),Outline,0);
        }

        private static void DrawSoy(Canvas c)
        {
            c.Fill((x,y) => RotatedEllipse(x,y,.5f,.5f,.49f,.193f,42),Leaf,Outline,.03f);
            for(int i=-1;i<=1;i++)
            {
                float a=.5f+i*.199f,b=.5f+i*.174f;
                c.Fill((x,y) => Circle(x,y,a,b,.119f),new Color32(192,233,104,255),Outline,.016f);
                c.Fill((x,y) => Circle(x,y,a-.028f,b+.036f,.039f),Bone,Outline,0);
            }
        }

        private static void DrawBeet(Canvas c)
        {
            for(int i=-1;i<=1;i++)
                c.Fill((x,y) => RotatedEllipse(x,y,.5f+i*.158f,.735f-.046f*Mathf.Abs(i),.091f,.213f,-i*43),
                    i==0 ? LeafLight : Leaf,Outline,.022f);
            Color root = new Color32(229,78,125,255);
            c.Fill((x,y) => Segment(x,y,.51f,.28f,.42f,.075f,.037f),root,Outline,.02f);
            c.Fill((x,y) => Ellipse(x,y,.5f,.384f,.28f,.216f),root,Outline,.023f);
            c.Fill((x,y) => RotatedEllipse(x,y,.4f,.464f,.079f,.034f,23),Bone,Outline,0);
        }

        private static void DrawFuel(Canvas canvas)
        {
            canvas.Fill((x, y) => Segment(x, y, 0.73f, 0.80f, 0.86f, 0.90f, 0.045f), Alert);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.83f, 0.14f, 0.05f, 0.04f), Alert);
            canvas.Fill((x, y) => RoundRect(x, y, 0.48f, 0.50f, 0.26f, 0.32f, 0.07f), Alert);
            canvas.Fill((x, y) => RoundRect(x, y, 0.48f, 0.48f, 0.12f, 0.11f, 0.03f), Bone);
            canvas.Fill((x, y) => Segment(x, y, 0.48f, 0.44f, 0.48f, 0.52f, 0.018f), GoldDeep);
        }

        private static void DrawWrench(Canvas canvas)
        {
            canvas.Fill((x, y) => Segment(x, y, 0.30f, 0.26f, 0.62f, 0.58f, 0.075f), Metal);
            canvas.Fill((x, y) => Ring(x, y, 0.71f, 0.67f, 0.135f, 0.058f), Metal);
            canvas.Fill((x, y) => Ring(x, y, 0.25f, 0.25f, 0.105f, 0.048f), Metal);
        }

        private static void DrawGear(Canvas canvas)
        {
            canvas.Fill((x, y) => Ring(x, y, 0.5f, 0.5f, 0.27f, 0.075f), Metal);

            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                float cx = 0.5f + Mathf.Cos(angle) * 0.33f;
                float cy = 0.5f + Mathf.Sin(angle) * 0.33f;
                float rotation = -angle * Mathf.Rad2Deg;
                canvas.Fill(
                    (x, y) => RotatedRoundRect(x, y, cx, cy, 0.055f, 0.075f, 0.02f, rotation),
                    Metal);
            }
        }

        private static void DrawTrailer(Canvas canvas)
        {
            canvas.Fill((x, y) => Segment(x, y, 0.74f, 0.42f, 0.92f, 0.42f, 0.032f), Metal);
            canvas.Fill((x, y) => RoundRect(x, y, 0.42f, 0.54f, 0.31f, 0.17f, 0.045f), Gold);
            canvas.Fill((x, y) => RoundRect(x, y, 0.42f, 0.63f, 0.26f, 0.02f, 0.01f), GoldDeep);
            canvas.Fill((x, y) => Circle(x, y, 0.29f, 0.26f, 0.115f), Shadow);
            canvas.Fill((x, y) => Circle(x, y, 0.29f, 0.26f, 0.05f), Metal);
            canvas.Fill((x, y) => Circle(x, y, 0.57f, 0.26f, 0.115f), Shadow);
            canvas.Fill((x, y) => Circle(x, y, 0.57f, 0.26f, 0.05f), Metal);
        }

        private static void DrawSilo(Canvas canvas)
        {
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.72f, 0.21f), BoneSoft);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.45f, 0.21f, 0.32f, 0.05f), BoneSoft);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.40f, 0.20f, 0.016f, 0.008f), Bone);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.56f, 0.20f, 0.016f, 0.008f), Bone);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.13f, 0.24f, 0.03f, 0.02f), Metal);
        }

        private static void DrawSun(Canvas canvas)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI * 0.25f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                canvas.Fill(
                    (x, y) => Segment(
                        x, y,
                        0.5f + cos * 0.27f, 0.5f + sin * 0.27f,
                        0.5f + cos * 0.42f, 0.5f + sin * 0.42f,
                        0.04f),
                    Gold,
                    Outline,
                    0.02f);
            }

            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.21f), Gold);
        }

        private static void DrawCloud(Canvas canvas)
        {
            canvas.Fill(CloudShape, Bone);
        }

        private static void DrawRain(Canvas canvas)
        {
            canvas.Fill((x, y) => CloudShape(x, y + 0.14f), Bone);

            for (int i = 0; i < 3; i++)
            {
                float cx = 0.32f + i * 0.18f;
                float cy = 0.16f + (i == 1 ? 0.06f : 0f);
                canvas.Fill((x, y) => Segment(x, y, cx, cy + 0.11f, cx - 0.03f, cy - 0.06f, 0.035f), Water);
            }
        }

        private static void DrawSnow(Canvas canvas)
        {
            canvas.Fill((x, y) => CloudShape(x, y + 0.14f), Bone);

            for (int i = 0; i < 3; i++)
            {
                float cx = 0.32f + i * 0.18f;
                float cy = 0.16f + (i == 1 ? 0.07f : 0f);
                canvas.Fill((x, y) => Circle(x, y, cx, cy, 0.05f), Water);
                canvas.Fill((x, y) => Circle(x, y, cx, cy, 0.022f), Bone);
            }
        }

        private static void DrawFog(Canvas canvas)
        {
            canvas.Fill((x, y) => CloudShape(x, y + 0.18f), BoneSoft);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.20f, 0.31f, 0.035f, 0.03f), BoneSoft);
            canvas.Fill((x, y) => RoundRect(x, y, 0.42f, 0.09f, 0.22f, 0.03f, 0.03f), BoneSoft);
        }

        private static void DrawClock(Canvas canvas)
        {
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.37f), Bone);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.30f), BoneSoft);
            canvas.Fill((x, y) => Segment(x, y, 0.5f, 0.5f, 0.5f, 0.72f, 0.035f), Leaf);
            canvas.Fill((x, y) => Segment(x, y, 0.5f, 0.5f, 0.67f, 0.44f, 0.035f), Leaf);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.05f), Outline);
        }

        private static void DrawThermometer(Canvas canvas)
        {
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.56f, 0.07f, 0.30f, 0.07f), Bone);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.20f, 0.13f), Alert);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.32f, 0.045f, 0.18f, 0.045f), Alert);

            for (int i = 0; i < 3; i++)
            {
                float cy = 0.50f + i * 0.10f;
                canvas.Fill((x, y) => Segment(x, y, 0.60f, cy, 0.68f, cy, 0.018f), Leaf);
            }
        }

        private static void DrawCalendar(Canvas canvas)
        {
            canvas.Fill((x, y) => RoundRect(x, y, 0.34f, 0.82f, 0.035f, 0.07f, 0.03f), Metal);
            canvas.Fill((x, y) => RoundRect(x, y, 0.66f, 0.82f, 0.035f, 0.07f, 0.03f), Metal);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.46f, 0.31f, 0.30f, 0.05f), Bone);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.66f, 0.31f, 0.06f, 0.03f), Alert);

            for (int row = 0; row < 2; row++)
            {
                for (int column = 0; column < 3; column++)
                {
                    float cx = 0.35f + column * 0.15f;
                    float cy = 0.45f - row * 0.14f;
                    canvas.Fill((x, y) => Circle(x, y, cx, cy, 0.035f), Leaf);
                }
            }
        }

        private static void DrawArrow(Canvas canvas, bool up)
        {
            if (up)
            {
                canvas.Fill(
                    (x, y) => Polygon(x, y, ArrowUpPoints),
                    LeafLight);
            }
            else
            {
                canvas.Fill(
                    (x, y) => Polygon(x, y, ArrowDownPoints),
                    Alert);
            }
        }

        private static readonly Vector2[] ArrowUpPoints =
        {
            new Vector2(0.5f, 0.90f),
            new Vector2(0.15f, 0.36f),
            new Vector2(0.85f, 0.36f)
        };

        private static readonly Vector2[] ArrowDownPoints =
        {
            new Vector2(0.5f, 0.10f),
            new Vector2(0.15f, 0.64f),
            new Vector2(0.85f, 0.64f)
        };

        private static void DrawTractor(Canvas canvas)
        {
            canvas.Fill((x, y) => Circle(x, y, 0.30f, 0.26f, 0.18f), Shadow);
            canvas.Fill((x, y) => Circle(x, y, 0.30f, 0.26f, 0.075f), Metal);
            canvas.Fill((x, y) => Circle(x, y, 0.73f, 0.24f, 0.11f), Shadow);
            canvas.Fill((x, y) => Circle(x, y, 0.73f, 0.24f, 0.045f), Metal);
            canvas.Fill((x, y) => Segment(x, y, 0.55f, 0.74f, 0.55f, 0.88f, 0.028f), Shadow);
            canvas.Fill((x, y) => RoundRect(x, y, 0.47f, 0.47f, 0.29f, 0.12f, 0.03f), Leaf);
            canvas.Fill((x, y) => RoundRect(x, y, 0.38f, 0.66f, 0.13f, 0.10f, 0.035f), LeafLight);
        }

        private static void DrawMapPin(Canvas canvas)
        {
            canvas.Fill((x, y) => Polygon(x, y, PinPoints), Alert);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.63f, 0.21f), Alert);
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.63f, 0.085f), Bone);
        }

        private static readonly Vector2[] PinPoints =
        {
            new Vector2(0.5f, 0.08f),
            new Vector2(0.28f, 0.48f),
            new Vector2(0.72f, 0.48f)
        };

        private static void DrawSave(Canvas canvas)
        {
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.5f, 0.31f, 0.31f, 0.06f), Metal);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.68f, 0.13f, 0.09f, 0.02f), Bone);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.31f, 0.19f, 0.11f, 0.02f), Bone);
            canvas.Fill((x, y) => RoundRect(x, y, 0.5f, 0.29f, 0.12f, 0.03f, 0.01f), Leaf);
        }

        private static void DrawHelp(Canvas canvas)
        {
            canvas.Fill((x, y) => Circle(x, y, 0.5f, 0.5f, 0.37f), Bone);
            canvas.Fill((x, y) => Segment(x, y, 0.34f, 0.70f, 0.46f, 0.78f, 0.045f), Leaf);
            canvas.Fill((x, y) => Segment(x, y, 0.46f, 0.78f, 0.58f, 0.78f, 0.045f), Leaf);
            canvas.Fill((x, y) => Segment(x, y, 0.58f, 0.78f, 0.66f, 0.68f, 0.045f), Leaf);
            canvas.Fill((x, y) => Segment(x, y, 0.66f, 0.68f, 0.62f, 0.56f, 0.045f), Leaf);
            canvas.Fill((x, y) => Segment(x, y, 0.62f, 0.56f, 0.50f, 0.47f, 0.045f), Leaf);
            canvas.Fill((x, y) => Segment(x, y, 0.50f, 0.47f, 0.50f, 0.38f, 0.045f), Leaf);
            canvas.Fill((x, y) => Circle(x, y, 0.50f, 0.24f, 0.06f), Leaf);
        }

        private static void DrawPlay(Canvas canvas)
        {
            canvas.Fill((x, y) => Polygon(x, y, PlayPoints), LeafLight);
        }

        private static readonly Vector2[] PlayPoints =
        {
            new Vector2(0.82f, 0.50f),
            new Vector2(0.30f, 0.84f),
            new Vector2(0.30f, 0.16f)
        };

        private static void DrawExit(Canvas canvas)
        {
            // Door frame with a gap on the right, plus an arrow leaving it.
            canvas.Fill((x, y) => RoundRect(x, y, 0.40f, 0.50f, 0.26f, 0.32f, 0.06f), Bone);
            canvas.Fill((x, y) => RoundRect(x, y, 0.40f, 0.50f, 0.17f, 0.23f, 0.03f), Alert);
            canvas.Fill((x, y) => Segment(x, y, 0.52f, 0.50f, 0.88f, 0.50f, 0.045f), Bone);
            canvas.Fill((x, y) => Polygon(x, y, ExitArrowPoints), Bone);
        }

        private static readonly Vector2[] ExitArrowPoints =
        {
            new Vector2(0.92f, 0.50f),
            new Vector2(0.70f, 0.68f),
            new Vector2(0.70f, 0.32f)
        };

        private static float CloudShape(float x, float y)        {
            float left = Circle(x, y, 0.35f, 0.52f, 0.17f);
            float top = Circle(x, y, 0.54f, 0.62f, 0.21f);
            float right = Circle(x, y, 0.72f, 0.50f, 0.15f);
            float body = RoundRect(x, y, 0.54f, 0.44f, 0.30f, 0.11f, 0.10f);
            return Mathf.Min(Mathf.Min(left, top), Mathf.Min(right, body));
        }

        // ------------------------------------------------------------ primitives

        private static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx;
            float dy = y - cy;
            return Mathf.Sqrt(dx * dx + dy * dy) - r;
        }

        private static float Ring(float x, float y, float cx, float cy, float r, float width)
        {
            return Mathf.Abs(Circle(x, y, cx, cy, r)) - width;
        }

        private static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            float dx = (x - cx) / rx;
            float dy = (y - cy) / ry;
            return (Mathf.Sqrt(dx * dx + dy * dy) - 1f) * Mathf.Min(rx, ry);
        }

        private static float RotatedEllipse(
            float x,
            float y,
            float cx,
            float cy,
            float rx,
            float ry,
            float degrees)
        {
            float radians = -degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            float dx = x - cx;
            float dy = y - cy;
            float localX = dx * cos - dy * sin;
            float localY = dx * sin + dy * cos;
            return Ellipse(localX + cx, localY + cy, cx, cy, rx, ry);
        }

        private static float RoundRect(
            float x,
            float y,
            float cx,
            float cy,
            float halfWidth,
            float halfHeight,
            float radius)
        {
            float qx = Mathf.Abs(x - cx) - (halfWidth - radius);
            float qy = Mathf.Abs(y - cy) - (halfHeight - radius);
            float ax = Mathf.Max(qx, 0f);
            float ay = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ax * ax + ay * ay)
                   + Mathf.Min(Mathf.Max(qx, qy), 0f)
                   - radius;
        }

        private static float RotatedRoundRect(
            float x,
            float y,
            float cx,
            float cy,
            float halfWidth,
            float halfHeight,
            float radius,
            float degrees)
        {
            float radians = -degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            float dx = x - cx;
            float dy = y - cy;
            float localX = dx * cos - dy * sin + cx;
            float localY = dx * sin + dy * cos + cy;
            return RoundRect(localX, localY, cx, cy, halfWidth, halfHeight, radius);
        }

        private static float Segment(
            float x,
            float y,
            float ax,
            float ay,
            float bx,
            float by,
            float radius)
        {
            float pax = x - ax;
            float pay = y - ay;
            float bax = bx - ax;
            float bay = by - ay;
            float denominator = bax * bax + bay * bay;
            float h = denominator > 0.000001f
                ? Mathf.Clamp01((pax * bax + pay * bay) / denominator)
                : 0f;
            float dx = pax - bax * h;
            float dy = pay - bay * h;
            return Mathf.Sqrt(dx * dx + dy * dy) - radius;
        }

        /// <summary>Signed distance to a convex polygon (points in order).</summary>
        private static float Polygon(float x, float y, Vector2[] points)
        {
            float distance = float.NegativeInfinity;
            int count = points.Length;
            for (int i = 0; i < count; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[(i + 1) % count];
                float ex = b.x - a.x;
                float ey = b.y - a.y;
                float length = Mathf.Sqrt(ex * ex + ey * ey);
                if (length < 0.0001f)
                {
                    continue;
                }

                // Positive inside: the polygon is listed clockwise.
                float side = ((x - a.x) * ey - (y - a.y) * ex) / length;
                distance = Mathf.Max(distance, -side);
            }

            return distance;
        }

        // ---------------------------------------------------------------- canvas

        private sealed class Canvas
        {
            private readonly Color32[] _pixels = new Color32[Size * Size];

            public void Fill(System.Func<float, float, float> sdf, Color fill)
            {
                Fill(sdf, fill, Outline, Stroke);
            }

            public void Fill(
                System.Func<float, float, float> sdf,
                Color fill,
                Color stroke,
                float strokeWidth)
            {
                float pixel = 1f / Size;
                for (int y = 0; y < Size; y++)
                {
                    float v = (y + 0.5f) / Size;
                    for (int x = 0; x < Size; x++)
                    {
                        float u = (x + 0.5f) / Size;
                        float distance = sdf(u, v);

                        if (strokeWidth > 0f)
                        {
                            float outlineAlpha = Mathf.Clamp01(
                                0.5f - (distance - strokeWidth) / pixel);
                            Blend(x, y, stroke, outlineAlpha);
                        }

                        float fillAlpha = Mathf.Clamp01(0.5f - distance / pixel);
                        Blend(x, y, fill, fillAlpha);
                    }
                }
            }

            private void Blend(int x, int y, Color color, float alpha)
            {
                if (alpha <= 0.001f)
                {
                    return;
                }

                int index = y * Size + x;
                Color32 destination = _pixels[index];
                float destinationAlpha = destination.a / 255f;
                float resultAlpha = alpha + destinationAlpha * (1f - alpha);
                if (resultAlpha <= 0.0001f)
                {
                    _pixels[index] = new Color32(0, 0, 0, 0);
                    return;
                }

                float sourceWeight = alpha / resultAlpha;
                float destinationWeight = destinationAlpha * (1f - alpha) / resultAlpha;
                _pixels[index] = new Color32(
                    (byte)Mathf.Clamp(color.r * sourceWeight * 255f
                                      + destination.r * destinationWeight, 0f, 255f),
                    (byte)Mathf.Clamp(color.g * sourceWeight * 255f
                                      + destination.g * destinationWeight, 0f, 255f),
                    (byte)Mathf.Clamp(color.b * sourceWeight * 255f
                                      + destination.b * destinationWeight, 0f, 255f),
                    (byte)Mathf.Clamp(resultAlpha * 255f, 0f, 255f));
            }

            public Sprite ToSprite(string name)
            {
                var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
                {
                    name = "Farm Icon " + name,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };

                texture.SetPixels32(_pixels);
                texture.Apply(false, true);

                Sprite sprite = Sprite.Create(
                    texture,
                    new Rect(0f, 0f, Size, Size),
                    new Vector2(0.5f, 0.5f),
                    100f);
                sprite.name = name;
                sprite.hideFlags = HideFlags.HideAndDontSave;
                return sprite;
            }
        }
    }
}
