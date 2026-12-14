using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using TankGame.Core;
using TankGame.IO;

namespace TankGame
{
    public partial class FormMain : Form
    {
        private GameEngine       _engine;
        private GameRenderer     _renderer;
        private InputHandler     _inputHandler;
        private SettingsManager  _settings;
        private System.Windows.Forms.Timer _gameTimer;

        private string _levelsDir;

        private const int InfoPanelWidth = 180;
        private const int CellSize       = 32;

        public FormMain()
        {
            InitializeComponent();

            string appDir = AppDomain.CurrentDomain.BaseDirectory;
            _levelsDir = Path.Combine(appDir, "levels");

            _settings = new SettingsManager(Path.Combine(appDir, "settings.cfg"));
            _settings.Load();

            _inputHandler = new InputHandler();
            _engine       = new GameEngine(_inputHandler, _settings);
            _renderer     = new GameRenderer(_engine);

            _gameTimer = new System.Windows.Forms.Timer
                { Interval = _settings.GameTimerInterval };
            _gameTimer.Tick += GameTimer_Tick;

            SetupForm();
            ShowMenu();
        }

        // ── Настройка формы ──────────────────────────────────────
        private void SetupForm()
        {
            this.Text             = "Игра «Танки»";
            this.DoubleBuffered   = true;
            this.KeyPreview       = true;
            this.FormBorderStyle  = FormBorderStyle.FixedSingle;
            this.MaximizeBox      = false;
            this.BackColor        = Color.FromArgb(20, 20, 20);
            this.StartPosition    = FormStartPosition.CenterScreen;

            int fieldW = _settings.FieldSizeX * CellSize;
            int fieldH = _settings.FieldSizeY * CellSize;
            this.ClientSize = new Size(fieldW + InfoPanelWidth, Math.Max(fieldH, 480));

            this.Paint   += FormMain_Paint;
            this.KeyDown += FormMain_KeyDown;
            this.KeyUp   += FormMain_KeyUp;
            this.Deactivate += (s, e) => _inputHandler.Reset();
        }

        // ══════════════════════════════════════════════════════════
        // ЭКРАНЫ
        // ══════════════════════════════════════════════════════════

        private void ShowMenu()
        {
            _gameTimer.Stop();
            _inputHandler.Reset();
            this.Controls.Clear();

            var panel = new Panel
                { BackColor = Color.FromArgb(30, 30, 30), Dock = DockStyle.Fill };
            this.Controls.Add(panel);

            AddLabel(panel, "ТАНКИ",
                new Font("Arial", 36, FontStyle.Bold), Color.OliveDrab, 60, 70);

            var btnNew      = MenuButton(panel, "Новая игра",  160);
            var btnSettings = MenuButton(panel, "Настройки",   220);
            var btnExit     = MenuButton(panel, "Выход",       280);

            btnNew.Click      += (s, e) => StartGame();
            btnSettings.Click += (s, e) => OpenSettings();
            btnExit.Click     += (s, e) => Application.Exit();

            if (_settings.ShowHints) AddLabel(panel,
                "W/A/S/D — движение   |   Пробел — выстрел\n" +
                "F — бронебойный   |   G — фугасный   |   H — энергетический\n" +
                "P — пауза   |   R — новая игра   |   Esc — меню",
                new Font("Arial", 9), Color.DimGray, 350, 90);
        }

        // ── Экран «Уровень пройден» ──────────────────────────────
        private void ShowLevelComplete()
        {
            _gameTimer.Stop();
            this.Controls.Clear();

            var panel = new Panel
                { BackColor = Color.FromArgb(20, 40, 20), Dock = DockStyle.Fill };
            this.Controls.Add(panel);

            int lvl = _engine.CurrentLevel + 1;   // показываем номер пройденного уровня
            AddLabel(panel, $"УРОВЕНЬ {lvl} ПРОЙДЕН!",
                new Font("Arial", 28, FontStyle.Bold), Color.LimeGreen, 80, 60);

            AddLabel(panel, $"Счёт за уровень: {_engine.Score}",
                new Font("Arial", 14), Color.White, 160, 40);
            AddLabel(panel, $"Всего: {_engine.TotalScore + _engine.Score}",
                new Font("Arial", 14), Color.White, 200, 40);

            var btnNext = MenuButton(panel, lvl == _engine.TotalLevels ? "Итоги игры" : "Следующий уровень", 270);
            var btnMenu = MenuButton(panel, "В меню",            335);

            btnNext.Width = 220;
            btnNext.SetBounds(this.ClientSize.Width / 2 - 110, 270, 220, 45);
            btnMenu.SetBounds(this.ClientSize.Width / 2 - 110, 335, 220, 45);

            btnNext.Click += (s, e) =>
            {
                _engine.GoNextLevel(_levelsDir);
                // GoNextLevel может сразу выставить AllLevelsComplete
                if (_engine.Result == LevelResult.AllLevelsComplete)
                    ShowVictory();
                else
                    StartLevel();
            };
            btnMenu.Click += (s, e) => ShowMenu();
        }

