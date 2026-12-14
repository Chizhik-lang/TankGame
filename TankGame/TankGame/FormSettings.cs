using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using TankGame.IO;

namespace TankGame
{
    public class FormSettings : Form
    {
        private readonly SettingsManager _settings;

        private TrackBar _tbTankSpeed, _tbBulletSpeed, _tbTimerInterval,
                         _tbTankHealth;
        private CheckBox _cbGrid, _cbHints;
        private ComboBox _cbLevelFile;
        private Label _lblTankSpeedVal, _lblBulletSpeedVal, _lblIntervalVal,
                      _lblTankHealthVal;

        public FormSettings(SettingsManager settings)
        {
            _settings = settings;
            InitForm();
            LoadValues();
        }

        private void InitForm()
        {
            this.Text = "Настройки игры";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(380, 450);
            this.BackColor = Color.FromArgb(40, 40, 40);

            int y = 15;

            y = AddSlider("Скорость танка:", 1, 10,
                ref _tbTankSpeed, ref _lblTankSpeedVal, y);

            y = AddSlider("Скорость снарядов:", 1, 10,
                ref _tbBulletSpeed, ref _lblBulletSpeedVal, y);

            y = AddSlider("Интервал таймера (мс):", 10, 100,
                ref _tbTimerInterval, ref _lblIntervalVal, y);

            y = AddSlider("Здоровье танка:", 1, 10,
                ref _tbTankHealth, ref _lblTankHealthVal, y);

            _cbGrid = new CheckBox { Text = "Показывать сетку поля", ForeColor = Color.LightGray,
                Location = new Point(15, y), AutoSize = true };
            _cbHints = new CheckBox { Text = "Показывать подсказки управления", ForeColor = Color.LightGray,
                Location = new Point(15, y + 26), AutoSize = true };
            this.Controls.Add(_cbGrid);
            this.Controls.Add(_cbHints);
            y += 58;

            // Выбор начального уровня
            var lblLevel = CreateLabel("Начальный уровень:", y);
            this.Controls.Add(lblLevel);
            y += 20;

            _cbLevelFile = new ComboBox
            {
                Bounds = new Rectangle(15, y, 230, 24),
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor = Color.FromArgb(60, 60, 60),
                ForeColor = Color.White
            };

            _cbLevelFile.Items.AddRange(new object[] { "level1.lvl", "level2.lvl", "level3.lvl" });
            this.Controls.Add(_cbLevelFile);
            y += 36;

            var btnOk = new Button
            {
                Text = "Сохранить",
                Bounds = new Rectangle(80, y + 10, 100, 34),
                BackColor = Color.OliveDrab,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            btnOk.Click += BtnOk_Click;
            this.Controls.Add(btnOk);

            var btnCancel = new Button
            {
                Text = "Отмена",
                Bounds = new Rectangle(195, y + 10, 100, 34),
                BackColor = Color.FromArgb(80, 40, 40),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.Cancel
            };
            this.Controls.Add(btnCancel);

            this.ClientSize = new Size(380, y + 60);
            this.AcceptButton = btnOk;
            this.CancelButton = btnCancel;
        }

        private int AddSlider(string labelText, int min, int max,
            ref TrackBar tb, ref Label valLabel, int y)
        {
            var lbl = CreateLabel(labelText, y);
            this.Controls.Add(lbl);
            y += 20;

            var newTb = new TrackBar
            {
                Minimum = min,
                Maximum = max,
                TickFrequency = 1,
                Bounds = new Rectangle(15, y, 290, 36),
                BackColor = Color.FromArgb(40, 40, 40),
            };

            var newLbl = new Label
            {
                Bounds = new Rectangle(315, y + 7, 50, 20),
                ForeColor = Color.OliveDrab,
                Font = new Font("Arial", 10, FontStyle.Bold),
                Text = "5"
            };

            // Сохраняем ссылку локально, чтобы лямбда захватила правильный объект
            TrackBar capturedTb = newTb;
            Label capturedLbl = newLbl;
            capturedTb.ValueChanged += (s, e) => capturedLbl.Text = capturedTb.Value.ToString();

            this.Controls.Add(newTb);
            this.Controls.Add(newLbl);

            tb = newTb;
            valLabel = newLbl;

            return y + 48;
        }

        private Label CreateLabel(string text, int y)
        {
            return new Label
            {
                Text = text,
                ForeColor = Color.LightGray,
                Font = new Font("Arial", 9),
                AutoSize = true,
                Location = new Point(15, y)
            };
        }

        private void LoadValues()
        {
            SetTrackBar(_tbTankSpeed,       _lblTankSpeedVal,  _settings.TankSpeed);
            SetTrackBar(_tbBulletSpeed,     _lblBulletSpeedVal,_settings.BulletSpeed);
            SetTrackBar(_tbTimerInterval,   _lblIntervalVal,   _settings.GameTimerInterval);
            _cbGrid.Checked = _settings.ShowGrid;
            _cbHints.Checked = _settings.ShowHints;
            SetTrackBar(_tbTankHealth,      _lblTankHealthVal, _settings.TankHealth);

            int idx = _cbLevelFile.Items.IndexOf(_settings.LevelFile);
            _cbLevelFile.SelectedIndex = idx >= 0 ? idx : 0;
        }

        private void SetTrackBar(TrackBar tb, Label lbl, int value)
        {
            int clamped = Math.Max(tb.Minimum, Math.Min(tb.Maximum, value));
            tb.Value = clamped;
            lbl.Text = clamped.ToString();
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            _settings.TankSpeed         = _tbTankSpeed.Value;
            _settings.BulletSpeed       = _tbBulletSpeed.Value;
            _settings.GameTimerInterval = _tbTimerInterval.Value;
            _settings.ShowGrid          = _cbGrid.Checked;
            _settings.ShowHints         = _cbHints.Checked;
            _settings.TankHealth        = _tbTankHealth.Value;
            _settings.LevelFile         = _cbLevelFile.SelectedItem?.ToString() ?? "level1.lvl";
        }
    }
}
