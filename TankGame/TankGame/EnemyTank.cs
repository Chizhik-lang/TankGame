using System;
using System.Collections.Generic;
using System.Drawing;
using TankGame.Core;
using TankGame.Objects;

namespace TankGame.Core
{
    /// <summary>
    /// Состояния ИИ противника
    /// </summary>
    public enum EnemyState { Patrol, Chase, Shoot, Evade }

    /// <summary>
    /// Танк-противник с простым искусственным интеллектом.
    /// Поведение:
    ///   Patrol — движется по случайному маршруту;
    ///   Chase  — игрок замечен в зоне видимости, разворачивается к нему;
    ///   Shoot  — выстрел в направлении игрока;
    ///   Evade  — получил урон, пытается уйти за укрытие.
    /// </summary>
    public class EnemyTank
    {
        // ── Позиция и геометрия ──────────────────────────────────
        public Point     Position  { get; set; }
        public Direction Direction { get; set; }
        public int       Health    { get; private set; }
        public int       MaxHealth { get; private set; }
        public int       Size      { get; private set; }
        public bool      IsAlive   => Health > 0;
        public Rectangle Bounds    => new Rectangle(Position.X, Position.Y, Size, Size);

        // ── Параметры ────────────────────────────────────────────
        public int Speed         { get; private set; }
        public int VisionRange   { get; private set; }   // пикселей
        public int ShootCooldown { get; private set; }   // тиков между выстрелами

        // ── Внутреннее состояние ─────────────────────────────────
        public  EnemyState State           { get; private set; } = EnemyState.Patrol;
        private int        _shootTimer     = 0;
        private int        _patrolTimer    = 0;
        private int        _evadeTimer     = 0;
        private Direction  _patrolDir      = Direction.Right;
        private readonly Random _rng;

        // ── Запрос выстрела (читается GameEngine'ом) ─────────────
        public bool WantsToShoot { get; set; }

        public EnemyTank(Point startPosition, int health, int speed, int size, int seed = 0)
        {
            Position  = startPosition;
            Health    = MaxHealth = health;
            Speed     = speed;
            Size      = size;
            Direction = Direction.Down;
            VisionRange   = size * 7;   // ~7 клеток
            ShootCooldown = 45;         // ~¾ секунды при 60 fps
            _rng = new Random(seed == 0 ? Environment.TickCount : seed);
            _patrolDir = RandomDirection();
        }

        // ────────────────────────────────────────────────────────
        // Главный метод обновления ИИ
        // ────────────────────────────────────────────────────────
        public void Update(PlayerTank player, StaticObject[,] field, int cellSize)
        {
            if (!IsAlive) return;

            _shootTimer  = Math.Max(0, _shootTimer  - 1);
            _evadeTimer  = Math.Max(0, _evadeTimer  - 1);
            _patrolTimer = Math.Max(0, _patrolTimer - 1);

            WantsToShoot = false;

            bool playerVisible = CanSeePlayer(player, field, cellSize);

            // ── Выбор состояния ──────────────────────────────────
            if (_evadeTimer > 0)
            {
                State = EnemyState.Evade;
            }
            else if (playerVisible)
            {
                Direction dirToPlayer = GetDirectionToPlayer(player);
                if (Direction == dirToPlayer && _shootTimer == 0)
                    State = EnemyState.Shoot;
                else
                    State = EnemyState.Chase;
            }
            else
            {
                State = EnemyState.Patrol;
            }

            // ── Выполнение состояния ─────────────────────────────
            switch (State)
            {
                case EnemyState.Patrol:
                    DoPatrol(field, cellSize);
                    break;

                case EnemyState.Chase:
                    DoChase(player, field, cellSize);
                    break;

                case EnemyState.Shoot:
                    WantsToShoot = true;
                    _shootTimer  = ShootCooldown;
                    break;

                case EnemyState.Evade:
                    DoEvade(field, cellSize);
                    break;
            }
        }