        // ── Экран финальной победы ───────────────────────────────
        private void ShowVictory()
        {
            _gameTimer.Stop();
            this.Controls.Clear();

            var panel = new Panel
                { BackColor = Color.FromArgb(10, 10, 40), Dock = DockStyle.Fill };
            this.Controls.Add(panel);

            AddLabel(panel, "ПОБЕДА!",
                new Font("Arial", 42, FontStyle.Bold), Color.Gold, 60, 70);
            AddLabel(panel, "Выбранная серия уровней пройдена",
                new Font("Arial", 16), Color.LightGoldenrodYellow, 145, 40);

            int final = _engine.TotalScore + _engine.Score;
            AddLabel(panel, $"Итоговый счёт: {final}",
                new Font("Arial", 18, FontStyle.Bold), Color.White, 210, 40);
            AddLabel(panel, $"Рекорд: {Math.Max(_engine.BestScore, final)}",
                new Font("Arial", 14), Color.Silver, 258, 40);

            var btnAgain = MenuButton(panel, "Играть снова", 320);
            var btnMenu  = MenuButton(panel, "В меню",       385);

            btnAgain.Click += (s, e) => StartGame();
            btnMenu.Click  += (s, e) => ShowMenu();
        }

        // ── Экран «Игра окончена» ────────────────────────────────
        private void ShowGameOver()
        {
            _gameTimer.Stop();
            this.Controls.Clear();

            var panel = new Panel
                { BackColor = Color.FromArgb(40, 10, 10), Dock = DockStyle.Fill };
            this.Controls.Add(panel);

            AddLabel(panel, "ИГРА ОКОНЧЕНА",
                new Font("Arial", 32, FontStyle.Bold), Color.OrangeRed, 80, 70);
            AddLabel(panel, $"Уровень: {_engine.CurrentLevel + 1} из {_engine.TotalLevels}",
                new Font("Arial", 14), Color.White, 165, 40);
            AddLabel(panel, $"Счёт: {_engine.TotalScore + _engine.Score}",
                new Font("Arial", 14), Color.White, 205, 40);
            AddLabel(panel, $"Рекорд: {_engine.BestScore}",
                new Font("Arial", 14), Color.Silver, 245, 40);

            var btnAgain = MenuButton(panel, "Играть снова", 310);
            var btnMenu  = MenuButton(panel, "В меню",       375);

            btnAgain.Click += (s, e) => StartGame();
            btnMenu.Click  += (s, e) => ShowMenu();
        }

        // ══════════════════════════════════════════════════════════
        // ЗАПУСК ИГРЫ
        // ══════════════════════════════════════════════════════════

        private void StartGame()
        {
            this.Controls.Clear();
            _engine.StartNewGame(_levelsDir);
            ResizeToField();
            _gameTimer.Interval = _settings.GameTimerInterval;
            _gameTimer.Start();
            this.Focus();
        }

        // Загрузить уже выставленный CurrentLevel (после перехода)
        private void StartLevel()
        {
            this.Controls.Clear();
            ResizeToField();
            _gameTimer.Interval = _settings.GameTimerInterval;
            _gameTimer.Start();
            this.Focus();
        }

        private void ResizeToField()
        {
            int fieldW = (_engine.FieldCols > 0 ? _engine.FieldCols : _settings.FieldSizeX) * CellSize;
            int fieldH = (_engine.FieldRows > 0 ? _engine.FieldRows : _settings.FieldSizeY) * CellSize;
            this.ClientSize = new Size(fieldW + InfoPanelWidth, Math.Max(fieldH, 480));
        }

