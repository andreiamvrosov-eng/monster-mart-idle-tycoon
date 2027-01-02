using System;
using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Точка сборки игры: загрузка, связь ядра со сценой и интерфейсом, действия игрока, автосохранение.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameManager : MonoBehaviour
    {
#if MM_DEVELOPER
        private const string Edition = "developer";
#else
        private const string Edition = "release";
#endif
        private const float SaveSoon = 1.2f;

        private SplashScreen _splash;
        private SaveManager _saves;
        private TutorialDirector _director;
        private GameFeedback _feedback;
        private EventFeedback _events;
        private NetworkLink _link;
        private Transform _session;
        private int _loading;
        private float _autosave, _saveSoon = -1f;
        private bool _reset, _reload, _begun;
        private DateTime _savedAt;
        private LoadOutcome _outcome;

        public static GameManager Instance { get; private set; }

        public GameSettings Settings { get; private set; }
        public AudioManager Audio { get; private set; }
        public PerformanceManager Performance { get; private set; }
        public GameSimulation Sim { get; private set; }
        public CameraController Camera { get; private set; }
        public CameraDirector Lens { get; private set; }
        public ShopView World { get; private set; }
        public UIManager Ui { get; private set; }
        public CloudSyncManager Cloud { get; private set; }

        /// <summary>Игра загружена и показана.</summary>
        public bool Ready { get { return _loading > 4; } }

        /// <summary>Идёт заставка: касания мира не действуют.</summary>
        public bool InIntro { get { return _splash != null || _director == null || _director.InIntro; } }

        /// <summary>Прогресс загружен из сохранения (а не начат заново).</summary>
        public bool JustLoaded { get { return _outcome == LoadOutcome.Loaded || _outcome == LoadOutcome.RestoredFromBackup; } }

        /// <summary>Секунд с последнего сохранения; -1 — ещё не сохранялись.</summary>
        public double SecondsSinceSave { get { return _savedAt == default(DateTime) ? -1d : Math.Max(0d, (DateTime.UtcNow - _savedAt).TotalSeconds); } }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            UnityEngine.Input.multiTouchEnabled = true;
            Settings = GameSettings.Load();
            Haptics.Enabled = Settings.Vibration;
            Performance = new PerformanceManager(Settings);
            L.Load(Settings.Language);
            Audio = new AudioManager(transform, Settings);
            Settings.Changed += OnSettings;
            var files = new FileSaveStorage(System.IO.Path.Combine(Application.persistentDataPath, "saves", Edition));
            _saves = new SaveManager(files, Edition, () => DateTime.UtcNow);
            Cloud = new CloudSyncManager(files, _saves, () => Sim);
            Cloud.Replaced += () => _reset = _reload = true;
            Cloud.Changed += OnCloud;
            _splash = new SplashScreen(transform);
        }

        private void OnDestroy()
        {
            if (_link != null) _link.Dispose();
            if (Instance == this) Instance = null;
        }

        /// <summary>Играли на двух устройствах: спросить, с каким прогрессом продолжать, когда игрок освободится.</summary>
        private void OnCloud()
        {
            if (Cloud.State == CloudState.Conflict && _events != null) _events.Later(() => Ui.Cloud.OpenChoice());
        }

        private void OnSettings()
        {
            Haptics.Enabled = Settings.Vibration;
            Prop.SetShadows(Settings.Shadows);
            if (World != null) World.SetShadows(Settings.Shadows);
        }

        // Загрузка --------------------------------------------------------------------------

        /// <summary>Загрузка разбита на кадры, чтобы заставка не замирала.</summary>
        private void LoadStep()
        {
            switch (_loading++)
            {
                case 0: break;
                case 1: CreateSimulation(true); break;
                case 2:
                    _session = new GameObject("Session").transform;
                    _session.SetParent(transform, false);
                    Camera = new CameraController(_session, Settings);
                    World = new ShopView(Sim, Settings, _session);
                    OnSettings();
                    break;
                case 3: Ui = new UIManager(this, _session); break;
                case 4:
                    _feedback = new GameFeedback(this);
                    _events = new EventFeedback(this);
                    _feedback.Later = _events.Later;
                    _link = new NetworkLink(Sim);
                    _director = new TutorialDirector(this);
                    Lens = new CameraDirector(this);
                    WarmUp();
                    World.Tick(0.01f, Camera.Transform);
                    break;
            }
        }

        /// <summary>Модели самых частых гостей готовятся заранее, чтобы их появление не вызывало рывка.</summary>
        private void WarmUp()
        {
            int left = 10;
            foreach (CustomerDefinition c in Sim.Database.customers)
            {
                if (left <= 0) return;
                if (c.requiredShopLevel > Sim.Building.ShopLevel || (int)c.rarity > (int)Rarity.Uncommon) continue;
                World.Pool.Warm(CharacterModels.Of(c), c.id == "zombie" ? 2 : 1);
                left--;
            }
        }

        private void CreateSimulation(bool load)
        {
            Sim = NewSimulation();
            _outcome = load ? _saves.Load(Sim) : LoadOutcome.NewGame;
            if (JustLoaded)
            {
                _savedAt = _saves.LastSavedUtc;
                return;
            }
            // После неудачной загрузки в симуляции могли остаться обрывки — начинаем с чистой.
            if (_outcome == LoadOutcome.Corrupted) Sim = NewSimulation();
            Sim.StartNew(true);
        }

        private static GameSimulation NewSimulation() { return new GameSimulation(GameDatabaseAsset.LoadDatabase(), (ulong)DateTime.UtcNow.Ticks); }

        private void Begin()
        {
            _begun = true;
            _director.Begin();
            _events.OnReturn();
            if (_outcome == LoadOutcome.RestoredFromBackup) Ui.Toasts.Show("shield", L.Get("ui.save.restored"), L.Get("ui.save.restored_text"), UiTheme.Teal, 5f);
            if (_outcome == LoadOutcome.Corrupted) Ui.Toasts.Show("info", L.Get("ui.save.corrupted"), L.Get("ui.save.corrupted_text"), UiTheme.Red, 6f);
        }

        // Кадр ------------------------------------------------------------------------------

        private void Update()
        {
            float real = Time.unscaledDeltaTime, dt = Mathf.Min(real, 0.1f);
            Performance.Tick(real);
            Audio.Tick(dt);
            if (!Ready)
            {
                LoadStep();
                if (_splash != null) _splash.Tick(Mathf.Min(dt, 0.05f), false);
                return;
            }
            if (_reset)
            {
                RestartSession();
                return;
            }
            if (_splash != null && _splash.Tick(Mathf.Min(dt, 0.05f), true)) _splash = null;
            if (!_begun && (_splash == null || _splash.Leaving)) Begin();
            if (_begun)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) OnBack();
                if (!Ui.Photo.Still) Sim.Tick(Mathf.Min(real, 0.5f));
                _link.Tick(real);
                Cloud.Tick(real, Sim.Network.IsOnline);
            }
            _director.Tick(dt);
            Lens.Tick();
            Tween.Tick(dt);
            Camera.Tick(dt);
            if (!Ui.Photo.Frozen) World.Tick(dt, Camera.Transform);
            _feedback.Tick(dt);
            _events.Tick(dt);
            if (_begun) Audio.SetWorld(Sim.Worlds.Definition.id);
            Ui.Tick(dt);
            if (_begun) TickSave(real);
        }

        private void OnBack()
        {
            if (_splash != null || Ui.Back()) return;
            Ui.Confirm.Ask("logo", L.Get("ui.quit.title"), L.Get("ui.quit.text"), L.Get("ui.quit.yes"), false, 0f, () =>
            {
                SaveNow();
                Application.Quit();
            });
        }

        // Действия игрока -------------------------------------------------------------------

        /// <summary>Нажатие на кассу; null — большая кнопка: работает касса, где нужнее всего.</summary>
        public void TapRegister(CheckoutStation station)
        {
            if (InIntro) return;
            World.Byte.NoticePlayer();
            if (station != null) Sim.Checkouts.Tap(station); else Sim.Checkouts.Tap();
        }

        /// <summary>Большая кнопка: пробить товар, а если пробивать некому — пополнить пустую полку или позвать гостей.</summary>
        public void TapAction()
        {
            ShelfState empty = InIntro || Sim.Tutorial.IsActive || Sim.Checkouts.HasWork ? null : Sim.Building.EmptyShelf();
            if (empty == null)
            {
                TapRegister(null);
                return;
            }
            World.Byte.NoticePlayer();
            Sim.Building.Restock(empty);
            Haptics.Medium();
            AudioManager.Play("pop", 0.6f);
        }

        /// <summary>Нажатие на полку: пополнить, если есть чем, иначе открыть её панель.</summary>
        public void TapShelf(ShelfController shelf, bool isLong)
        {
            ShelfState s = shelf.State;
            World.Byte.NoticePlayer();
            if (!s.Built)
            {
                BuildShelf(shelf);
                return;
            }
            if (!isLong && s.Missing > 0 && s.Product.Stored > 0)
            {
                Sim.Building.Restock(s);
                Haptics.Medium();
                AudioManager.Play("pop", 0.6f);
                return;
            }
            // Во время обучения лишние панели только сбивают с толку.
            if (Sim.Tutorial.IsActive && Sim.Tutorial.Step < TutorialStep.UpgradeShelf) { shelf.Bump(); return; }
            if (!isLong && s.Stock == 0 && s.Product.Stored == 0 && Sim.Inventory.IncomingOf(s.Product) == 0)
            {
                Ui.Open(SheetKind.Goods);
                ((GoodsSheet)Ui.Get(SheetKind.Goods)).Focus(s.Product);
                return;
            }
            shelf.Bump();
            Ui.OpenShelf(s);
        }

        private void BuildShelf(ShelfController shelf)
        {
            BuyResult result = Sim.Building.BuyShelf(shelf.State);
            if (result == BuyResult.Ok) return;
            ShelfSlotDefinition slot = Sim.Building.SlotOf(shelf.State);
            AudioManager.Play("error");
            if (result == BuyResult.NeedShopLevel) Ui.Toasts.Hint("lock", L.Get("ui.need_shop", slot.requiredShopLevel));
            else Ui.Toasts.Hint("coin", L.Get("ui.need_coins"));
        }

        /// <summary>Нажатие на место для новой кассы.</summary>
        public void BuildCheckout(CheckoutController checkout)
        {
            BuyResult result = Sim.Checkouts.Buy(checkout.Station);
            if (result == BuyResult.Ok) return;
            AudioManager.Play("error");
            if (result == BuyResult.NeedShopLevel) Ui.Toasts.Hint("lock", L.Get("ui.need_shop", Sim.Checkouts.SlotOf(checkout.Station).requiredShopLevel));
            else Ui.Toasts.Hint("coin", L.Get("ui.need_coins"));
        }

        /// <summary>Стрелка над полкой: улучшить на один уровень.</summary>
        public void QuickUpgrade(ShelfState shelf)
        {
            World.Byte.NoticePlayer();
            if (Sim.Building.UpgradeShelf(shelf, BuyMode.One)) return;
            AudioManager.Play("error");
            Ui.Toasts.Hint("coin", L.Get("ui.need_coins"));
        }

        /// <summary>Улучшение куплено на панели.</summary>
        public void OnUpgraded(UpgradeCard card)
        {
            World.Byte.NoticePlayer();
            Haptics.Medium();
            AudioManager.Play("upgrade", 0.8f);
            if (card != null) card.Celebrate();
            MarkDirty();
        }

        public void ExplainOrder(OrderResult result)
        {
            if (result == OrderResult.NoSpace) Ui.Toasts.Hint("storage", L.Get("ui.no_space"));
            else if (result == OrderResult.NoMoney) Ui.Toasts.Hint("coin", L.Get("ui.need_coins"));
            else Ui.Toasts.Hint("lock", L.Get("ui.locked"));
        }

        public void SetLanguage(string code)
        {
            if (!L.Manager.SetLanguage(code)) return;
            Settings.Language = code;
            Settings.Apply();
            Ui.Relocalize();
        }

        // Сохранения ------------------------------------------------------------------------

        /// <summary>Произошло важное: сохранить в ближайшую секунду.</summary>
        public void MarkDirty() { if (_saveSoon < 0f) _saveSoon = SaveSoon; }

        private void TickSave(float dt)
        {
            _autosave += dt;
            if (_saveSoon >= 0f) _saveSoon -= dt;
            else if (_autosave < Sim.Config.save.autosaveSeconds) return;
            if (_saveSoon >= 0f) return;
            SaveNow();
        }

        public bool SaveNow()
        {
            _autosave = 0f;
            _saveSoon = -1f;
            // Прогресс уже взят из облака: прежняя игра не должна записаться поверх него.
            if (Sim == null || !Ready || _reload) return false;
            if (!_saves.TrySave(Sim))
            {
                Debug.LogError("Сохранение не удалось: " + _saves.LastError);
                return false;
            }
            _savedAt = DateTime.UtcNow;
            return true;
        }

        /// <summary>Свернули — сохраняем; вернулись — магазин работал без игрока, и время сервера пора узнать заново.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!_begun || !Ready) return;
            if (paused)
            {
                SaveNow();
                Reminders.OnLeave(Sim, Settings);
                return;
            }
            Reminders.Cancel();
            _link.OnReturn();
            if (Sim.Offline.Return()) _events.OnReturn();
        }
        private void OnApplicationQuit() { if (_begun) SaveNow(); }

        /// <summary>Полный сброс прогресса. Вызывается только после двойного подтверждения.</summary>
        public void ResetProgress() { _reset = true; }

        private void RestartSession()
        {
            if (!_reload) _saves.DeleteAll();
            _reset = false;
            _reload = false;
            _begun = false;
            Ui.Cloud.Dispose();
            _savedAt = default(DateTime);
            _saveSoon = -1f;
            _autosave = 0f;
            Tween.Clear();
            Destroy(_session.gameObject);
            Prop.ClearCache();
            ProductCluster.ClearCache();
            _director = null;
            Lens = null;
            _feedback = null;
            _events = null;
            if (_link != null) _link.Dispose();
            _link = null;
            Audio.SetTempo(1f);
            Audio.SetMood(1f);
            _splash = new SplashScreen(transform);
            _loading = 1;
            _outcome = LoadOutcome.NewGame;
        }
    }
}