        // ────────────────────────────────────────────────────────
        // Патрулирование — движение в случайном направлении,
        // при столкновении — смена направления
        // ────────────────────────────────────────────────────────
        private void DoPatrol(StaticObject[,] field, int cellSize)
        {
            if (_patrolTimer == 0)
            {
                _patrolDir   = RandomDirection();
                _patrolTimer = 30 + _rng.Next(60);
            }

            if (!TryMove(_patrolDir, field, cellSize))
            {
                _patrolDir   = RandomDirection();
                _patrolTimer = 20;
            }
        }

        // ────────────────────────────────────────────────────────
        // Преследование — разворачиваемся к игроку и движемся
        // ────────────────────────────────────────────────────────
        private void DoChase(PlayerTank player, StaticObject[,] field, int cellSize)
        {
            Direction wanted = GetDirectionToPlayer(player);
            Direction = wanted;
            if (!TryMove(wanted, field, cellSize))
            {
                // Путь заблокирован — пробуем боковые направления
                Direction alt = TurnRight(wanted);
                if (!TryMove(alt, field, cellSize))
                    TryMove(TurnLeft(wanted), field, cellSize);
            }
        }

        // ────────────────────────────────────────────────────────
        // Уклонение — движемся перпендикулярно текущему направлению
        // ────────────────────────────────────────────────────────
        private void DoEvade(StaticObject[,] field, int cellSize)
        {
            Direction evadeDir = (_rng.Next(2) == 0)
                ? TurnLeft(Direction)
                : TurnRight(Direction);
            if (!TryMove(evadeDir, field, cellSize))
                TryMove(Opposite(evadeDir), field, cellSize);
        }

        // ────────────────────────────────────────────────────────
        // Попытка переместиться — возвращает true при успехе
        // ────────────────────────────────────────────────────────
        public bool TryMove(Direction dir, StaticObject[,] field, int cellSize)
        {
            Direction = dir;

            int dx = 0, dy = 0;
            switch (dir)
            {
                case Direction.Up:    dy = -Speed; break;
                case Direction.Down:  dy =  Speed; break;
                case Direction.Left:  dx = -Speed; break;
                case Direction.Right: dx =  Speed; break;
            }

            int rows = field.GetLength(0);
            int cols = field.GetLength(1);
            int nx   = Position.X + dx;
            int ny   = Position.Y + dy;

            // Границы поля
            if (nx < 0 || ny < 0 ||
                nx + Size > cols * cellSize ||
                ny + Size > rows * cellSize)
                return false;

            var newBounds = new Rectangle(nx + 2, ny + 2, Size - 4, Size - 4);

            // Статические объекты
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    var obj = field[r, c];
                    if (obj == null || !obj.IsSolid || !obj.IsAlive) continue;
                    if (newBounds.IntersectsWith(obj.Bounds)) return false;
                }

            Position = new Point(nx, ny);
            return true;
        }

        // ────────────────────────────────────────────────────────
        // Проверка прямой видимости игрока (луч без стен между ними)
        // ────────────────────────────────────────────────────────
        private bool CanSeePlayer(PlayerTank player, StaticObject[,] field, int cellSize)
        {
            int ex = Position.X + Size / 2;
            int ey = Position.Y + Size / 2;
            int px = player.Position.X + player.Size / 2;
            int py = player.Position.Y + player.Size / 2;

            float dist = (float)Math.Sqrt((px - ex) * (px - ex) + (py - ey) * (py - ey));
            if (dist > VisionRange) return false;

            // Только по горизонтали или вертикали (прямой луч)
            bool sameRow = Math.Abs(ey - py) < cellSize;
            bool sameCol = Math.Abs(ex - px) < cellSize;
            if (!sameRow && !sameCol) return false;

            // Проверяем нет ли стены на пути
            int steps = (int)(dist / (cellSize / 2));
            for (int i = 1; i < steps; i++)
            {
                float t  = (float)i / steps;
                int   cx = (int)(ex + (px - ex) * t);
                int   cy = (int)(ey + (py - ey) * t);
                int   col = cx / cellSize;
                int   row = cy / cellSize;
                if (row < 0 || row >= field.GetLength(0) ||
                    col < 0 || col >= field.GetLength(1)) continue;
                var obj = field[row, col];
                if (obj != null && obj.IsSolid && obj.IsAlive) return false;
            }
            return true;
        }