        private void OpenSettings()
        {
            using (var f = new FormSettings(_settings))
                if (f.ShowDialog(this) == DialogResult.OK)
                {
                    _settings.Save();
                    ShowMenu();
                }
        }

        // ══════════════════════════════════════════════════════════
        // ИГРОВОЙ ЦИКЛ
        // ══════════════════════════════════════════════════════════

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            _engine.Update();
            this.Invalidate();

            if (!_engine.IsGameOver || _engine.Effects.Count > 0) return;

            _gameTimer.Stop();

            switch (_engine.Result)
            {
                case LevelResult.LevelComplete:
                    ShowLevelComplete();
                    break;

                case LevelResult.AllLevelsComplete:
                    ShowVictory();
                    break;

                case LevelResult.GameOver:
                    ShowGameOver();
                    break;
            }
        }

        // ══════════════════════════════════════════════════════════
        // ОТРИСОВКА
        // ══════════════════════════════════════════════════════════

        private void FormMain_Paint(object sender, PaintEventArgs e)
        {
            if (_engine.Field == null) return;

            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            int fieldW = _engine.FieldCols * CellSize;
            int fieldH = _engine.FieldRows * CellSize;

            _renderer.Render(g, new Rectangle(0, 0, fieldW, fieldH));
            DrawInfoPanel(g, new Rectangle(fieldW, 0, InfoPanelWidth, this.ClientSize.Height));

            if (_engine.IsPaused)
            {
                using (var ov = new SolidBrush(Color.FromArgb(150, 0, 0, 0)))
                    g.FillRectangle(ov, 0, 0, fieldW, fieldH);
                using (var font  = new Font("Arial", 24, FontStyle.Bold))
                using (var brush = new SolidBrush(Color.Yellow))
                    g.DrawString("ПАУЗА", font, brush, fieldW / 2 - 60, fieldH / 2 - 20);
            }
        }

        private void DrawInfoPanel(Graphics g, Rectangle r)
        {
            using (var bg = new SolidBrush(Color.FromArgb(45, 45, 45)))
                g.FillRectangle(bg, r);
            using (var border = new Pen(Color.OliveDrab, 2))
                g.DrawLine(border, r.X, r.Y, r.X, r.Bottom);

            int x = r.X + 10, y = r.Y + 12;

            using (var tf = new Font("Arial", 11, FontStyle.Bold))
            using (var lf = new Font("Arial", 10))
            using (var vf = new Font("Arial", 14, FontStyle.Bold))
            using (var hf = new Font("Arial", 8))
            using (var white  = new SolidBrush(Color.White))
            using (var accent = new SolidBrush(Color.OliveDrab))
            using (var gray   = new SolidBrush(Color.LightGray))
            {
                // Уровень
                g.DrawString("УРОВЕНЬ", tf, accent, x, y); y += 20;
                g.DrawString($"{_engine.CurrentLevel + 1} / {_engine.TotalLevels}",
                    vf, white, x, y); y += 32;

                // Счёт
                g.DrawString("СЧЁТ", tf, accent, x, y); y += 20;
                g.DrawString(_engine.Score.ToString(), vf, white, x, y); y += 32;

                // Общий счёт
                g.DrawString("ВСЕГО", tf, accent, x, y); y += 20;
                g.DrawString((_engine.TotalScore + _engine.Score).ToString(),
                    vf, white, x, y); y += 32;

                // Здоровье
                g.DrawString("ЗДОРОВЬЕ", tf, accent, x, y); y += 20;
                if (_engine.Tank != null)
                {
                    int barW   = r.Width - 20;
                    int filled = (int)((float)_engine.Tank.Health / _engine.Tank.MaxHealth * barW);
                    using (var hpBg = new SolidBrush(Color.DarkRed))
                        g.FillRectangle(hpBg, x, y, barW, 16);
                    using (var hpFg = new SolidBrush(Color.Lime))
                        g.FillRectangle(hpFg, x, y, Math.Max(0, filled), 16);
                    using (var hpPen = new Pen(Color.White, 1))
                        g.DrawRectangle(hpPen, x, y, barW, 16);
                    g.DrawString($"{_engine.Tank.Health}/{_engine.Tank.MaxHealth}",
                        lf, white, x + 2, y + 1);
                }
                y += 32;

                // Враги
                g.DrawString("ВРАГОВ", tf, accent, x, y); y += 20;
                using (var red = new SolidBrush(Color.OrangeRed))
                    g.DrawString(_engine.EnemiesAlive.ToString(), vf, red, x, y);
                y += 36;

                // Снаряд
                g.DrawString("СНАРЯД", tf, accent, x, y); y += 20;
                string bName; Color bColor;
                switch (_inputHandler.CurrentBulletType)
                {
                    case BulletType.ArmorPiercing:
                        bName = "БРОНЕБОЙНЫЙ"; bColor = Color.Silver;    break;
                    case BulletType.Explosive:
                        bName = "ФУГАСНЫЙ";    bColor = Color.OrangeRed; break;
                    case BulletType.Energy:
                        bName = "ЭНЕРГЕТИЧЕСКИЙ"; bColor = Color.DeepSkyBlue; break;
                    default:
                        bName = "СТАНДАРТНЫЙ"; bColor = Color.Yellow;    break;
                }
                using (var bb = new SolidBrush(bColor))
                    g.DrawString(bName, lf, bb, x, y);
                y += 36;

                // Подсказки
                if (!_settings.ShowHints) return;
                g.DrawString("УПРАВЛЕНИЕ", tf, accent, x, y); y += 18;
                foreach (var h in new[] {
                    "W/A/S/D — движение",
                    "Пробел — выстрел",
                    "F — бронебойный",
                    "G — фугасный",
                    "H — энергетический",
                    "P — пауза",
                    "R — новая игра",
                    "Esc — меню" })
                {
                    g.DrawString(h, hf, gray, x, y); y += 15;
                }
            }
        }

