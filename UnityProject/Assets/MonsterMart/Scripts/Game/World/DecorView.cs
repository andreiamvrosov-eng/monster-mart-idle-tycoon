using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>Купленные украшения в зале. Многие двигаются и отзываются на касание.</summary>
    public sealed class DecorView
    {
        public sealed class Item
        {
            public PlacedDecor Decor;
            public Prop Prop;
            public float Bump, Phase, Effect;
            public bool Held;
        }

        private readonly GameSimulation _game;
        private readonly Transform _root;
        private readonly List<Item> _items = new List<Item>();
        private float _time;

        public DecorView(GameSimulation game, Transform parent)
        {
            _game = game;
            _root = new GameObject("Decor").transform;
            _root.SetParent(parent, false);
            game.Decor.Changed += () => Refresh(true);
            Refresh(false);
        }

        public List<Item> Items { get { return _items; } }

        public Item Of(PlacedDecor d)
        {
            foreach (Item i in _items) if (i.Decor == d) return i;
            return null;
        }

        public Vector3 PlaceOf(PlacedDecor d) { return WorldMath.At(d.Center, _game.Building.Layout.HeightAt(d.Center)); }

        public void Refresh(bool animate)
        {
            for (int i = _items.Count - 1; i >= 0; i--)
            {
                if (_game.Decor.Placed.Contains(_items[i].Decor)) continue;
                _items[i].Prop.Show(null);
                Object.Destroy(_items[i].Prop.Holder.gameObject);
                _items.RemoveAt(i);
            }
            foreach (PlacedDecor d in _game.Decor.Placed)
            {
                Item item = Of(d);
                if (item == null)
                {
                    item = new Item { Decor = d, Prop = new Prop("Decor" + d.Id, _root, PlaceOf(d), YawOf(d.Turn)), Phase = d.Id * 1.37f };
                    string model = ModelLibrary.DecorModel(d.Def.id);
                    if (animate) item.Prop.Swap(model, 0.7f); else item.Prop.Show(model);
                    _items.Add(item);
                }
                else if (!item.Held) item.Prop.Place(PlaceOf(d), YawOf(d.Turn));
            }
        }

        public static int YawOf(int turn) { return 180 + turn * 90; }

        public void Hold(Item item, Vector3 position, int turn, bool fits)
        {
            item.Held = true;
            item.Prop.Place(position + Vector3.up * 0.16f, YawOf(turn));
            Flash(item, fits ? new Color(0.02f, 0.22f, 0.04f) : new Color(0.38f, 0.02f, 0.04f));
        }

        public void Drop(Item item)
        {
            item.Held = false;
            Flash(item, Color.clear);
            item.Prop.Place(PlaceOf(item.Decor), YawOf(item.Decor.Turn));
            item.Bump = 1f;
        }

        private static void Flash(Item item, Color color)
        {
            if (item.Prop.Model != null) item.Prop.Model.SetColor(MeshKind.Lit, Materials.Add, color);
        }

        public static Vector3 HalfSize(PlacedDecor d)
        {
            bool turned = Turns.Sideways(d.Turn);
            float w = d.Def.width * 0.5f + 0.06f, l = d.Def.depth * 0.5f + 0.06f;
            return new Vector3(turned ? l : w, 0.65f, turned ? w : l);
        }

        public float Hit(Ray ray, out Item found)
        {
            float best = -1f;
            found = null;
            foreach (Item i in _items)
            {
                Vector3 half = HalfSize(i.Decor);
                float d = WorldMath.Hit(ray, i.Prop.Holder.position + Vector3.up * half.y, half);
                if (d < 0f || (best >= 0f && d >= best)) continue;
                best = d;
                found = i;
            }
            return best;
        }

        /// <summary>Игрок коснулся украшения: оно отвечает по-своему.</summary>
        public void Poke(Item item)
        {
            item.Bump = 1f;
            Vector3 at = item.Prop.Holder.position + Vector3.up * 1.1f;
            switch (item.Decor.Def.id)
            {
                case "gumball":
                    FxSystem.Confetti(at, 10);
                    AudioManager.PlayVaried("pop", 0.8f, 0.1f);
                    break;
                case "jukebox":
                    FxSystem.Emote(at, FxSprite.Note, 4);
                    AudioManager.PlayVaried("combo", 0.5f, 0.2f);
                    break;
                case "robot_dog":
                    FxSystem.Emote(at, FxSprite.Heart, 2);
                    AudioManager.PlayVaried("byte_happy", 0.6f, 0.2f);
                    break;
                case "fountain":
                case "aquarium":
                    FxSystem.Emote(at, FxSprite.Bubble, 4);
                    AudioManager.PlayVaried("pop", 0.5f, 0.2f);
                    break;
                case "crystals":
                case "nova_star":
                    FxSystem.Sparkle(at, new Color32(220, 180, 255, 255), 14, 0.5f);
                    AudioManager.PlayVaried("crystal", 0.5f, 0.1f);
                    break;
                case "dragon_egg":
                    FxSystem.Sparkle(at, new Color32(255, 150, 70, 255), 12, 0.4f);
                    AudioManager.PlayVaried("scan", 0.5f, 0.2f);
                    break;
                default:
                    FxSystem.Sparkle(at, new Color32(255, 235, 170, 255), 8, 0.4f);
                    AudioManager.PlayVaried("pop", 0.6f, 0.15f);
                    break;
            }
        }

        public void Tick(float dt)
        {
            _time += dt;
            foreach (Item item in _items)
            {
                ModelInstance m = item.Prop.Model;
                if (m == null) continue;
                item.Bump = Mathf.Max(0f, item.Bump - dt * 1.7f);
                float t = _time + item.Phase, w = Mathf.Sin(item.Bump * 16f) * item.Bump * 0.09f;
                m.Transform.localScale = new Vector3(1f + w * 0.5f, 1f - w, 1f + w * 0.5f);
                Turn(m, "spin", 0f, t * 55f, 0f);
                Turn(m, "sway", Mathf.Sin(t * 1.3f) * 3f, 0f, Mathf.Cos(t * 1.1f) * 4f + w * 90f);
                Turn(m, "sway2", Mathf.Cos(t * 1.5f) * 4f, 0f, Mathf.Sin(t * 1.2f) * 5f - w * 70f);
                Turn(m, "tail", 0f, Mathf.Sin(t * 9f) * 26f, 0f);
                Transform hover = m.Bone("hover");
                if (hover != null) hover.localPosition = m.RestPosition("hover") + Vector3.up * (Mathf.Sin(t * 1.8f) * 0.05f + item.Bump * 0.12f);
                for (int i = 0; i < 3; i++)
                {
                    Transform fish = m.Bone("fish" + i);
                    if (fish == null) break;
                    float a = t * (0.6f + i * 0.17f) + i * 2.1f;
                    fish.localPosition = m.RestPosition("fish" + i) + new Vector3(Mathf.Sin(a) * 0.36f, Mathf.Sin(a * 1.7f) * 0.06f, Mathf.Cos(a) * 0.10f);
                    fish.localRotation = Quaternion.Euler(0f, Mathf.Cos(a) >= 0f ? 90f : 270f, 0f);
                }
                if (item.Decor.Def.id == "fountain" && (item.Effect -= dt) <= 0f)
                {
                    item.Effect = 0.16f;
                    FxSystem.Emit(item.Prop.Holder.position + Vector3.up * 1.15f, new Burst
                    {
                        sprite = FxSprite.Glow, count = 1, up = 1.1f, spread = 0.45f, gravity = 3.4f, life = 0.8f, size = 0.09f, sizeEnd = 0.05f,
                        color = new Color32(140, 230, 255, 220), colorEnd = new Color32(90, 190, 255, 0), glow = true
                    });
                }
            }
        }

        private static void Turn(ModelInstance m, string bone, float x, float y, float z)
        {
            Transform t = m.Bone(bone);
            if (t != null) t.localRotation = Quaternion.Euler(x, y, z);
        }
    }
}