        public void TakeDamage(int dmg)
        {
            Health -= dmg;
            if (Health < 0) Health = 0;
            _evadeTimer = 40; // после урона — уклоняемся
        }

        // ────────────────────────────────────────────────────────
        // Вспомогательные методы
        // ────────────────────────────────────────────────────────
        private Direction GetDirectionToPlayer(PlayerTank player)
        {
            int dx = (player.Position.X + player.Size / 2) - (Position.X + Size / 2);
            int dy = (player.Position.Y + player.Size / 2) - (Position.Y + Size / 2);
            return Math.Abs(dx) > Math.Abs(dy)
                ? (dx > 0 ? Direction.Right : Direction.Left)
                : (dy > 0 ? Direction.Down  : Direction.Up);
        }

        private Direction RandomDirection()
        {
            switch (_rng.Next(4))
            {
                case 0: return Direction.Up;
                case 1: return Direction.Down;
                case 2: return Direction.Left;
                default: return Direction.Right;
            }
        }

        private static Direction TurnRight(Direction d)
        {
            switch (d)
            {
                case Direction.Up:    return Direction.Right;
                case Direction.Right: return Direction.Down;
                case Direction.Down:  return Direction.Left;
                default:              return Direction.Up;
            }
        }

        private static Direction TurnLeft(Direction d)
        {
            switch (d)
            {
                case Direction.Up:    return Direction.Left;
                case Direction.Left:  return Direction.Down;
                case Direction.Down:  return Direction.Right;
                default:              return Direction.Up;
            }
        }

        private static Direction Opposite(Direction d)
        {
            switch (d)
            {
                case Direction.Up:    return Direction.Down;
                case Direction.Down:  return Direction.Up;
                case Direction.Left:  return Direction.Right;
                default:              return Direction.Left;
            }
        }

        // ────────────────────────────────────────────────────────
        // Отрисовка
        // ────────────────────────────────────────────────────────
        public void Draw(Graphics g)
        {
            if (!IsAlive) return;

            int x = Position.X, y = Position.Y, s = Size;

            // Корпус — красноватый, чтобы отличался от игрока
            using (var bodyBrush = new SolidBrush(Color.DarkRed))
                g.FillRectangle(bodyBrush, x + 4, y + 4, s - 8, s - 8);

            // Гусеницы
            using (var trackBrush = new SolidBrush(Color.FromArgb(80, 80, 80)))
            {
                g.FillRectangle(trackBrush, x, y + 4, 6, s - 8);
                g.FillRectangle(trackBrush, x + s - 6, y + 4, 6, s - 8);
            }

            // Башня
            int cx = x + s / 2, cy = y + s / 2;
            using (var turretBrush = new SolidBrush(Color.Firebrick))
                g.FillEllipse(turretBrush, cx - 7, cy - 7, 14, 14);

            // Ствол
            using (var pen = new Pen(Color.DarkGray, 3))
            {
                switch (Direction)
                {
                    case Direction.Up:    g.DrawLine(pen, cx, cy, cx, y + 2);     break;
                    case Direction.Down:  g.DrawLine(pen, cx, cy, cx, y + s - 2); break;
                    case Direction.Left:  g.DrawLine(pen, cx, cy, x + 2, cy);     break;
                    case Direction.Right: g.DrawLine(pen, cx, cy, x + s - 2, cy); break;
                }
            }

            // Контур
            using (var pen = new Pen(Color.Black, 1))
                g.DrawRectangle(pen, x + 4, y + 4, s - 8, s - 8);

            // Шкала здоровья над танком
            int barW   = s;
            int filled = (int)((float)Health / MaxHealth * barW);
            using (var bgBrush = new SolidBrush(Color.DarkRed))
                g.FillRectangle(bgBrush, x, y - 6, barW, 4);
            using (var hpBrush = new SolidBrush(Color.Lime))
                g.FillRectangle(hpBrush, x, y - 6, filled, 4);

            // Индикатор состояния ИИ (для отладки, можно убрать)
            // string stateText = State.ToString()[0].ToString();
            // using (var f = new Font("Arial", 7))
            // using (var b = new SolidBrush(Color.White))
            //     g.DrawString(stateText, f, b, x + 1, y + 1);
        }
    }
}
