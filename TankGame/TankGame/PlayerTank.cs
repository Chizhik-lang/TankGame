using System.Drawing;
using TankGame.Core;

namespace TankGame.Core
{
    /// <summary>
    /// Класс управляемого танка игрока
    /// </summary>
    public class PlayerTank
    {
        public Point Position { get; set; }
        public Direction Direction { get; set; }
        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public int Speed { get; private set; }
        public int Size { get; private set; }

        public Rectangle Bounds => new Rectangle(Position.X, Position.Y, Size, Size);

        public PlayerTank(Point startPosition, int health, int speed, int size)
        {
            Position = startPosition;
            Health = MaxHealth = health;
            Speed = speed;
            Size = size;
            Direction = Direction.Up;
        }

        public void TakeDamage(int dmg)
        {
            Health -= dmg;
            if (Health < 0) Health = 0;
        }

        public void Draw(Graphics g)
        {
            int x = Position.X, y = Position.Y, s = Size;

            // Корпус танка
            using (var bodyBrush = new SolidBrush(Color.OliveDrab))
                g.FillRectangle(bodyBrush, x + 4, y + 4, s - 8, s - 8);

            // Гусеницы
            using (var trackBrush = new SolidBrush(Color.DarkGray))
            {
                g.FillRectangle(trackBrush, x, y + 4, 6, s - 8);
                g.FillRectangle(trackBrush, x + s - 6, y + 4, 6, s - 8);
            }

            // Башня
            int cx = x + s / 2, cy = y + s / 2;
            using (var turretBrush = new SolidBrush(Color.DarkOliveGreen))
                g.FillEllipse(turretBrush, cx - 7, cy - 7, 14, 14);

            // Ствол в зависимости от направления
            using (var pen = new Pen(Color.DarkGray, 3))
            {
                switch (Direction)
                {
                    case Direction.Up:    g.DrawLine(pen, cx, cy, cx, y + 2); break;
                    case Direction.Down:  g.DrawLine(pen, cx, cy, cx, y + s - 2); break;
                    case Direction.Left:  g.DrawLine(pen, cx, cy, x + 2, cy); break;
                    case Direction.Right: g.DrawLine(pen, cx, cy, x + s - 2, cy); break;
                }
            }

            // Контур
            using (var pen = new Pen(Color.Black, 1))
                g.DrawRectangle(pen, x + 4, y + 4, s - 8, s - 8);
        }
    }
}
