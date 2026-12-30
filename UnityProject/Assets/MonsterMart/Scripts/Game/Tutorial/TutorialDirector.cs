using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Режиссёр первых минут: сценка в гараже (зажигается лампа, из коробки вылетает Байт),
    /// затем подсказки к каждому шагу обучения. Сами шаги считает ядро (TutorialManager).
    /// </summary>
    public sealed class TutorialDirector
    {
        private static readonly Vector3 BoxPlace = new Vector3(2.7f, 0f, 2.3f);
        /// <summary>Байт парит рядом с полкой так, чтобы его реплика её не закрывала.</summary>
        private static readonly Vector3 BesideShelf = new Vector3(4.0f, 0.95f, 1.45f);
        private const int StepCount = 5;

        private readonly GameManager _game;
        private readonly GameSimulation _sim;
        private ModelInstance _box;
        private float _time, _sinceAction, _shake, _sinceIntro = 10f;
        private int _stage = -1;
        private float _top, _bottom, _goal, _action, _wantTop = 1f, _wantBottom = 1f, _wantGoal = 1f, _wantAction = 1f;
        private bool _begun, _costShown, _reminding;

        public TutorialDirector(GameManager game)
        {
            _game = game;
            _sim = game.Sim;
            _sim.Tutorial.StepChanged += OnStep;
            _sim.Tutorial.Finished += OnFinished;
            _sim.Combo.ActionRegistered += n => OnAction();
            _sim.Building.ShelfRestocked += (s, n) => OnAction();
            game.Ui.Tutorial.Skipped = Skip;
            Prepare();
        }

        /// <summary>Идёт заставка: касания мира не действуют.</summary>
        public bool InIntro { get; private set; }

        /// <summary>Расставить всё до того, как исчезнет логотип студии.</summary>
        private void Prepare()
        {
            if (_sim.Tutorial.Step != TutorialStep.Intro)
            {
                _top = _bottom = _goal = _action = 1f;
                Apply();
                _game.World.Byte.SetVisible(true);
                return;
            }
            InIntro = true;
            _wantTop = _wantBottom = _wantGoal = _wantAction = 0f;
            Apply();
            ShopView world = _game.World;
            world.LampPower = 0f;
            world.Byte.SetVisible(false);
            _game.Camera.Jump(new Vector2(BoxPlace.x + 0.2f, BoxPlace.z + 0.2f), 5.4f);
            _box = ModelLibrary.Spawn("box", world.Root);
            _box.Transform.localPosition = BoxPlace;
            _box.Transform.localRotation = Quaternion.Euler(0f, 215f, 0f);
            _box.Transform.localScale = Vector3.one * 1.5f;
        }

        /// <summary>Логотип исчез — начинаем.</summary>
        public void Begin()
        {
            _begun = true;
            if (InIntro)
            {
                _time = 0f;
                _stage = 0;
                _game.Ui.Tutorial.ShowSkip(true);
                return;
            }
            _sim.Tutorial.ResumeAfterLoad();
            if (!_sim.Tutorial.IsActive) _game.World.Byte.Say(L.Get(_game.JustLoaded ? "byte.back" : "byte.hello"), ByteMood.Joy, 3.6f, 1);
        }

        private void Skip()
        {
            if (InIntro) { FinishIntro(); return; }
            // Кнопка остаётся на том же месте: второе нажатие сгоряча не должно отменить ещё и обучение.
            if (_sinceIntro < 0.8f) return;
            _sim.Tutorial.Skip();
        }

        public void Tick(float dt)
        {
            float speed = dt * 2.6f;
            bool moving = _top != _wantTop || _bottom != _wantBottom || _goal != _wantGoal || _action != _wantAction;
            _top = Mathf.MoveTowards(_top, _wantTop, speed);
            _bottom = Mathf.MoveTowards(_bottom, _wantBottom, speed);
            _goal = Mathf.MoveTowards(_goal, _wantGoal, speed);
            _action = Mathf.MoveTowards(_action, _wantAction, speed);
            if (moving) Apply();
            if (!_begun) return;
            if (InIntro) { TickIntro(dt); return; }
            _sinceIntro += dt;
            if (_sim.Tutorial.IsActive) TickHints(dt);
        }

        private void Apply() { _game.Ui.Hud.Reveal(_top, _bottom, _goal, _action); }

        private void Reveal(bool top, bool bottom, bool goal, bool action)
        {
            _wantTop = top ? 1f : 0f;
            _wantBottom = bottom ? 1f : 0f;
            _wantGoal = goal ? 1f : 0f;
            _wantAction = action ? 1f : 0f;
        }

        // Заставка -----------------------------------------------------------------------

        private void TickIntro(float dt)
        {
            _time += dt;
            ShopView world = _game.World;
            Transform t = _box.Transform;
            _shake = Mathf.Max(0f, _shake - dt * 2.4f);
            t.localRotation = Quaternion.Euler(Mathf.Sin(_time * 41f) * 6f * _shake, 215f + Mathf.Sin(_time * 53f) * 5f * _shake, Mathf.Sin(_time * 47f) * 7f * _shake);
            t.localPosition = BoxPlace + Vector3.up * (Mathf.Abs(Mathf.Sin(_time * 21f)) * 0.10f * _shake);
            switch (_stage)
            {
                case 0:
                    // Темнота, в коробке кто-то шуршит.
                    if (_time > 0.35f) { Rattle(0.6f); _stage++; }
                    break;
                case 1:
                    if (_time > 0.95f)
                    {
                        AudioManager.Play("lamp");
                        world.Flicker(0.75f);
                        Tween.Run(world.Root, 21, 0.8f, Ease.InOut, k => world.LampPower = k);
                        _stage++;
                    }
                    break;
                case 2:
                    if (_time > 1.75f) { Rattle(0.9f); _stage++; }
                    break;
                case 3:
                    if (_time > 2.35f) { Rattle(1.25f); _stage++; }
                    break;
                case 4:
                    if (_time <= 2.85f) break;
                    OpenBox();
                    _stage++;
                    break;
                case 5:
                    if (_time <= 3.35f) break;
                    world.Byte.Say(L.Get("byte.intro"), ByteMood.Joy, 2.6f, 2);
                    world.CelebrateSign();
                    _stage++;
                    break;
                case 6:
                    if (_time > 5.3f) FinishIntro();
                    break;
            }
        }

        private void Rattle(float power)
        {
            _shake = power;
            AudioManager.PlayRare("box", 0.1f, 0.35f + power * 0.3f);
            if (power > 0.8f) FxSystem.Dust(BoxPlace, 6, 0.4f);
        }

        /// <summary>Крышка распахивается, Байт вылетает вверх.</summary>
        private void OpenBox()
        {
            ShopView world = _game.World;
            Vector3 top = BoxPlace + Vector3.up * 0.75f;
            AudioManager.Play("pop", 1f, 0.8f);
            AudioManager.Play("byte_happy", 0.8f);
            Haptics.Medium();
            FxSystem.Dust(top, 12, 0.3f);
            FxSystem.Confetti(top, 46);
            FxSystem.Sparkle(top, new Color32(150, 255, 130, 255), 16, 0.4f);
            ModelInstance box = _box;
            Tween.Run(box.Root, 2, 0.45f, Ease.OutBack, k => OpenFlaps(box, k));
            world.Byte.Teleport(BoxPlace + Vector3.up * 0.15f);
            world.Byte.SetVisible(true);
            Transform rig = world.Byte.Rig.Transform;
            Tween.Run(rig, 9, 0.3f, Ease.OutBack, k => rig.localScale = Vector3.one * (0.3f + 0.7f * k));
            world.Byte.GuideTo(new Vector3(2.25f, 1.75f, 1.85f), new Vector3(0f, 1f, 0f));
        }

        private static void OpenFlaps(ModelInstance box, float k)
        {
            float a = 118f * k;
            box.Bone("flapL").localRotation = Quaternion.Euler(0f, 0f, a);
            box.Bone("flapR").localRotation = Quaternion.Euler(0f, 0f, -a);
            box.Bone("flapF").localRotation = Quaternion.Euler(a, 0f, 0f);
            box.Bone("flapB").localRotation = Quaternion.Euler(-a, 0f, 0f);
        }

        private void FinishIntro()
        {
            if (!InIntro) return;
            InIntro = false;
            _sinceIntro = 0f;
            ShopView world = _game.World;
            Tween.Kill(world.Root, 21);
            world.LampPower = 1f;
            if (!world.Byte.Visible)
            {
                world.Byte.Teleport(BoxPlace + Vector3.up * 0.9f);
                world.Byte.SetVisible(true);
            }
            world.Byte.Rig.Transform.localScale = Vector3.one;
            if (_box != null)
            {
                GameObject root = _box.Root;
                Transform t = _box.Transform;
                _box = null;
                FxSystem.Dust(BoxPlace, 14, 0.5f);
                Tween.Run(t, 1, 0.25f, Ease.InCubic, k => t.localScale = Vector3.one * (1.5f * (1f - k) + 0.001f)).Then(() => Object.Destroy(root));
            }
            _game.Camera.GoHome();
            _sim.Tutorial.CompleteIntro();
            _game.Ui.Tutorial.ShowSkip(_sim.Tutorial.IsActive);
        }

        // Шаги обучения --------------------------------------------------------------------

        private void OnStep(TutorialStep step)
        {
            _sinceAction = 0f;
            _reminding = false;
            _costShown = false;
            TutorialOverlay overlay = _game.Ui.Tutorial;
            overlay.ShowSkip(step != TutorialStep.Finished);
            ByteAssistant b = _game.World.Byte;
            switch (step)
            {
                case TutorialStep.StockShelf:
                    Reveal(true, false, false, false);
                    overlay.SetTask("tutorial.stock", "box", Number(1));
                    b.GuideTo(BesideShelf, _game.World.Shelves[0].Position);
                    b.Say(L.Get("byte.tutorial.stock"), ByteMood.Surprise, 4.2f, 2);
                    break;
                case TutorialStep.ServeFirst:
                    Reveal(true, false, false, true);
                    overlay.SetTask("tutorial.serve", "register", Number(2));
                    b.GuideTo(new Vector3(2.5f, 1.3f, 0.7f), _game.World.Checkout.Position);
                    b.Say(L.Get("byte.tutorial.serve"), ByteMood.Joy, 4.2f, 2);
                    break;
                case TutorialStep.UpgradeShelf:
                    Reveal(true, false, false, true);
                    overlay.SetTask("tutorial.upgrade", "shelf_1", Number(3));
                    b.GuideTo(BesideShelf, _game.World.Shelves[0].Position);
                    b.Say(L.Get("byte.tutorial.upgrade"), ByteMood.Rich, 4.2f, 2);
                    break;
                case TutorialStep.Combo:
                    Reveal(true, false, false, true);
                    overlay.SetTask("tutorial.combo", "flame", Number(4));
                    b.GuideTo(new Vector3(2.5f, 1.3f, 0.7f), _game.World.Checkout.Position);
                    b.Say(L.Get("byte.tutorial.combo"), ByteMood.Turbo, 4.2f, 2);
                    break;
                case TutorialStep.HireCashier:
                    Reveal(true, true, false, true);
                    ShowHireTask();
                    b.GuideTo(new Vector3(4.0f, 1.45f, 0.2f), _game.World.Staff[0].Position);
                    b.Say(L.Get("byte.tutorial.hire"), ByteMood.Suspicious, 4.6f, 2);
                    break;
                case TutorialStep.Finished:
                    Reveal(true, true, true, true);
                    overlay.SetTask(null, null, null);
                    overlay.PointNowhere();
                    b.GoHome();
                    break;
            }
        }

        private static string Number(int step) { return L.Get("tutorial.step", step, StepCount); }

        private void ShowHireTask()
        {
            double cost = _sim.Employees.All[0].Def.hireCost;
            bool ready = _sim.Wallet.CanAfford(cost);
            if (_costShown == ready && _sinceAction > 0.01f) return;
            _costShown = ready;
            _game.Ui.Tutorial.SetTask(ready ? "tutorial.hire" : "tutorial.earn", "employee_octavia", Number(5), ready ? null : L.Num(cost));
        }

        private void OnFinished(int crystals)
        {
            _game.World.CelebrateSign();
            FxSystem.Confetti(new Vector3(3.5f, 2.6f, 3.5f), 80);
            if (crystals > 0) Tween.After(_game, 1.6f, () => { if (_game.Ui != null) _game.Ui.LevelUp.ShowGift(crystals); });
            _game.World.Byte.Say(L.Get("byte.tutorial.done"), ByteMood.Proud, 4f, 2);
        }

        /// <summary>Игрок действует — напоминание больше не нужно.</summary>
        private void OnAction()
        {
            _sinceAction = 0f;
            if (!_reminding) return;
            _reminding = false;
            _game.World.Byte.Hush();
        }

        /// <summary>Рука показывает на то, что нужно нажать прямо сейчас.</summary>
        private void TickHints(float dt)
        {
            _sinceAction += dt;
            UIManager ui = _game.Ui;
            TutorialOverlay overlay = ui.Tutorial;
            if (_sim.Tutorial.Step == TutorialStep.HireCashier) ShowHireTask();
            switch (_sim.Tutorial.Target)
            {
                case TutorialTarget.Shelf:
                    if (ui.Opened != SheetKind.None) { overlay.PointNowhere(); break; }
                    RectTransform box = ui.Badges.ActionRect(0);
                    if (box.gameObject.activeInHierarchy) overlay.PointAt(box);
                    else overlay.PointAt(_game.World.Shelves[0].FrontPoint, 90f);
                    break;
                case TutorialTarget.Checkout:
                    if (ui.Opened != SheetKind.None) overlay.PointNowhere(); else overlay.PointAt(ui.Hud.ScanRect);
                    break;
                case TutorialTarget.ShelfUpgrade:
                    if (ui.Opened == SheetKind.None) overlay.PointAt(ui.Badges.UpgradeRect(0));
                    else if (ui.Opened == SheetKind.Shelf) overlay.PointAt(((ShelfSheet)ui.Get(SheetKind.Shelf)).UpgradeRect);
                    else overlay.PointNowhere();
                    break;
                case TutorialTarget.Staff:
                    if (ui.Opened == SheetKind.Staff) overlay.PointAt(((StaffSheet)ui.Get(SheetKind.Staff)).BuyRect);
                    else overlay.PointAt(ui.Hud.TabRect(SheetKind.Staff));
                    break;
                default:
                    overlay.PointNowhere();
                    break;
            }
            // Игрок задумался — Байт повторяет подсказку.
            if (_sinceAction < 11f || _sim.Tutorial.Target == TutorialTarget.None || _game.World.Byte.Talking) return;
            _sinceAction = 1f;
            _reminding = true;
            _game.World.Byte.Say(L.Get(Reminder(_sim.Tutorial.Target)), ByteMood.Suspicious, 3.4f, 2);
        }

        private static string Reminder(TutorialTarget target)
        {
            switch (target)
            {
                case TutorialTarget.Shelf: return "byte.remind.shelf";
                case TutorialTarget.Checkout: return "byte.remind.checkout";
                case TutorialTarget.ShelfUpgrade: return "byte.remind.upgrade";
                default: return "byte.remind.staff";
            }
        }
    }
}
