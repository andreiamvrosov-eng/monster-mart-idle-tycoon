using System;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Облики Байта. Цвет корпуса и экрана меняется перекраской одной и той же модели, а шляпа, корона или нимб —
    /// отдельная маленькая модель, которая держится на корпусе и двигается вместе с ним.
    /// </summary>
    public static class ByteLooks
    {
        /// <summary>С этими головными уборами антенна прячется: иначе она проткнула бы их насквозь.</summary>
        private static readonly string[] Hats =
        {
            "cap", "chef", "detective", "party", "pirate", "wizard", "crest", "crown", "santa", "pumpkin", "aerial", "crystals", "rainbow", "tophat"
        };

        public static CharacterRig Create(CosmeticDefinition look, Transform root)
        {
            var rig = new CharacterRig(ModelOf(look), root);
            if (look == null) return rig;
            if (ModelOf(look) != "byte") rig.Model.SetColor(MeshKind.Screen, Materials.Tint, UiTheme.Parse(look.color2));
            if (string.IsNullOrEmpty(look.style) || !ModelLibrary.Exists("byte_" + look.style)) return rig;
            Transform body = rig.Model.Bone("body"), antenna = rig.Model.Bone("antenna");
            ModelInstance hat = ModelLibrary.Spawn("byte_" + look.style, body);
            // Аксессуары нарисованы прямо на Байте, поэтому встают на место сдвигом на высоту корпуса.
            hat.Transform.localPosition = -rig.Model.RestPosition("body");
            if (antenna != null && Array.IndexOf(Hats, look.style) >= 0) antenna.localScale = Vector3.one * 0.001f;
            return rig;
        }

        /// <summary>Обычный Байт — исходная модель, остальные — она же в цветах облика.</summary>
        public static string ModelOf(CosmeticDefinition look)
        {
            return look == null || look.id == "byte_classic" ? "byte" : Painted("byte", look);
        }

        /// <summary>Имя модели, перекрашенной в два цвета оформления.</summary>
        public static string Painted(string model, CosmeticDefinition look)
        {
            return model + "@" + look.color.TrimStart('#') + "@" + (string.IsNullOrEmpty(look.color2) ? look.color : look.color2).TrimStart('#');
        }
    }
}
