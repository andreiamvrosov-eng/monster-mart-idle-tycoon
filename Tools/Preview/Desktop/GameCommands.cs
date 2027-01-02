// Команды проверки, которые есть только на стенде: в коде игры таких возможностей нет.
using System;
using System.Globalization;
using System.Linq;
using MonsterMart.Core;
using MonsterMart.Game;

namespace MonsterMart.Preview
{
    internal static class GameCommands
    {
        private static GameManager Game => GameManager.Instance ?? throw new Exception("игра ещё не запущена");
        private static GameSimulation Sim => Game.Sim;
        private static double N(string s) => double.Parse(s, CultureInfo.InvariantCulture);

        public static void Run(string[] c)
        {
            switch (c[0])
            {
                case "coins": Sim.Wallet.AddCoins(N(c[1])); break;
                case "purse": Sim.Wallet.TrySpendCoins(Sim.Wallet.Coins); Sim.Wallet.AddCoins(N(c[1])); break;
                case "crystals": Sim.Wallet.AddCrystals((int)N(c[1])); break;
                case "xp": Sim.Experience.Add(N(c[1]), "стенд"); break;
                case "skip": if (Sim.Tutorial.Step == TutorialStep.Intro) Sim.Tutorial.CompleteIntro(); Sim.Tutorial.Skip(); break;
                case "tutorial": Expect(Sim.Tutorial.Step.ToString() == c[1], "шаг обучения " + Sim.Tutorial.Step + ", ожидался " + c[1]); break;
                case "shop":
                    while (Sim.Building.ShopLevel < (int)N(c[1])) { Sim.Wallet.AddCoins(Sim.Building.NextShopLevel.cost); Sim.Building.UpgradeShop(); }
                    break;
                case "shelves":
                    foreach (ShelfState s in Sim.Building.Shelves) if (!s.Built) { Sim.Wallet.AddCoins(Sim.Building.SlotOf(s).cost); Sim.Building.BuyShelf(s); }
                    break;
                case "assign": Sim.Building.AssignProduct(Sim.Building.Shelves[(int)N(c[1])], Sim.Inventory.Get(c[2])); break;
                case "stock": foreach (ProductStock p in Sim.Inventory.Products) if (Sim.Inventory.IsUnlocked(p)) Sim.Inventory.Put(p, (int)N(c[1])); break;
                case "left": foreach (ProductStock p in Sim.Inventory.Products) if (Sim.Inventory.IsUnlocked(p)) p.Stored = (int)N(c[1]); break;
                case "fill": foreach (ShelfState s in Sim.Building.Shelves) if (s.Built) Sim.Building.Restock(s); break;
                case "shelfup": { ShelfState s = Sim.Building.Shelves[(int)N(c[1])]; for (int i = 0; i < (int)N(c[2]); i++) { Sim.Wallet.AddCoins(Sim.Building.QuoteShelf(s, BuyMode.One).Cost); Sim.Building.UpgradeShelf(s, BuyMode.One); } break; }
                case "upgrade":
                    {
                        UpgradeDefinition d = Sim.Database.Upgrade(c[1]); int target = Math.Min(d.maxLevel, (int)N(c[2]));
                        for (int guard = 0; Sim.Upgrades.Level(c[1]) < target && guard < 500; guard++) { Sim.Wallet.AddCoins(Sim.Upgrades.Quote(d, BuyMode.One).Cost); Sim.Upgrades.TryPurchase(d, BuyMode.One); }
                        break;
                    }
                case "hire":
                    // hire — кассир Октавия, hire all — все доступные, hire имя — один.
                    foreach (EmployeeState e in Sim.Employees.All)
                    {
                        if (e.Hired || (c.Length < 2 ? e != Sim.Employees.All[0] : c[1] != "all" && c[1] != e.Def.id)) continue;
                        if (e.Def.requiredShopLevel > Sim.Building.ShopLevel) continue;
                        Sim.Wallet.AddCoins(e.Def.hireCost);
                        Sim.Employees.Hire(e);
                    }
                    break;
                case "checkouts": foreach (CheckoutStation s in Sim.Checkouts.All) if (!s.Built) { Sim.Wallet.AddCoins(Sim.Checkouts.SlotOf(s).cost); Sim.Checkouts.Buy(s); } break;
                case "assort":
                    {
                        // Разные товары на всех полках: последние открытые — на первых местах.
                        var open = Sim.Inventory.Products.Where(p => Sim.Inventory.IsUnlocked(p)).Reverse().ToList(); int n = 0;
                        foreach (ShelfState s in Sim.Building.Shelves) if (s.Built) Sim.Building.AssignProduct(s, open[n++ % open.Count]);
                        break;
                    }
                case "travel": Expect(Sim.Worlds.Travel((int)N(c[1])), "мир " + c[1] + " не открылся"); break;
                case "event": Expect(Sim.Events.Start(c[1]) != null, "событие " + c[1] + " не началось"); break;
                case "noevents": Sim.Events.StopAll(); Sim.Events.Auto = false; break;
                case "bus": Expect(Sim.Street.Call(), "автобус не приехал"); break;
                case "peek": typeof(EventManager).GetField("_calm", Hidden).SetValue(Sim.Events, 1000f); Expect(Sim.Events.StartTeaser(), "великан не заглянул"); break;
                case "car": Expect(Game.World.Street.Traffic.Launch(c[1], c.Length < 3 || c[2] != "far"), "машина " + c[1] + " не выехала"); break;
                case "lucky": Sim.Stats.SinceLucky = 1000; break;
                case "giant": Expect(Sim.Events.StartGiant(Sim.Database.Customer(c[1]), false) != null, "великан не пришёл"); break;
                case "look": Give(RewardItem.Look(c[1])); Expect(Sim.Cosmetics.Select(c[1]), "облик " + c[1] + " не надет"); break;
                case "decor":
                    foreach (DecorDefinition d in Sim.Database.decor)
                        if (c[1] == "all" || c[1] == d.id) { Give(RewardItem.Decor(d.id)); if (Sim.Decor.Place(d) == null) Console.WriteLine("  не поместилось: " + d.id); }
                    break;
                case "litter": for (int i = 0; i < (int)N(c[1]); i++) Dirt(); break;
                case "break": typeof(CheckoutStation).GetMethod("Break", Hidden).Invoke(Sim.Checkouts.All[(int)N(c[1])], null); break;
                case "profile": while (Sim.Experience.Level < (int)N(c[1])) Sim.Experience.Add(Sim.Experience.Required * 1.01, "стенд"); break;
                case "met": foreach (CustomerDefinition d in Sim.Database.customers) if (c[1] == "all" ? !c.Skip(2).Contains(d.id) : c.Skip(1).Contains(d.id)) Sim.Stats.AddVisit(d.id); break;
                // Без всплывающих сообщений: для снимков страницы игры.
                case "hush": Hush = c[1] == "on"; break;
                case "guests": foreach (string id in c.Skip(1)) Sim.Customers.Spawn(Sim.Database.Customer(id), false); break;
                case "gallery": Gallery((int)N(c[1]), (float)N(c[2]), (float)N(c[3]), c.Skip(4).ToArray()); break;
                case "pose": foreach (CharacterRig r in s_Models) { r.Pose = (Pose)Enum.Parse(typeof(Pose), c[1]); r.Speed = c.Length > 2 ? (float)N(c[2]) : 0f; r.Tool = r.Pose == Pose.Sweep || r.Pose == Pose.Fix || r.Pose == Pose.Think ? 1f : 0f; } break;
                case "home": Game.Camera.GoHome(); break;
                case "time": UnityEngine.Time.timeScale = (float)N(c[1]); break;
                case "spawn": Sim.Customers.Spawn(Sim.Database.Customer(c[1]), false); break;
                case "turbo": for (int i = 0; i < 400 && !Sim.Combo.TurboActive; i++) Sim.Combo.RegisterAction(); break;
                case "lang": Game.SetLanguage(c[1]); break;
                case "setting": Setting(c[1], c[2]); break;
                case "ready": Expect(Game.Ready, "игра не загрузилась"); break;
                case "calm": for (int i = 0; i < 12; i++) { Program.Step(0.5f); if (Game.Ui.ModalOpen) { Game.Ui.Back(); i = Math.Max(0, i - 3); } } break;
                case "bare": foreach (UiLayer l in new[] { Game.Ui.WorldLayer, Game.Ui.HudLayer, Game.Ui.SheetLayer, Game.Ui.EffectLayer, Game.Ui.TopLayer }) Ui.Show(l.Canvas, c[1] != "on"); break;
                case "parts": Parts((int)N(c[1])); break;
                case "sheet": Game.Ui.Open((SheetKind)Enum.Parse(typeof(SheetKind), c[1])); break;
                case "store": Game.Ui.OpenStore((StorePage)Enum.Parse(typeof(StorePage), c[1])); break;
                case "win": Window(c); break;
                case "close": Game.Ui.CloseModals(); Game.Ui.CloseSheet(); break;
                case "roll": Roll((float)N(c[1]), c.Length > 2 ? (float)N(c[2]) : 0f); break;
                // net 1799000000 — интернет есть и сервер показывает это время, net off — интернета нет.
                case "net": Program.Net(c[1] == "off" ? 0d : N(c[1])); Sim.Network.CheckSoon(); break;
                case "netis": Expect(Sim.Network.State.ToString() == c[1], "связь " + Sim.Network.State + ", ожидалась " + c[1]); break;
                // away 7200 — игру свернули и открыли через два часа.
                case "away": { UnityEngine.PreviewEngine.Pause(true); Func<double> before = Sim.Clock.LocalSource; double more = N(c[1]); Sim.Clock.LocalSource = () => before() + more; UnityEngine.PreviewEngine.Pause(false); break; }
                case "cloud":
                    {
                        // cloud — пустое облако; cloud 12 — в облаке лежит чужая игра с магазином 12 уровня.
                        var cloud = new TestCloud();
                        if (c.Length > 1)
                        {
                            var other = new GameSimulation(Sim.Database, 7); other.StartNew(false);
                            while (other.Building.ShopLevel < (int)N(c[1])) { other.Wallet.AddCoins(other.Building.NextShopLevel.cost * 3); other.Building.UpgradeShop(); }
                            other.Wallet.AddCrystals(640); other.Stats.PlaySeconds = 20000;
                            cloud.Text = new SaveManager(null, "release", () => DateTime.UtcNow).Encode(other.Save());
                        }
                        Game.Cloud.Backend = cloud; Game.Cloud.Sync(); break;
                    }
                case "cloudis": Expect(Game.Cloud.State.ToString() == c[1], "облако " + Game.Cloud.State + " " + Game.Cloud.LastError + ", ожидалось " + c[1]); break;
                case "testshop": Sim.Purchases.Backend = new TestStore(); Sim.Ads.Backend = new TestAds(); break;
                case "own": typeof(PurchaseManager).GetMethod("Deliver", Hidden).Invoke(Sim.Purchases, new object[] { Sim.Database.StoreItem(c[1]), "стенд:" + c[1] }); break;
                case "furnish": Game.Ui.Furniture.Begin(c.Length > 1 ? Sim.Decor.Placed.First(p => p.Def.id == c[1]) : null); break;
                // at shelf|checkout N — коснуться предмета мебели.
                case "at": Program.TapWorld((c[1] == "shelf" ? Game.World.Shelves[(int)N(c[2])].Position : Game.World.Checkouts[(int)N(c[2])].Position) + UnityEngine.Vector3.up * 0.6f); break;
                case "cores": Sim.Wallet.AddPrestigeCores((int)N(c[1])); break;
                case "earn": Sim.Stats.Count(Metric.Earned, N(c[1])); break;
                case "bot": Bot((float)N(c[1])); break;
                case "state": Print(); break;
                case "save": Expect(Game.SaveNow(), "сохранение не удалось"); break;
                case "say": Game.World.Byte.Say(string.Join(' ', c.Skip(1)), ByteMood.Joy, 3f, 2); break;
                case "mood": Game.World.Byte.Feel((ByteMood)Enum.Parse(typeof(ByteMood), c[1]), 3f); break;
                case "cam": Game.Camera.Jump(new UnityEngine.Vector2((float)N(c[1]), (float)N(c[2])), (float)N(c[3])); break;
                case "push": { var f = (UnityEngine.Vector2)typeof(CameraController).GetField("_focus", Hidden).GetValue(Game.Camera); float size = (float)typeof(CameraController).GetField("_size", Hidden).GetValue(Game.Camera); Game.Camera.Fly(f + new UnityEngine.Vector2((float)N(c[2]), (float)N(c[3])), size * (float)N(c[1]), (float)N(c[4])); break; }
                case "where": { var f = (UnityEngine.Vector2)typeof(CameraController).GetField("_focus", Hidden).GetValue(Game.Camera); float size = (float)typeof(CameraController).GetField("_size", Hidden).GetValue(Game.Camera); Console.WriteLine($"  камера {f.x:0.00} {f.y:0.00}, ширина {size * 2f * UnityEngine.Screen.width / UnityEngine.Screen.height:0.00}; монет {Sim.Wallet.Coins.ToDouble():0.#####e+0}; зал {Game.World.Plan.Width:0.0}×{Game.World.Plan.Depth:0.0}" + (Sim.Events.Giant == null ? "" : $"; великан {Sim.Events.Giant.Phase} {Sim.Events.Giant.Phase01:0.00}")); break; }
                // seed 7 — одни и те же случайности при каждом запуске: дубли ролика повторяются один в один.
                case "seed": Sim.Random.State = (ulong)N(c[1]); UnityEngine.Random.InitState((int)N(c[1])); break;
                case "tada": CharacterRig.Posing = Sim.Paused = c[1] == "on"; break;
                case "freeze": Sim.Paused = c[1] == "on"; break;
                case "actor": Actor(c); break;
                case "party": FxSystem.Confetti(new UnityEngine.Vector3((float)N(c[1]), c.Length > 4 ? (float)N(c[4]) : 2.6f, (float)N(c[2])), (int)N(c[3])); break;
                case "fly": Game.Camera.FlyWidth(new UnityEngine.Vector2((float)N(c[1]), (float)N(c[2])), (float)N(c[3]), (float)N(c[4])); break;
                case "coinsover": Expect(Sim.Wallet.Coins >= N(c[1]), "монет " + Sim.Wallet.Coins + ", ожидалось не меньше " + c[1]); break;
                case "served": Expect(Sim.Stats.CustomersServed >= N(c[1]), "обслужено " + Sim.Stats.CustomersServed + ", ожидалось не меньше " + c[1]); break;
                case "counted": Expect(Sim.Stats.Value(c[1]) >= N(c[2]), c[1] + ": " + Sim.Stats.Value(c[1]) + ", ожидалось не меньше " + c[2]); break;
                case "shopis": Expect(Sim.Building.ShopLevel == (int)N(c[1]), "уровень магазина " + Sim.Building.ShopLevel + ", ожидался " + c[1]); break;
                default: throw new Exception("неизвестная команда " + c[0]);
            }
        }

