using MonsterMart.Core;

namespace MonsterMart.Game
{
    /// <summary>Какой моделью показывается покупатель.</summary>
    public static class CharacterModels
    {
        public static string Of(CustomerDefinition def)
        {
            // Золотой Байт — тот же Байт, только из чистого золота.
            if (def.id == "golden_byte") return "byte@FFD447@FFF1A8";
            return def.id;
        }

        /// <summary>У кого нет рук, тот носит корзину на голове.</summary>
        public static bool CarriesOnHead(string id)
        {
            switch (id)
            {
                case "slime":
                case "electric_slime":
                case "slime_king":
                case "bat":
                case "mech_spider":
                case "magnet_monster":
                case "space_whale":
                case "planet_eater":
                case "living_black_hole":
                case "giant_register":
                case "night_cat":
                case "space_cat":
                case "infinity_guardian": return true;
                default: return false;
            }
        }
    }
}
