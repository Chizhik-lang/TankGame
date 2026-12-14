using System.Drawing;
using TankGame.Core;

namespace TankGame.Core
{
    public class Bullet
    {
        public Point     Position  { get; set; }
        public Direction Direction { get; }
        public int       Speed     { get; }
        public int       Damage    { get; }
        public BulletType Type     { get; }
        public bool      IsEnemy   { get; }
        public bool      IsActive  { get; set; }
        public int       Size      => 8;

        public Rectangle Bounds => new Rectangle(Position.X, Position.Y, Size, Size);

        public Bullet(Point position, Direction direction, int speed,
                      int damage, BulletType type, bool isEnemy = false)
        {
            Position  = position;
            Direction = direction;
            Speed     = speed;
            Damage    = damage;
            Type      = type;
            IsEnemy   = isEnemy;
            IsActive  = true;
        }

        public void Move()
        {
            int dx = 0, dy = 0;
            switch (Direction)
            {
                case Direction.Up:    dy = -Speed; break;
                case Direction.Down:  dy =  Speed; break;
                case Direction.Left:  dx = -Speed; break;
                case Direction.Right: dx =  Speed; break;
            }
            Position = new Point(Position.X + dx, Position.Y + dy);
        }

        public void Draw(Graphics g)
        {
            Color c;
            if (IsEnemy)
            {
                c = Color.OrangeRed;
            }
            else
            {
                switch (Type)
                {
                    case BulletType.ArmorPiercing: c = Color.Silver;    break;
                    case BulletType.Explosive:     c = Color.Orange;    break;
                    case BulletType.Energy:        c = Color.DeepSkyBlue; break;
                    default:                       c = Color.Yellow;    break;
                }
            }
            if (!IsEnemy && Type == BulletType.Energy)
                using (var glow = new SolidBrush(Color.FromArgb(95, c)))
                    g.FillEllipse(glow, Position.X - 3, Position.Y - 3, Size + 6, Size + 6);
            using (var brush = new SolidBrush(c))
                g.FillEllipse(brush, Position.X, Position.Y, Size, Size);
            using (var pen = new Pen(Color.Black, 1))
                g.DrawEllipse(pen, Position.X, Position.Y, Size, Size);
        }
    }
}