        private const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
        private static int _gifts;
        private static bool Hush;

        private static void Give(RewardItem item) { Sim.RewardBox.TryGrant("stand_" + _gifts++, new[] { item }); }

        private static void Dirt()
        {
            object at = typeof(BuildingManager).GetMethod("RandomFloorPoint", Hidden).Invoke(Sim.Building, null);
            int before = Sim.Litter.All.Count;
            for (int i = 0; i < 200 && Sim.Litter.All.Count == before; i++) typeof(LitterManager).GetMethod("MaybeDrop", Hidden).Invoke(Sim.Litter, new[] { at });
        }

        private static readonly System.Collections.Generic.List<CharacterRig> s_Models = new System.Collections.Generic.List<CharacterRig>();
        private static UnityEngine.GameObject s_Gallery;

        /// <summary>Выставка моделей на пустом полу: сколько в ряд, шаг между ними, поворот (225 — лицом к камере).</summary>
        private static void Gallery(int columns, float step, float yaw, string[] names)
        {
            if (s_Gallery != null) UnityEngine.Object.Destroy(s_Gallery);
            s_Models.Clear();
            s_Gallery = new UnityEngine.GameObject("Gallery");
            UnityEngine.Transform root = s_Gallery.transform;
            ((UnityEngine.Transform)typeof(ShopView).GetField("_root", Hidden).GetValue(Game.World)).gameObject.SetActive(false);
            var floor = new MeshKit().Paint(new UnityEngine.Color(0.36f, 0.33f, 0.52f), 0.1f);
            floor.Grid(Surface.Floor(-60f, 0f, -60f), 0f, 0f, 120f, 120f, 0f, 6f);
            floor.Spawn("Floor", root, MeshKind.Lit);
            UnityEngine.Vector3 right = new UnityEngine.Vector3(1f, 0f, -1f).normalized, deep = new UnityEngine.Vector3(1f, 0f, 1f).normalized;
            int rows = (names.Length + columns - 1) / columns;
            for (int i = 0; i < names.Length; i++)
            {
                int row = i / columns, inRow = Math.Min(columns, names.Length - row * columns);
                UnityEngine.Vector3 p = right * ((i % columns - (inRow - 1) * 0.5f) * step) + deep * (((rows - 1) * 0.5f - row) * step * 1.75f);
                if (ModelLibrary.Get(names[i]).BoneIndex("body") >= 0)
                {
                    var rig = new CharacterRig(names[i], root);
                    rig.Transform.localPosition = p;
                    rig.FaceDirection(UnityEngine.Mathf.Sin(yaw * UnityEngine.Mathf.Deg2Rad), UnityEngine.Mathf.Cos(yaw * UnityEngine.Mathf.Deg2Rad), true);
                    s_Models.Add(rig);
                }
                else
                {
                    ModelInstance m = ModelLibrary.Spawn(names[i], root);
                    m.Transform.localPosition = p;
                    m.Transform.localRotation = UnityEngine.Quaternion.Euler(0f, yaw, 0f);
                }
            }
            float width = columns * step * 1.12f;
            Game.Camera.Jump(new UnityEngine.Vector2(0f, 0f), width);
            for (int i = 0; i < 10; i++) TickGallery(0.05f);
        }

