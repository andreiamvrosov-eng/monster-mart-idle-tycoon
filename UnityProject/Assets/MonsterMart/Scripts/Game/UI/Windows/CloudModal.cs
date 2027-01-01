using MonsterMart.Core;
using UnityEngine;

namespace MonsterMart.Game
{
    /// <summary>
    /// Копия прогресса в облаке: состояние и выключатель. Если играли на двух устройствах сразу,
    /// здесь же игрок выбирает, с каким прогрессом продолжать.
    /// </summary>
    public sealed class CloudModal : Modal
    {
        private const int Lines = 6;
        private const float LineHeight = 62f;
        private static readonly string[] Icons = { "shop", "star", "core", "coin", "crystal", "clock" };

        private readonly UiIcon _icon;
        private readonly GameText _text, _enabledText;
        private readonly UiShape[] _cards = new UiShape[2];
        private readonly GameText[] _heads = new GameText[2], _values = new GameText[2 * Lines];
        private readonly UiButton[] _take = new UiButton[2];
        private readonly UiShape _row;
        private readonly UiSwitch _enabled;
        private readonly UiButton _sync;

        public CloudModal(GameManager game, UiLayer layer) : base(game, layer, "Cloud", 940f, 760f, true)
        {
            _icon = Ui.Icon("Icon", Window, "bag").Place(Ui.Top, 0f, -70f, 150f, 150f);
            _text = Ui.Label("Text", Window, "", 32f, UiTheme.White, TextAnchor.MiddleCenter).Row(50f, 226f, 50f, 190f);
            _text.Wrap = true;
            _text.Shrink = true;
            for (int i = 0; i < 2; i++)
            {
                int side = i;
                _cards[i] = Ui.Panel(i == 0 ? "Here" : "There", Window, UiTheme.Card()).Place(Ui.Top, i == 0 ? -216f : 216f, -430f, 416f, 610f);
                _heads[i] = Ui.Title("Head", _cards[i].transform, "", 34f, UiTheme.Gold).Row(14f, 18f, 14f, 60f);
                _heads[i].Shrink = true;
                for (int k = 0; k < Lines; k++)
                {
                    Ui.Icon("Icon", _cards[i].transform, Icons[k]).Place(Ui.TopLeft, 28f, -90f - k * LineHeight, 50f, 50f);
                    _values[i * Lines + k] = Ui.Title("Value", _cards[i].transform, "", 32f, UiTheme.White, TextAnchor.MiddleLeft).Row(94f, 88f + k * LineHeight, 18f, 54f);
                    _values[i * Lines + k].Shrink = true;
                }
                _take[i] = Ui.TextButton("Take", _cards[i].transform, i == 0 ? UiTheme.ButtonGreen() : UiTheme.ButtonBlue(), "", 38f, () => Choose(side)).Place(Ui.Bottom, 0f, 24f, 368f, 108f);
                _take[i].Label.Shrink = true;
            }
            _row = Ui.Panel("Row", Window, UiTheme.Slot(26f)).Row(44f, 440f, 44f, 100f);
            _enabledText = Ui.Label("Name", _row.transform, "", 32f, UiTheme.White).Stretch(28f, 0f, 170f, 0f);
            _enabledText.Shrink = true;
            _enabled = new UiSwitch(_row.transform, true, on =>
            {
                game.Cloud.SetEnabled(on);
                if (on) game.Cloud.Sync();
            });
            _enabled.Rect.Place(Ui.Right, -22f, 0f, 120f, 64f);
            _sync = Ui.TextButton("Sync", Window, UiTheme.ButtonGreen(), "", 40f, () => game.Cloud.Sync()).Place(Ui.Bottom, 0f, 40f, 560f, 122f);
            _sync.Label.Shrink = true;
            game.Cloud.Changed += OnChanged;
        }

        /// <summary>Открыть, если нужно выбрать между двумя копиями. Ответ — открылось ли окно.</summary>
        public bool OpenChoice()
        {
            if (Game.Cloud.State != CloudState.Conflict) return false;
            Appear();
            return true;
        }

        public void Open() { Appear(); }

        /// <summary>Окна живут до перезапуска игры, а облако — дольше.</summary>
        public void Dispose() { Game.Cloud.Changed -= OnChanged; }

        private void OnChanged() { if (Active) Relocalize(); }

        public override void Relocalize()
        {
            CloudSyncManager cloud = Game.Cloud;
            bool choice = cloud.State == CloudState.Conflict;
            SetTitle(L.Get(choice ? "ui.cloud.choice" : "ui.set.cloud"));
            SetHeight(choice ? 1090f : 760f);
            Ui.Show(_row, !choice);
            Ui.Show(_sync, !choice);
            for (int i = 0; i < 2; i++) Ui.Show(_cards[i], choice);
            if (choice)
            {
                _text.Text = L.Get("ui.cloud.conflict");
                Fill(0, "ui.cloud.here", cloud.Local);
                Fill(1, "ui.cloud.there", cloud.Remote);
                return;
            }
            _enabledText.Text = L.Get("ui.cloud.enabled");
            _enabled.Set(cloud.Enabled);
            _sync.Label.Text = L.Get("ui.set.save");
            _sync.Interactable = cloud.Enabled && cloud.State != CloudState.Working;
            _text.Text = L.Get(!cloud.Enabled ? "ui.cloud.off" : cloud.State == CloudState.Synced ? "ui.cloud.synced" : cloud.State == CloudState.Failed ? "ui.cloud.failed"
                : cloud.State == CloudState.Working ? "ui.cloud.working" : "ui.cloud.idle");
        }

        private void Fill(int side, string head, SaveSummary s)
        {
            _heads[side].Text = L.Get(head);
            _take[side].Label.Text = L.Get("ui.cloud.take");
            Line(side, 0, L.Get("ui.cloud.shop", s.Shop));
            Line(side, 1, L.Get("ui.cloud.owner", s.Profile));
            Line(side, 2, L.Get("ui.prestige.count", s.Prestige));
            Line(side, 3, L.Num(s.Coins));
            Line(side, 4, L.Num(s.Crystals));
            Line(side, 5, NumberFormatter.Time(s.PlaySeconds));
        }

        private void Line(int side, int line, string text) { _values[side * Lines + line].Text = text; }

        private void Choose(int side)
        {
            bool here = side == 0;
            Game.Ui.Confirm.Ask("bag", L.Get(here ? "ui.cloud.here" : "ui.cloud.there"), L.Get("ui.cloud.sure"), L.Get("ui.cloud.take"), false, 0f, () =>
            {
                Close();
                Game.Cloud.Resolve(here);
            });
        }
    }
}
