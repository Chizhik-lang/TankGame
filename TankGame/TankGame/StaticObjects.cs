using System.Drawing;

namespace TankGame.Objects
{
    /// <summary>
    /// Базовый класс статического объекта игрового поля
    /// </summary>
    public abstract class StaticObject
    {
        public Point Position { get; set; }   // координата верхнего левого угла в пикселях
        protected int _health;
        public int MaxHealth { get; protected set; }
        public int ScoreValue { get; protected set; }
        public bool IsDestructible { get; protected set; }
        public bool IsSolid { get; protected set; }  // непроходимый объект
        public int Size { get; protected set; }

        public bool IsAlive => !IsDestructible || _health > 0;
        public Rectangle Bounds => new Rectangle(Position.X, Position.Y, Size, Size);

        protected StaticObject(Point position, int size)
        {
            Position = position;
            Size = size;
        }

        public virtual void TakeDamage(int damage)
        {
            if (!IsDestructible) return;
            _health -= damage;
            if (_health < 0) _health = 0;
        }

        public abstract void Draw(Graphics g);
    }

    // ─────────────────────────────────────────────────────────────
    // 1. Кирпичная стена — прочность 2, 10 очков
    // ─────────────────────────────────────────────────────────────
    public class BrickWall : StaticObject
    {
        public BrickWall(Point position, int size) : base(position, size)
        {
            _health = MaxHealth = 2;
            ScoreValue = 10;
            IsDestructible = true;
            IsSolid = true;
        }

        public override void Draw(Graphics g)
        {
            if (!IsAlive) return;
            var rect = Bounds;
            float alpha = _health == MaxHealth ? 1f : 0.5f;
            Color baseColor = Color.FromArgb((int)(alpha * 180), 160, 82, 45);
            using (var b = new SolidBrush(Color.Firebrick))
                g.FillRectangle(b, rect);
            // Имитация кирпичной кладки
            using (var pen = new Pen(Color.SaddleBrown, 1))
            {
                int h = Size / 4;
                for (int row = 0; row < 4; row++)
                {
                    int y = rect.Y + row * h;
                    g.DrawLine(pen, rect.X, y, rect.Right, y);
                    int offset = (row % 2 == 0) ? 0 : Size / 2;
                    g.DrawLine(pen, rect.X + offset + Size / 2, y, rect.X + offset + Size / 2, y + h);
                }
            }
            if (_health < MaxHealth)
            {
                using (var brush = new SolidBrush(Color.FromArgb(100, 0, 0, 0)))
                    g.FillRectangle(brush, rect);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 2. Железобетонная стена — прочность 5, 25 очков
    // ─────────────────────────────────────────────────────────────
    public class ConcreteWall : StaticObject
    {
        public ConcreteWall(Point position, int size) : base(position, size)
        {
            _health = MaxHealth = 5;
            ScoreValue = 25;
            IsDestructible = true;
            IsSolid = true;
        }

        public override void Draw(Graphics g)
        {
            if (!IsAlive) return;
            var rect = Bounds;
            using (var b = new SolidBrush(Color.Gray))
                g.FillRectangle(b, rect);
            using (var pen = new Pen(Color.DimGray, 1))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            // Трещины при повреждении
            if (_health < MaxHealth)
            {
                using (var pen = new Pen(Color.Black, 1))
                {
                    g.DrawLine(pen, rect.X + 4, rect.Y + 4, rect.X + 12, rect.Y + 14);
                    g.DrawLine(pen, rect.X + 14, rect.Y + 6, rect.X + 8, rect.Y + 20);
                }
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 3. Стальная броня — прочность 10, 50 очков
    // ─────────────────────────────────────────────────────────────
    public class SteelArmor : StaticObject
    {
        public SteelArmor(Point position, int size) : base(position, size)
        {
            _health = MaxHealth = 10;
            ScoreValue = 50;
            IsDestructible = true;
            IsSolid = true;
        }

        public override void Draw(Graphics g)
        {
            if (!IsAlive) return;
            var rect = Bounds;
            using (var b = new SolidBrush(Color.SlateGray))
                g.FillRectangle(b, rect);
            // Крест-риска
            using (var pen = new Pen(Color.LightGray, 2))
            {
                int m = Size / 4;
                g.DrawLine(pen, rect.X + m, rect.Y + Size / 2, rect.Right - m, rect.Y + Size / 2);
                g.DrawLine(pen, rect.X + Size / 2, rect.Y + m, rect.X + Size / 2, rect.Bottom - m);
            }
            using (var pen = new Pen(Color.DarkSlateGray, 1))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
            // Индикатор прочности
            int barWidth = (int)((float)_health / MaxHealth * (Size - 4));
            using (var b = new SolidBrush(Color.Lime))
                g.FillRectangle(b, rect.X + 2, rect.Bottom - 5, barWidth, 3);
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 4. Вода / болото — непреодолимое препятствие, неразрушаемое
    // ─────────────────────────────────────────────────────────────
    public class WaterTile : StaticObject
    {
        public WaterTile(Point position, int size) : base(position, size)
        {
            _health = MaxHealth = 0;
            ScoreValue = 0;
            IsDestructible = false;
            IsSolid = true;
        }

        public override void Draw(Graphics g)
        {
            var rect = Bounds;
            using (var b = new SolidBrush(Color.SteelBlue))
                g.FillRectangle(b, rect);
            // Волны
            using (var pen = new Pen(Color.LightCyan, 1))
            {
                int y = rect.Y + Size / 3;
                g.DrawArc(pen, rect.X + 2, y - 3, 10, 6, 180, 180);
                g.DrawArc(pen, rect.X + 14, y - 3, 10, 6, 180, 180);
                y += Size / 3;
                g.DrawArc(pen, rect.X + 8, y - 3, 10, 6, 180, 180);
            }
        }
    }

    // ─────────────────────────────────────────────────────────────
    // 5. Непробиваемая стена — абсолютно неразрушаема
    // ─────────────────────────────────────────────────────────────
    public class SolidWall : StaticObject
    {
        public SolidWall(Point position, int size) : base(position, size)
        {
            _health = MaxHealth = int.MaxValue;
            ScoreValue = 0;
            IsDestructible = false;
            IsSolid = true;
        }

        public override void TakeDamage(int damage) { /* неуязвима */ }

        public override void Draw(Graphics g)
        {
            var rect = Bounds;
            using (var b = new SolidBrush(Color.FromArgb(40, 40, 40)))
                g.FillRectangle(b, rect);
            using (var pen = new Pen(Color.DimGray, 1))
                g.DrawRectangle(pen, rect.X, rect.Y, rect.Width - 1, rect.Height - 1);
        }
    }
}