        /// <summary>actor имя x z [поворот] [поза]: поставить персонажа прямо в магазин. actor clear убирает всех.</summary>
        private static void Actor(string[] c)
        {
            if (c[1] == "clear") { foreach (CharacterRig r in s_Models) UnityEngine.Object.Destroy(r.Transform.gameObject); s_Models.Clear(); return; }
            var rig = new CharacterRig(c[1], Game.World.Pool == null ? null : ((UnityEngine.Transform)typeof(ShopView).GetField("_root", Hidden).GetValue(Game.World)));
            rig.Transform.localPosition = new UnityEngine.Vector3((float)N(c[2]), 0f, (float)N(c[3]));
            float yaw = (c.Length > 4 ? (float)N(c[4]) : 225f) * UnityEngine.Mathf.Deg2Rad;
            rig.FaceDirection(UnityEngine.Mathf.Sin(yaw), UnityEngine.Mathf.Cos(yaw), true);
            if (c.Length > 5) rig.Pose = (Pose)Enum.Parse(typeof(Pose), c[5]);
            s_Models.Add(rig);
        }

        internal static void TickGallery(float dt) {
            if (Hush && Game != null && Game.Ready) Game.Ui.Toasts.Clear(); foreach (CharacterRig r in s_Models) r.Tick(dt); }

