using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Режиссёр камеры: подстраивает её под размер магазина и плавно отъезжает, когда приходит гигантский покупатель,
    /// чтобы великан помещался на экране целиком. После ухода великана возвращает прежний вид.
    /// </summary>
    public sealed class CameraDirector
    {
        private readonly GameManager _game;
        private readonly CameraController _camera;
        private readonly ShopView _world;
        private bool _giant;

        public CameraDirector(GameManager game)
        {
            _game = game;
            _camera = game.Camera;
            _world = game.World;
            _camera.Fit(_world.Plan, false);
            game.Sim.Building.ShopLevelChanged += level => _camera.Fit(_world.Plan, true);
            game.Sim.Worlds.Travelled += (world, first) => _camera.Fit(_world.Plan, false);
            game.Sim.Prestige.Performed += cores => _camera.Fit(_world.Plan, false);
            _world.Events.Giant.Stomped += power => _camera.Shake(power);
        }

        /// <summary>Великан в кадре: другие наезды камеры пока не нужны.</summary>
        public bool Busy { get { return _giant; } }

        public void Tick()
        {
            GiantView giant = _world.Events.Giant;
            bool now = giant.Active;
            if (now == _giant) return;
            _giant = now;
            if (now) _game.Ui.CloseSheet();
            // Игрок сам выбирает кадр в фоторежиме: уход великана камеру не дёргает.
            if (now || !_game.Ui.PhotoMode) Return();
        }

        /// <summary>Вернуть обычный вид: весь магазин, а если в гостях великан, то вместе с ним.</summary>
        public void Return()
        {
            if (_giant) _camera.Frame(_world.Events.Giant.View, 0.225f, 0.12f, 0.03f, 1.6f);
            else _camera.GoHome();
        }
    }
}
