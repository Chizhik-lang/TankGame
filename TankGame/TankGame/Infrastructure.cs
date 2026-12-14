using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using TankGame.Core;
using TankGame.Objects;

namespace TankGame.IO
{
    // ═══════════════════════════════════════════════════════════
    // InputHandler
    // ═══════════════════════════════════════════════════════════
    public class InputHandler
    {
        private readonly System.Collections.Generic.HashSet<Keys> _pressed
            = new System.Collections.Generic.HashSet<Keys>();

        public bool       ShootRequested    { get; set; }
        public BulletType CurrentBulletType { get; private set; } = BulletType.Standard;

        public void KeyDown(Keys key)
        {
            _pressed.Add(key);
            switch (key)
            {
                case Keys.Space:
                    ShootRequested    = true;
                    CurrentBulletType = BulletType.Standard;
                    break;
                case Keys.F:
                    ShootRequested    = true;
                    CurrentBulletType = BulletType.ArmorPiercing;
                    break;
                case Keys.G:
                    ShootRequested    = true;
                    CurrentBulletType = BulletType.Explosive;
                    break;
                case Keys.H:
                    ShootRequested = true;
                    CurrentBulletType = BulletType.Energy;
                    break;
                case Keys.D4: CurrentBulletType = BulletType.Energy; break;
                case Keys.D1: CurrentBulletType = BulletType.Standard;       break;
                case Keys.D2: CurrentBulletType = BulletType.ArmorPiercing;  break;
                case Keys.D3: CurrentBulletType = BulletType.Explosive;      break;
            }
        }

        public void Reset()
        {
            _pressed.Clear();
            ShootRequested = false;
            CurrentBulletType = BulletType.Standard;
        }

        public void KeyUp(Keys key) => _pressed.Remove(key);

        public Direction GetDirection()
        {
            if (_pressed.Contains(Keys.Up)    || _pressed.Contains(Keys.W)) return Direction.Up;
            if (_pressed.Contains(Keys.Down)  || _pressed.Contains(Keys.S)) return Direction.Down;
            if (_pressed.Contains(Keys.Left)  || _pressed.Contains(Keys.A)) return Direction.Left;
            if (_pressed.Contains(Keys.Right) || _pressed.Contains(Keys.D)) return Direction.Right;
            return Direction.None;
        }
    }

    // ═══════════════════════════════════════════════════════════
    // LevelLoader  —  теперь читает 'E' как позицию врага
    // ═══════════════════════════════════════════════════════════
    public static class LevelLoader
    {
        public static StaticObject[,] LoadLevel(
            string path,
            out Point tankStart,
            out List<Point> enemyStarts,
            SettingsManager settings)
        {
            tankStart   = new Point(1, 1);
            enemyStarts = new List<Point>();
            int cellSize = 32;

            if (!File.Exists(path))
                return GenerateDefaultLevel(out tankStart, out enemyStarts, settings, cellSize);

            var lines   = File.ReadAllLines(path);
            int rows    = lines.Length;
            int maxCols = 0;
            foreach (var line in lines)
                maxCols = Math.Max(maxCols, line.Split(' ').Length);

            var field = new StaticObject[rows, maxCols];

            for (int r = 0; r < rows; r++)
            {
                var tokens = lines[r].Split(' ');
                for (int c = 0; c < tokens.Length; c++)
                {
                    string tok = tokens[c].Trim();
                    var pos    = new Point(c * cellSize, r * cellSize);

                    if (tok == "T") { tankStart = new Point(c, r); continue; }
                    if (tok == "E") { enemyStarts.Add(new Point(c, r)); continue; }

                    field[r, c] = ParseSymbol(tok, pos, cellSize);
                }
            }
            return field;
        }

        private static StaticObject ParseSymbol(string sym, Point pos, int cellSize)
        {
            switch (sym)
            {
                case "1": return new BrickWall(pos,    cellSize);
                case "2": return new ConcreteWall(pos, cellSize);
                case "3": return new SteelArmor(pos,   cellSize);
                case "4": return new WaterTile(pos,    cellSize);
                case "5": return new SolidWall(pos,    cellSize);
                default:  return null;
            }
        }

        private static StaticObject[,] GenerateDefaultLevel(
            out Point tankStart,
            out List<Point> enemyStarts,
            SettingsManager s,
            int cellSize)
        {
            int rows = s.FieldSizeY, cols = s.FieldSizeX;
            var field   = new StaticObject[rows, cols];
            tankStart   = new Point(1, 1);
            enemyStarts = new List<Point>();

            var rng = new Random(42);

            // Граница
            for (int c = 0; c < cols; c++)
            {
                field[0,       c] = new SolidWall(new Point(c * cellSize, 0),                        cellSize);
                field[rows - 1, c] = new SolidWall(new Point(c * cellSize, (rows - 1) * cellSize),   cellSize);
            }
            for (int r = 1; r < rows - 1; r++)
            {
                field[r, 0]        = new SolidWall(new Point(0,                    r * cellSize), cellSize);
                field[r, cols - 1] = new SolidWall(new Point((cols - 1) * cellSize, r * cellSize), cellSize);
            }

            // Случайные объекты
            for (int r = 1; r < rows - 1; r++)
                for (int c = 1; c < cols - 1; c++)
                {
                    if (r < 3 && c < 3) continue;
                    if (c == cols - 3 && (r == 1 || r == rows - 2)) continue;
                    if (field[r, c] != null) continue;
                    int roll = rng.Next(100);
                    var pos  = new Point(c * cellSize, r * cellSize);
                    if      (roll < 25) field[r, c] = new BrickWall(pos,    cellSize);
                    else if (roll < 38) field[r, c] = new ConcreteWall(pos, cellSize);
                    else if (roll < 44) field[r, c] = new SteelArmor(pos,   cellSize);
                    else if (roll < 48) field[r, c] = new WaterTile(pos,    cellSize);
                }

            // 2 врага по углам
            enemyStarts.Add(new Point(cols - 3, 1));
            enemyStarts.Add(new Point(cols - 3, rows - 2));

            return field;
        }
    }