        private static void Expect(bool ok, string message) { if (!ok) Program.Fail(message); }

        private static void Setting(string name, string value)
        {
            GameSettings s = Game.Settings;
            bool on = value == "on";
            switch (name)
            {
                case "shadows": s.Shadows = on; break;
                case "particles": s.Particles = on; break;
                case "reduced": s.ReducedEffects = on; break;
                case "quality": s.Quality = (GraphicsQuality)Enum.Parse(typeof(GraphicsQuality), value); break;
                case "scale": s.UiScale = (float)N(value); break;
                case "hints": s.ByteHints = on; break;
                default: throw new Exception("неизвестная настройка " + name);
            }
            s.Apply();
        }

        /// <summary>Открыть окно по имени; для карточек второе слово — что показать.</summary>
        private static void Window(string[] c)
        {
            UIManager ui = Game.Ui;
            switch (c[1])
            {
                case "GuestCard": ui.GuestCard.Open(Sim.Database.Customer(c[2])); return;
                case "Product": ui.Product.Open(Sim.Inventory.Get(c[2])); return;
                case "Look": ui.Look.Open(Sim.Database.Cosmetic(c[2])); return;
                case "Set": if (Sim.Database.StoreItem(c[2]) != null) ui.Set.Open(Sim.Database.StoreItem(c[2])); else ui.Set.Open(Sim.Database.packs.First(p => p.id == c[2])); return;
                case "Workplace": ui.Workplace.Open(Sim.Employees.All.First(e => e.Def.id == c[2])); return;
                case "DecorCard": ui.DecorCard.Open(Sim.Database.Decor(c[2])); return;
                case "Reward": ui.Reward.Show("gift", "Награда", "Проверка", "Текст", UnityEngine.Color.yellow, Sim.RewardBox.TryGrant("stand_" + _gifts++, Sim.Database.dailyCalendar[29].rewards), true); return;
            }
            object w = typeof(UIManager).GetField(c[1]).GetValue(ui);
            if (c.Length > 2) w.GetType().GetMethod("Open", new[] { typeof(int) }).Invoke(w, new object[] { (int)N(c[2]) });
            else w.GetType().GetMethod("Open", Type.EmptyTypes).Invoke(w, null);
        }

