using MonsterMart.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MonsterMart.Game
{
    /// <summary>Касания мира: короткое — выбор, движение — сдвиг камеры, два пальца — масштаб, удержание кассы — серия.</summary>
    public sealed class TouchPad
    {
        private sealed class Receiver : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IBeginDragHandler, IEndDragHandler
        {
            public TouchPad Pad;
            public void OnPointerDown(PointerEventData e) { Pad.Down(e); }
            public void OnPointerUp(PointerEventData e) { Pad.Up(e); }
            public void OnBeginDrag(PointerEventData e) { Pad.StartDrag(e); }
            public void OnDrag(PointerEventData e) { Pad.Move(e); }
            public void OnEndDrag(PointerEventData e) { Pad.StopDrag(e); }
        }

        private readonly GameManager _game;
        private int _pointer = int.MinValue;
        private Vector2 _from;
        private float _held, _repeat, _pinch;
        private bool _dragging, _onCheckout, _longDone;
        private CheckoutStation _station;

        public TouchPad(GameManager game, Transform parent)
        {
            _game = game;
            UiTouchArea area = Ui.Area("TouchPad", parent).Stretch();
            area.gameObject.AddComponent<Receiver>().Pad = this;
        }

        private bool Ready { get { return !_game.InIntro; } }

        private void Down(PointerEventData e)
        {
            if (!Ready || _pointer != int.MinValue) return;
            _pointer = e.pointerId;
            _from = e.position;
            _held = 0f;
            _dragging = _longDone = false;
            _game.World.Byte.NoticePlayer();
            object found;
            // Касса срабатывает сразу при касании: серия нажатий должна ощущаться мгновенно.
            _onCheckout = Peek(e.position, false, out found) == WorldTarget.Checkout;
            if (!_onCheckout) return;
            _station = ((CheckoutController)found).Station;
            _game.TapRegister(_station);
            _repeat = 0.35f;
        }

        private WorldTarget Peek(Vector2 screen, bool act, out object found)
        {
            return _game.World.Pick(_game.Camera.Camera.ScreenPointToRay(screen), act, out found);
        }

        private void Up(PointerEventData e)
        {
            if (e.pointerId != _pointer) return;
            _pointer = int.MinValue;
            if (!Ready || _dragging || _onCheckout || _longDone || _pinch > 0f) { _onCheckout = false; return; }
            Select(e.position, false);
        }

        private void Select(Vector2 screen, bool isLong)
        {
            object found;
            WorldTarget target = Peek(screen, true, out found);
            UIManager ui = _game.Ui;
            switch (target)
            {
                case WorldTarget.Shelf:
                    _game.TapShelf((ShelfController)found, isLong);
                    break;
                case WorldTarget.BuildSpot:
                case WorldTarget.CheckoutSpot:
                    ui.Open(SheetKind.Build);
                    break;
                case WorldTarget.Decor: _game.World.Decor.Poke((DecorView.Item)found); break;
                case WorldTarget.Storage:
                    _game.World.Storage.Bump();
                    ui.Open(SheetKind.Goods);
                    break;
                case WorldTarget.Byte: _game.World.Byte.Poke(); break;
                case WorldTarget.Customer: ((CustomerView)found).Poke(); break;
                case WorldTarget.Employee:
                    ((EmployeeView)found).Poke();
                    break;
                case WorldTarget.Coin: Haptics.Medium(); break;
                case WorldTarget.None:
                    if (ui.Opened != SheetKind.None) ui.CloseSheet();
                    break;
            }
        }

        private void StartDrag(PointerEventData e)
        {
            if (!Ready || e.pointerId != _pointer || _onCheckout) return;
            _dragging = true;
            _game.Camera.BeginDrag();
        }

        private void Move(PointerEventData e)
        {
            if (!_dragging || e.pointerId != _pointer || Input.touchCount > 1) return;
            _game.Camera.Drag(e.delta, Time.unscaledDeltaTime);
        }

        private void StopDrag(PointerEventData e)
        {
            if (e.pointerId != _pointer && _pointer != int.MinValue) return;
            _dragging = false;
            _game.Camera.EndDrag();
        }

        public void Tick(float dt)
        {
            if (!Ready) return;
            if (_pointer != int.MinValue && !_dragging)
            {
                _held += dt;
                if (_onCheckout)
                {
                    _repeat -= dt;
                    if (_repeat <= 0f)
                    {
                        _repeat = 1f / _game.Sim.Config.clicker.holdTapsPerSecond;
                        _game.TapRegister(_station);
                    }
                }
                else if (!_longDone && _held > 0.5f && Input.touchCount < 2)
                {
                    _longDone = true;
                    Select(_from, true);
                }
            }
            Pinch();
            float wheel = Input.mouseScrollDelta.y;
            if (Mathf.Abs(wheel) > 0.01f && !_game.Ui.ModalOpen && _game.Ui.Opened == SheetKind.None) _game.Camera.Zoom(Mathf.Pow(0.9f, wheel), Input.mousePosition);
        }

        private void Pinch()
        {
            if (Input.touchCount != 2 || _game.Ui.ModalOpen) { _pinch = 0f; return; }
            Vector2 a = Input.GetTouch(0).position, b = Input.GetTouch(1).position;
            float distance = Mathf.Max(20f, Vector2.Distance(a, b));
            if (_pinch > 0f) _game.Camera.Zoom(_pinch / distance, (a + b) * 0.5f);
            _pinch = distance;
        }
    }
}