    // ═══════════════════════════════════════════════════════════
    // SettingsManager
    // ═══════════════════════════════════════════════════════════
    public class SettingsManager
    {
        private readonly string _configPath;

        public int    TankSpeed         { get; set; } = 3;
        public int    BulletSpeed       { get; set; } = 6;
        public int    GameTimerInterval { get; set; } = 16;
        public int    FieldSizeX        { get; set; } = 20;
        public int    FieldSizeY        { get; set; } = 15;
        public int    TankHealth        { get; set; } = 5;
        public string LevelFile         { get; set; } = "level1.lvl";
        public bool ShowGrid { get; set; } = false;
        public bool ShowHints { get; set; } = true;

        public SettingsManager(string configPath) => _configPath = configPath;

        public void Load()
        {
            if (!File.Exists(_configPath)) { Save(); return; }
            foreach (var line in File.ReadAllLines(_configPath))
            {
                var parts = line.Split('=');
                if (parts.Length != 2) continue;
                string key = parts[0].Trim(), val = parts[1].Trim();
                switch (key)
                {
                    case "TankSpeed":         if (int.TryParse(val, out int ts)) TankSpeed         = Clamp(ts, 1, 10);    break;
                    case "BulletSpeed":       if (int.TryParse(val, out int bs)) BulletSpeed       = Clamp(bs, 1, 10);    break;
                    case "GameTimerInterval": if (int.TryParse(val, out int gi)) GameTimerInterval = Clamp(gi, 10, 100);  break;
                    case "FieldSizeX":        if (int.TryParse(val, out int fx)) FieldSizeX        = Clamp(fx, 10, 30);   break;
                    case "FieldSizeY":        if (int.TryParse(val, out int fy)) FieldSizeY        = Clamp(fy, 10, 25);   break;
                    case "TankHealth":        if (int.TryParse(val, out int th)) TankHealth        = Clamp(th, 1, 10);    break;
                    case "LevelFile":         LevelFile = val; break;
                    case "ShowGrid": if (bool.TryParse(val, out bool grid)) ShowGrid = grid; break;
                    case "ShowHints": if (bool.TryParse(val, out bool hints)) ShowHints = hints; break;
                }
            }
        }

        public void Save()
        {
            using (var sw = new StreamWriter(_configPath))
            {
                sw.WriteLine($"TankSpeed={TankSpeed}");
                sw.WriteLine($"BulletSpeed={BulletSpeed}");
                sw.WriteLine($"GameTimerInterval={GameTimerInterval}");
                sw.WriteLine($"FieldSizeX={FieldSizeX}");
                sw.WriteLine($"FieldSizeY={FieldSizeY}");
                sw.WriteLine($"TankHealth={TankHealth}");
                sw.WriteLine($"LevelFile={LevelFile}");
                sw.WriteLine($"ShowGrid={ShowGrid}");
                sw.WriteLine($"ShowHints={ShowHints}");
            }
        }

        private static int Clamp(int v, int min, int max) =>
            v < min ? min : v > max ? max : v;
    }

    // ═══════════════════════════════════════════════════════════
    // GameRenderer  —  теперь рисует врагов и их снаряды
    // ═══════════════════════════════════════════════════════════
    public class GameRenderer
    {
        private readonly GameEngine _engine;

        public GameRenderer(GameEngine engine) => _engine = engine;

        public void Render(Graphics g, Rectangle gamePanelBounds)
        {
            using (var bg = new SolidBrush(Color.FromArgb(30, 30, 30)))
                g.FillRectangle(bg, gamePanelBounds);

            if (_engine.Field == null) return;

            if (_engine.ShowGrid)
                using (var pen = new Pen(Color.FromArgb(55, 55, 55)))
                {
                    for (int x = _engine.CellSize; x < gamePanelBounds.Width; x += _engine.CellSize)
                        g.DrawLine(pen, x, 0, x, gamePanelBounds.Height);
                    for (int y = _engine.CellSize; y < gamePanelBounds.Height; y += _engine.CellSize)
                        g.DrawLine(pen, 0, y, gamePanelBounds.Width, y);
                }

            // Статические объекты
            for (int r = 0; r < _engine.FieldRows; r++)
                for (int c = 0; c < _engine.FieldCols; c++)
                {
                    var obj = _engine.Field[r, c];
                    if (obj != null && obj.IsAlive) obj.Draw(g);
                }

            foreach (var effect in _engine.Effects) effect.Draw(g);

            // Снаряды игрока
            foreach (var b in _engine.Bullets)
                if (b.IsActive) b.Draw(g);

            // Снаряды врагов
            foreach (var b in _engine.EnemyBullets)
                if (b.IsActive) b.Draw(g);

            // Враги
            foreach (var e in _engine.Enemies)
                if (e.IsAlive) e.Draw(g);

            // Танк игрока
            if (_engine.Tank != null) _engine.Tank.Draw(g);
        }
    }
}