        /// <summary>Прокрутить открытое окно или панель до отметки: сразу или плавно за столько секунд.</summary>
        private static void Roll(float to, float seconds)
        {
            UIManager ui = Game.Ui;
            object top = null;
            int order = -1;
            foreach (var f in typeof(UIManager).GetFields())
                if (f.GetValue(ui) is ListModal m && m.Active && m.Order > order) { top = m; order = m.Order; }
            top ??= ui.Get(ui.Opened);
            for (Type t = top.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField("Scroll", Hidden | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly);
                if (f == null) continue;
                var scroll = (UiScroll)f.GetValue(top);
                float from = scroll.Content.anchoredPosition.y;
                if (seconds <= 0f) scroll.JumpTo(to);
                else Tween.Run(scroll.Content, 9, seconds, Ease.OutCubic, k => scroll.JumpTo(from + (to - from) * k));
                return;
            }
        }

        /// <summary>Проверочный магазин: покупка проходит сразу, деньги не участвуют.</summary>
        private sealed class TestStore : IStoreBackend
        {
            public bool Ready => true;
            public bool IsTest => true;
            public string PriceOf(string id) => null;
            public void Buy(string id, Action<PurchaseResult, string> done) => done(PurchaseResult.Success, "стенд-" + id + "-" + Guid.NewGuid().ToString("N"));
            public void Restore(Action<string, string> owned, Action<PurchaseResult> done) => done(PurchaseResult.Success);
        }