        // ══════════════════════════════════════════════════════════
        // ВВОД
        // ══════════════════════════════════════════════════════════

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!_gameTimer.Enabled || _engine.IsGameOver)
                return base.ProcessCmdKey(ref msg, keyData);
            switch (keyData)
            {
                case Keys.Up: case Keys.Down:
                case Keys.Left: case Keys.Right:
                case Keys.Space:
                    FormMain_KeyDown(this, new KeyEventArgs(keyData));
                    return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void FormMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (!_gameTimer.Enabled || _engine.IsGameOver) return;
            switch (e.KeyCode)
            {
                case Keys.P:
                    if (_engine.Field != null) _engine.IsPaused = !_engine.IsPaused;
                    break;
                case Keys.R:
                    if (_engine.Field != null) StartGame();
                    break;
                case Keys.Escape:
                    _gameTimer.Stop();
                    ShowMenu();
                    break;
                default:
                    _inputHandler.KeyDown(e.KeyCode);
                    break;
            }
            e.Handled = true;
        }

        private void FormMain_KeyUp(object sender, KeyEventArgs e) =>
            _inputHandler.KeyUp(e.KeyCode);

        // ══════════════════════════════════════════════════════════
        // ВСПОМОГАТЕЛЬНЫЕ
        // ══════════════════════════════════════════════════════════

        private void AddLabel(Panel panel, string text, Font font,
            Color color, int y, int height)
        {
            panel.Controls.Add(new Label
            {
                Text      = text,
                ForeColor = color,
                Font      = font,
                AutoSize  = false,
                TextAlign = ContentAlignment.MiddleCenter,
                Bounds    = new Rectangle(0, y, panel.Width, height)
            });
        }

        private Button MenuButton(Panel panel, string text, int y)
        {
            int cx  = this.ClientSize.Width / 2;
            var btn = new Button
            {
                Text      = text,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 80, 40),
                FlatStyle = FlatStyle.Flat,
                Font      = new Font("Arial", 12, FontStyle.Bold),
                Bounds    = new Rectangle(cx - 100, y, 200, 40),
                Cursor    = Cursors.Hand,
                TabStop   = false
            };
            panel.Controls.Add(btn);
            return btn;
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.AutoScaleDimensions = new SizeF(6F, 13F);
            this.AutoScaleMode       = AutoScaleMode.Font;
            this.ClientSize          = new Size(820, 500);
            this.Name                = "FormMain";
            this.StartPosition       = FormStartPosition.CenterScreen;
            this.ResumeLayout(false);
        }
    }
}
