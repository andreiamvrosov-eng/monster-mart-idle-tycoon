using System.Collections.Generic;
using MonsterMart.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MonsterMart.Game
{
    public enum SheetKind { None, Goods, Upgrades, Staff, Build, Shelf, Store, Worlds }

    /// <summary>Разделы магазина в том порядке, в котором они идут на экране.</summary>
    public enum StorePage { News, Vip, Multipliers, Bundles, Crystals, ByteLooks, Decoration, Checkouts, Limited, Free, Ads, Codes }

    /// <summary>Слой интерфейса: холст с безопасной областью внутри.</summary>
    public sealed class UiLayer
    {
        public readonly Canvas Canvas;
        public readonly CanvasScaler Scaler;
        /// <summary>Вся площадь экрана.</summary>
        public readonly RectTransform Full;
        /// <summary>Область без вырезов и скруглений экрана.</summary>
        public readonly RectTransform Safe;

        public UiLayer(string name, Transform parent, int order, bool touch)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5;
            go.transform.SetParent(parent, false);
            Canvas = go.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = order;
            Canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.TexCoord2;
            Scaler = go.AddComponent<CanvasScaler>();
            Scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            Scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            if (touch) go.AddComponent<GraphicRaycaster>();
            Full = (RectTransform)go.transform;
            Safe = Ui.Node("Safe", Full).Stretch();
        }

        public void Fit(float scale)
        {
            float w = Screen.width, h = Mathf.Max(1, Screen.height);
            // На обычных телефонах интерфейс подстраивается по ширине, на планшетах — по высоте.
            bool tablet = h / w < 1.6f;
            Scaler.referenceResolution = new Vector2(1080f, 1920f) / scale;
            Scaler.matchWidthOrHeight = tablet ? 1f : 0f;
            Rect safe = Screen.safeArea;
            Safe.anchorMin = new Vector2(safe.xMin / w, safe.yMin / h);
            Safe.anchorMax = new Vector2(safe.xMax / w, safe.yMax / h);
            Safe.offsetMin = Safe.offsetMax = Vector2.zero;
        }

        /// <summary>Точка экрана в координатах холста (от левого нижнего угла).</summary>
        public Vector2 FromScreen(Vector2 screen)
        {
            float k = Canvas.scaleFactor;
            return k > 0f ? screen / k : screen;
        }

        public Vector2 Size { get { return Full.rect.size; } }
    }

    /// <summary>Создаёт и связывает все экраны. Правил игры здесь нет: только показ и передача действий ядру.</summary>
    public sealed class UIManager
    {
        private readonly GameManager _game;
        private readonly List<UiLayer> _layers = new List<UiLayer>();
        private readonly Dictionary<SheetKind, Sheet> _sheets = new Dictionary<SheetKind, Sheet>();
        private readonly List<Modal> _modals = new List<Modal>();
        private Rect _safe;
        private int _width, _height;
        private float _scale;
        private bool _photo, _hidden;

        public readonly UiLayer WorldLayer, HudLayer, SheetLayer, EffectLayer, ModalLayer, TopLayer;
        public readonly TouchPad Pad;
        public readonly HudView Hud;
        public readonly WorldBadges Badges;
        public readonly FloatingTexts Floats;
        public readonly SpeechBubble Bubble;
        public readonly Toasts Toasts;
        public readonly CoinFlight Flight;
        public readonly TutorialOverlay Tutorial;
        public readonly SettingsModal Settings;
        public readonly PrivacyModal Privacy;
        public readonly ConfirmModal Confirm;
        public readonly LevelUpModal LevelUp;
        public readonly ProfileModal Profile;
        public readonly RewardModal Reward;
        public readonly DailyModal Daily;
        public readonly RoadModal Road;
        public readonly SeasonModal Season;
        public readonly QuestsModal Quests;
        public readonly AchievementsModal Achievements;
        public readonly CollectionModal Collection;
        public readonly GuestCardModal GuestCard;
        public readonly OfflineModal Offline;
        public readonly PrestigeModal Prestige;
        public readonly BonusModal Bonus;
        public readonly ProductModal Product;
        public readonly EventsModal Events;
        public readonly WiresModal Wires;
        public readonly CodesModal Codes;
        public readonly LookModal Look;
        public readonly SetModal Set;
        public readonly HouseAdModal HouseAd;
        public readonly WorkplaceModal Workplace;
        public readonly DecorModal DecorCard;
        public readonly CloudModal Cloud;
        public readonly TryOnBar TryOn;
        public readonly FurnitureEditor Furniture;
        public readonly PortalCurtain Portal;
        private readonly PhotoFrame _photoFrame;

        public UIManager(GameManager game, Transform parent)
        {
            _game = game;
            var root = new GameObject("UI").transform;
            root.SetParent(parent, false);
            if (EventSystem.current == null)
            {
                var events = new GameObject("EventSystem");
                events.transform.SetParent(root, false);
                events.AddComponent<EventSystem>().pixelDragThreshold = Mathf.Max(10, Mathf.RoundToInt(Screen.dpi * 0.07f));
                events.AddComponent<StandaloneInputModule>();
            }
            WorldLayer = Layer(root, "World", 5, true);
            HudLayer = Layer(root, "Hud", 10, true);
            SheetLayer = Layer(root, "Sheets", 20, true);
            EffectLayer = Layer(root, "Effects", 30, false);
            ModalLayer = Layer(root, "Modals", 40, true);
            TopLayer = Layer(root, "Top", 50, true);
            Fit(true);

            Pad = new TouchPad(game, WorldLayer.Full);
            Badges = new WorldBadges(game, WorldLayer);
            Floats = new FloatingTexts(game, WorldLayer);
            Bubble = new SpeechBubble(game, HudLayer);
            Hud = new HudView(game, HudLayer);
            Add(new GoodsSheet(game, SheetLayer));
            Add(new UpgradesSheet(game, SheetLayer));
            Add(new StaffSheet(game, SheetLayer));
            Add(new BuildSheet(game, SheetLayer));
            Add(new ShelfSheet(game, SheetLayer));
            Add(new StoreSheet(game, SheetLayer));
            Add(new WorldsSheet(game, SheetLayer));
            Tutorial = new TutorialOverlay(game, EffectLayer, TopLayer);
            Toasts = new Toasts(EffectLayer);
            Flight = new CoinFlight(EffectLayer);
            _modals.Add(Profile = new ProfileModal(game, ModalLayer));
            _modals.Add(Settings = new SettingsModal(game, ModalLayer));
            _modals.Add(Privacy = new PrivacyModal(game, ModalLayer));
            _modals.Add(Cloud = new CloudModal(game, ModalLayer));
            _modals.Add(Quests = new QuestsModal(game, ModalLayer));
            _modals.Add(Achievements = new AchievementsModal(game, ModalLayer));
            _modals.Add(Collection = new CollectionModal(game, ModalLayer));
            _modals.Add(GuestCard = new GuestCardModal(game, ModalLayer));
            _modals.Add(Daily = new DailyModal(game, ModalLayer));
            _modals.Add(Road = new RoadModal(game, ModalLayer));
            _modals.Add(Season = new SeasonModal(game, ModalLayer));
            _modals.Add(Events = new EventsModal(game, ModalLayer));
            _modals.Add(Wires = new WiresModal(game, ModalLayer));
            _modals.Add(Bonus = new BonusModal(game, ModalLayer));
            _modals.Add(Prestige = new PrestigeModal(game, ModalLayer));
            _modals.Add(Offline = new OfflineModal(game, ModalLayer));
            _modals.Add(Product = new ProductModal(game, ModalLayer));
            _modals.Add(Workplace = new WorkplaceModal(game, ModalLayer));
            _modals.Add(DecorCard = new DecorModal(game, ModalLayer));
            _modals.Add(Codes = new CodesModal(game, ModalLayer));
            _modals.Add(Set = new SetModal(game, ModalLayer));
            _modals.Add(Look = new LookModal(game, ModalLayer));
            _modals.Add(HouseAd = new HouseAdModal(game, ModalLayer));
            _modals.Add(Reward = new RewardModal(game, ModalLayer));
            _modals.Add(LevelUp = new LevelUpModal(game, ModalLayer));
            _modals.Add(Confirm = new ConfirmModal(game, ModalLayer));
            TryOn = new TryOnBar(game, TopLayer);
            Furniture = new FurnitureEditor(game, TopLayer);
            _photoFrame = new PhotoFrame(game, TopLayer);
            Portal = new PortalCurtain(TopLayer);
        }

        private UiLayer Layer(Transform root, string name, int order, bool touch)
        {
            var layer = new UiLayer(name, root, order, touch);
            _layers.Add(layer);
            return layer;
        }

        private void Add(Sheet sheet) { _sheets[sheet.Kind] = sheet; }

        public SheetKind Opened { get; private set; }
        public Sheet OpenedSheet { get { return Opened == SheetKind.None ? null : _sheets[Opened]; } }
        public bool PhotoMode { get { return _photo; } }

        public bool ModalOpen
        {
            get
            {
                for (int i = 0; i < _modals.Count; i++) if (_modals[i].Visible) return true;
                return false;
            }
        }

        public Sheet Get(SheetKind kind) { return _sheets[kind]; }

        /// <summary>Открыть панель; повторное нажатие на ту же вкладку закрывает её.</summary>
        public void Toggle(SheetKind kind)
        {
            if (Opened == kind) CloseSheet(); else Open(kind);
        }

        public void Open(SheetKind kind)
        {
            if (Opened == kind) { _sheets[kind].Refresh(); return; }
            bool swap = Opened != SheetKind.None;
            if (swap) _sheets[Opened].Hide(true);
            Opened = kind;
            _sheets[kind].Show(swap);
            AudioManager.Play("panel_open", 0.7f);
            Hud.OnSheet(kind);
            _game.Camera.SetCover(_sheets[kind].Cover);
        }

        public void OpenShelf(ShelfState shelf)
        {
            ((ShelfSheet)_sheets[SheetKind.Shelf]).Target(shelf);
            Open(SheetKind.Shelf);
            _game.Camera.LookAt(shelf.Place.Center);
        }

        public void CloseSheet()
        {
            if (Opened == SheetKind.None) return;
            _sheets[Opened].Hide(false);
            Opened = SheetKind.None;
            AudioManager.Play("panel_close", 0.6f);
            Hud.OnSheet(SheetKind.None);
            _game.Camera.SetCover(0f);
            _game.Camera.GoHome();
        }

        /// <summary>Открыть магазин на нужном разделе.</summary>
        public void OpenStore(StorePage page)
        {
            CloseModals();
            Open(SheetKind.Store);
            ((StoreSheet)_sheets[SheetKind.Store]).Go(page);
        }

        /// <summary>Закрыть все окна: действие переносит игрока в магазин или на карту.</summary>
        public void CloseModals()
        {
            for (int i = 0; i < _modals.Count; i++) if (_modals[i].Visible) _modals[i].Close();
        }

        /// <summary>Кнопки главного экрана не нужны во время примерки и расстановки мебели.</summary>
        public void SetHudVisible(bool visible)
        {
            _hidden = !visible;
            Ui.Show(HudLayer.Canvas, visible);
            Badges.SetVisible(visible);
        }

        /// <summary>Идёт примерка, расстановка мебели или съёмка: игра не показывает окна сама.</summary>
        public bool Busy { get { return _photo || _hidden || TryOn.Active || Furniture.Active || Portal.Playing; } }

        /// <summary>Спрятать интерфейс ради красивого снимка экрана.</summary>
        public void SetPhotoMode(bool on)
        {
            if (_photo == on) return;
            _photo = on;
            if (on) { CloseSheet(); AudioManager.Play("shutter"); }
            Ui.Show(HudLayer.Canvas, !on);
            Badges.SetVisible(!on);
            Floats.SetVisible(!on);
            Ui.Show(EffectLayer.Canvas, !on);
            _photoFrame.Show(on);
        }

        /// <summary>Кнопка «Назад»: закрывает верхнее окно. false — закрывать нечего.</summary>
        public bool Back()
        {
            if (_photo) { SetPhotoMode(false); return true; }
            Modal top = null;
            for (int i = 0; i < _modals.Count; i++)
                if (_modals[i].Active && (top == null || _modals[i].Order > top.Order)) top = _modals[i];
            if (top != null) { top.Close(); return true; }
            if (TryOn.Active) { TryOn.End(); return true; }
            if (Furniture.Active) { Furniture.End(); return true; }
            if (Opened == SheetKind.None) return false;
            CloseSheet();
            return true;
        }

        private void Fit(bool force)
        {
            Rect safe = Screen.safeArea;
            if (!force && safe == _safe && _width == Screen.width && _height == Screen.height && Mathf.Approximately(_scale, _game.Settings.UiScale)) return;
            _safe = safe;
            _width = Screen.width;
            _height = Screen.height;
            _scale = _game.Settings.UiScale;
            foreach (UiLayer layer in _layers) layer.Fit(_scale);
        }

        /// <summary>Перерисовать все подписи после смены языка.</summary>
        public void Relocalize()
        {
            Hud.Relocalize();
            foreach (Sheet s in _sheets.Values) s.Relocalize();
            foreach (Modal m in _modals) m.Relocalize();
            Tutorial.Relocalize();
        }

        public void Tick(float dt)
        {
            Fit(false);
            Pad.Tick(dt);
            Badges.Tick(dt);
            Floats.Tick(dt);
            Bubble.Tick(dt);
            Hud.Tick(dt);
            if (Opened != SheetKind.None) _sheets[Opened].Tick(dt);
            for (int i = 0; i < _modals.Count; i++) if (_modals[i].Visible) _modals[i].Tick(dt);
            Tutorial.Tick(dt);
            SheetKind sheet = Opened;
            Toasts.Top = sheet == SheetKind.None ? Toasts.Normal : Mathf.Min(Toasts.Normal, EffectLayer.Safe.rect.height * (1f - Get(sheet).Cover) - 142f);
            Toasts.Tick(dt);
            Flight.Tick(dt);
            Portal.Tick(dt);
        }
    }
}