        private sealed class TestCloud : ICloudBackend
        {
            public string Text;
            public bool Ready => true;
            public void Read(Action<bool, string> done) => done(true, Text);
            public void Write(string text, Action<bool> done) { Text = text; done(true); }
        }

        private sealed class TestAds : IAdsBackend
        {
            public bool Ready => true;
            public void Show(Action<bool> done) => done(true);
        }

        /// <summary>Сколько памяти и времени уходит на каждую часть кадра.</summary>
        private static void Parts(int frames)
        {
            const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            object director = typeof(GameManager).GetField("_director", Any).GetValue(Game), feedback = typeof(GameManager).GetField("_feedback", Any).GetValue(Game);
            var dirTick = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), director, "Tick");
            var fbTick = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), feedback, "Tick");
            const float Dt = 1f / 30f;
            ShopView w = Game.World;
            var marks = (GroundMarks)typeof(ShopView).GetField("_marks", Any).GetValue(w); var fx = (FxSystem)typeof(ShopView).GetField("_fx", Any).GetValue(w);
            var door = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), w, "TickDoor"); var sign = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), w, "TickSign");
            var light = (Action<float, UnityEngine.Transform>)Delegate.CreateDelegate(typeof(Action<float, UnityEngine.Transform>), w, "TickLight");
            var parts = new (string name, Action run)[]
            {
                ("Sim", () => Sim.Tick(Dt)), ("Director", () => dirTick(Dt)), ("Tween", () => Tween.Tick(Dt)), ("Camera", () => Game.Camera.Tick(Dt)),
                ("Покупатели", () => { marks.Begin(); foreach (CustomerView v in w.Customers) v.Tick(Dt, marks); }), ("Сотрудники", () => { foreach (EmployeeView v in w.Staff) v.Tick(Dt, marks); }), ("Украшения", () => w.Decor.Tick(Dt)), ("Мусор", () => w.Litter.Tick(Dt)), ("События", () => w.Events.Tick(Dt, marks)), ("Байт", () => w.Byte.Tick(Dt, marks)), ("Монеты", () => w.Coins.Tick(Dt, marks)),
                ("Полки", () => { foreach (ShelfController c in w.Shelves) c.Tick(Dt); }), ("Касса", () => w.Checkout.Tick(Dt)), ("Склад", () => w.Storage.Tick(Dt)), ("Улица", () => w.Street.Tick(Dt)), ("Полёты", () => w.Flights.Tick(Dt)),
                ("Дверь", () => door(Dt)), ("Вывеска", () => sign(Dt)), ("Свет", () => light(Dt, Game.Camera.Transform)), ("Метки", () => marks.End()), ("Частицы", () => fx.Tick(Dt, Game.Camera.Transform)), ("Feedback", () => fbTick(Dt)), ("Ui.Pad", () => Game.Ui.Pad.Tick(Dt)), ("Ui.Badges", () => Game.Ui.Badges.Tick(Dt)), ("Ui.Floats", () => Game.Ui.Floats.Tick(Dt)), ("Ui.Bubble", () => Game.Ui.Bubble.Tick(Dt)), ("Ui.Hud", () => Game.Ui.Hud.Tick(Dt)), ("Ui.Tutorial", () => Game.Ui.Tutorial.Tick(Dt)), ("Ui.Toasts", () => Game.Ui.Toasts.Tick(Dt)), ("Ui.Flight", () => Game.Ui.Flight.Tick(Dt)), ("Движок и холсты", () => UnityEngine.PreviewEngine.Frame(Dt)),
            };
            var bytes = new long[parts.Length]; var ticks = new long[parts.Length];
            Game.enabled = false;
            for (int f = 0; f < frames; f++)
                for (int i = 0; i < parts.Length; i++)
                {
                    long b = GC.GetAllocatedBytesForCurrentThread(), t = System.Diagnostics.Stopwatch.GetTimestamp();
                    parts[i].run();
                    ticks[i] += System.Diagnostics.Stopwatch.GetTimestamp() - t; bytes[i] += GC.GetAllocatedBytesForCurrentThread() - b;
                }
            Game.enabled = true;
            for (int i = 0; i < parts.Length; i++) Console.WriteLine($"  {parts[i].name,-16} {bytes[i] / frames,7} байт/кадр {ticks[i] * 1000d / System.Diagnostics.Stopwatch.Frequency / frames,8:0.000} мс");
        }

        /// <summary>Играет сам, как живой человек: пробивает товар, пополняет полки, заказывает, улучшает и расширяет магазин.</summary>
        private static void Bot(float seconds)
        {
            float until = UnityEngine.Time.time + seconds, think = 0f;
            while (UnityEngine.Time.time < until)
            {
                if (Game.Ui.ModalOpen) { Program.Step(0.6f); Game.Ui.Back(); Program.Step(0.4f); continue; }
                if (Sim.Tutorial.Step == TutorialStep.UpgradeShelf && Program.Visible("Shelf0/Upgrade")) Program.Click("Shelf0/Upgrade");
                if (Sim.Tutorial.Step == TutorialStep.Finished)
                    foreach (ShelfState s in Sim.Building.Shelves)
                        if (!s.Built && Sim.Building.BuyShelf(s) == BuyResult.Ok) { ProductStock spare = Sim.Inventory.Products.LastOrDefault(p => Sim.Inventory.IsUnlocked(p) && Sim.Building.Shelves.All(x => x.Product != p)); if (spare != null && s.Product != spare) Sim.Building.AssignProduct(s, spare); }
                if (Sim.Tutorial.Step == TutorialStep.HireCashier && Sim.Wallet.CanAfford(Sim.Employees.All[0].Def.hireCost)) { Program.Click("TabStaff"); Program.Step(0.8f); if (Program.Visible("Employee_octavia/Buy")) Program.Click("Employee_octavia/Buy"); Program.Step(0.5f); Game.Ui.CloseSheet(); }
                if (Sim.Checkout.Queue.Count > 0 && Program.Visible("Scan")) for (int i = 0; i < 4; i++) Program.Click("Scan");
                else Program.Step(0.3f);
                if ((think -= 0.5f) > 0f) continue;
                think = 2f;
                for (int i = 0; i < Sim.Building.Shelves.Count; i++)
                    if (Program.Reachable("Shelf" + i + "/Action")) { Program.Click("Shelf" + i + "/Action"); if (Game.Ui.Opened != SheetKind.None) Game.Ui.CloseSheet(); }
                foreach (ShelfState s in Sim.Building.Shelves)
                    if (s.Built && s.Product != null && s.Product.Stored < 15 && Sim.Inventory.IncomingOf(s.Product) == 0) Sim.Inventory.TryOrder(s.Product, 10);
                foreach (EmployeeState e in Sim.Employees.All) if (!e.Hired) Sim.Employees.Hire(e); else if (Sim.Wallet.CanAfford(Sim.Employees.Quote(e, BuyMode.One).Cost * 8d)) Sim.Employees.Upgrade(e, BuyMode.One);
                Sim.Building.UpgradeShop();
                foreach (ShelfState s in Sim.Building.Shelves) if (s.Built && Sim.Wallet.CanAfford(Sim.Building.QuoteShelf(s, BuyMode.One).Cost * 3d)) Sim.Building.UpgradeShelf(s, BuyMode.One);
                foreach (UpgradeDefinition u in Sim.Database.upgrades) if (Sim.Upgrades.IsUnlocked(u) && Sim.Wallet.CanAfford(Sim.Upgrades.Quote(u, BuyMode.One).Cost * 6d)) Sim.Upgrades.TryPurchase(u, BuyMode.One);
            }
        }

        private static void Print()
        {
            Console.WriteLine($"  монет {NumberFormatter.Short(Sim.Wallet.Coins)}, кристаллов {Sim.Wallet.Crystals}, профиль {Sim.Experience.Level}, магазин {Sim.Building.ShopLevel}, прибыль/с {NumberFormatter.PerSecond(Sim.Economy.ProfitPerSecond)}, покупателей {Sim.Customers.Active.Count}, очередь {Sim.Checkout.Queue.Count}, обслужено {Sim.Stats.CustomersServed}, ушло {Sim.Stats.CustomersLost}, обучение {Sim.Tutorial.Step}");
            Console.WriteLine("  полки: " + string.Join("; ", Sim.Building.Shelves.Select(s => s.Built ? $"{s.Product.Def.id} {s.Stock}/{s.Capacity} ур.{s.Level}" : "нет")) + " | склад: " + string.Join(", ", Sim.Inventory.Products.Where(p => Sim.Inventory.IsUnlocked(p)).Select(p => p.Def.id + " " + p.Stored)));
        }
    }
}
