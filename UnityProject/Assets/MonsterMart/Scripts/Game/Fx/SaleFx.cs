using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Эффекты продажи на выбор игрока: сердечки, звёзды, золото, галактика, огонь, портал пустоты, снег и конфетти.
    /// Меняют только вид, на доход не влияют.
    /// </summary>
    public static class SaleFx
    {
        private static readonly Color32 White = new Color32(255, 255, 255, 255), WhiteOut = new Color32(255, 255, 255, 0);
        private static readonly Color32 Gold = new Color32(255, 212, 71, 255), Pale = new Color32(255, 241, 190, 255);
        private static readonly Color32 Violet = new Color32(168, 85, 247, 255), Blue = new Color32(96, 165, 250, 255), Pink = new Color32(240, 120, 250, 255);

        private static Color32 Out(Color32 c) { c.a = 0; return c; }

        /// <summary>Пробит один товар.</summary>
        public static void Sold(Vector3 at, CosmeticDefinition effect, int count)
        {
            string style = effect != null ? effect.style : "coins";
            int half = Mathf.Max(1, count / 2);
            switch (style)
            {
                case "hearts":
                    FxSystem.Coins(at, half);
                    Hearts(at, half, 1f);
                    break;
                case "stars":
                    FxSystem.Coins(at, half);
                    Stars(at, half + 1, 1f);
                    break;
                case "gold":
                    FxSystem.Coins(at, count + half);
                    FxSystem.Sparkle(at, Gold, count + 1, 0.22f);
                    break;
                case "galaxy":
                    FxSystem.Coins(at, half);
                    Galaxy(at + Vector3.up * 0.2f, count + 2, 0.42f);
                    break;
                case "fire":
                    FxSystem.Coins(at, half);
                    Fire(at, count + 1, 1f);
                    break;
                case "void":
                    FxSystem.Coins(at, half);
                    Void(at + Vector3.up * 0.3f, count + 2, 0.5f);
                    break;
                case "snow":
                    FxSystem.Coins(at, half);
                    Snow(at, count + 1, 1f);
                    break;
                case "confetti":
                    FxSystem.Coins(at, half);
                    FxSystem.Confetti(at, 5 + count);
                    break;
                default:
                    FxSystem.Coins(at, count);
                    break;
            }
        }

        /// <summary>Чек закрыт: эффект покрупнее, у обычных монет его нет.</summary>
        public static void Served(Vector3 at, CosmeticDefinition effect)
        {
            if (effect == null) return;
            switch (effect.style)
            {
                case "hearts":
                    Hearts(at, 7, 1.45f);
                    FxSystem.Wave(at, new Color32(255, 102, 140, 255), 1.5f);
                    break;
                case "stars":
                    Stars(at, 8, 1.5f);
                    FxSystem.Emote(at, FxSprite.GoldStar, 2);
                    break;
                case "gold":
                    FxSystem.Coins(at, 12);
                    FxSystem.Wave(at, Gold, 1.9f);
                    FxSystem.Sparkle(at, Pale, 12, 0.5f);
                    break;
                case "galaxy":
                    Galaxy(at, 30, 1.05f);
                    FxSystem.Wave(at, Violet, 1.9f);
                    break;
                case "fire":
                    Fire(at, 18, 1.7f);
                    FxSystem.Wave(at, new Color32(255, 140, 40, 255), 1.6f);
                    break;
                case "void":
                    Void(at, 26, 1.15f);
                    FxSystem.Wave(at, new Color32(192, 38, 211, 255), 2.1f);
                    break;
                case "snow":
                    Snow(at, 14, 1.5f);
                    FxSystem.Wave(at, new Color32(186, 230, 253, 255), 1.9f);
                    break;
                case "confetti":
                    FxSystem.Confetti(at, 32);
                    FxSystem.Wave(at, Gold, 1.7f);
                    break;
            }
        }

        private static void Hearts(Vector3 at, int count, float k)
        {
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Heart, count = count, speed = 0.6f * k, up = 1.5f * k, spread = 0.5f, drag = 1.3f, life = 1.15f, size = 0.32f * k, sizeEnd = 0.20f * k, color = White, colorEnd = WhiteOut, important = count > 3 });
        }

        private static void Stars(Vector3 at, int count, float k)
        {
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Star, count = count, speed = 1.1f * k, up = 2.1f * k, spread = 0.6f, gravity = 4.5f, life = 0.95f, size = 0.27f * k, sizeEnd = 0.08f, spin = 300f, color = Gold, colorEnd = Gold });
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Star, count = count, speed = 1.2f * k, up = 1.7f * k, spread = 0.7f, gravity = 4f, life = 0.95f, size = 0.23f * k, sizeEnd = 0.07f, spin = 300f, color = new Color32(214, 200, 255, 255), colorEnd = Violet });
        }

        /// <summary>Снежинки взлетают и медленно кружатся.</summary>
        private static void Snow(Vector3 at, int count, float k)
        {
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Snow, count = count, speed = 0.9f * k, up = 1.5f * k, spread = 0.6f, gravity = 1.5f, drag = 1.5f, life = 1.5f, size = 0.24f * k, sizeEnd = 0.14f * k, spin = 90f, color = White, colorEnd = new Color32(125, 211, 252, 0), important = count > 8 });
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Glow, count = count, speed = 0.7f * k, up = 1.1f * k, spread = 0.5f, gravity = 1.2f, drag = 1.4f, life = 1.2f, size = 0.16f, sizeEnd = 0.04f, color = new Color32(224, 242, 254, 255), colorEnd = new Color32(125, 211, 252, 0), glow = true });
        }

        /// <summary>Спиральный рукав из искр вокруг яркой точки.</summary>
        private static void Galaxy(Vector3 at, int count, float radius)
        {
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Glow, count = 1, life = 0.8f, size = radius * 1.5f, sizeEnd = radius * 0.3f, color = Pink, colorEnd = Out(Violet), glow = true, important = true });
            for (int i = 0; i < 3; i++)
            {
                Color32 c = i == 0 ? Violet : i == 1 ? Blue : Pink;
                FxSystem.Emit(at, new Burst { sprite = FxSprite.Spark, count = Mathf.Max(1, count / 3), life = 1.1f, size = 0.20f + radius * 0.24f, sizeEnd = 0.03f, spin = 160f, radius = radius, swirl = 330f, pull = -0.25f, flat = 0.25f, color = c, colorEnd = Out(c), glow = true });
            }
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Star, count = Mathf.Max(1, count / 6), life = 1f, size = 0.10f + radius * 0.13f, sizeEnd = 0.04f, spin = 260f, radius = radius, swirl = 260f, pull = -0.2f, flat = 0.25f, color = Pale, colorEnd = Pale });
        }

        private static void Fire(Vector3 at, int count, float k)
        {
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Glow, count = count, speed = 0.25f * k, up = 1.5f * k, drag = 0.8f, life = 0.65f, size = 0.52f * k, sizeEnd = 0.06f, radius = 0.16f * k, color = new Color32(255, 176, 60, 255), colorEnd = new Color32(226, 40, 20, 0), glow = true });
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Spark, count = count, speed = 0.8f, up = 2.1f * k, spread = 0.3f, gravity = -0.6f, drag = 1f, life = 0.85f, size = 0.24f * k, sizeEnd = 0.02f, spin = 200f, radius = 0.14f, color = new Color32(255, 222, 120, 255), colorEnd = new Color32(255, 80, 20, 0), glow = true });
        }

        /// <summary>Чёрный шарик втягивает в себя лиловые искры.</summary>
        private static void Void(Vector3 at, int count, float radius)
        {
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Blob, count = 1, life = 0.75f, size = radius * 1.5f, sizeEnd = 0.02f, color = new Color32(10, 2, 26, 255), colorEnd = new Color32(10, 2, 26, 255), important = true });
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Ring, count = 1, life = 0.7f, size = radius * 1.7f, sizeEnd = radius * 0.2f, color = Violet, colorEnd = Pink, glow = true, important = true });
            FxSystem.Emit(at, new Burst { sprite = FxSprite.Spark, count = count, life = 0.8f, size = 0.18f + radius * 0.22f, sizeEnd = 0.03f, spin = 120f, radius = radius, swirl = 420f, pull = radius * 1.1f, color = Pink, colorEnd = Violet, glow = true });
        }
    }
}
