using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using TankGame.Core;
using TankGame.IO;
using TankGame.Objects;

namespace TankGame.Core
{
    public enum Direction  { Up, Down, Left, Right, None }
    public enum BulletType { Standard, ArmorPiercing, Explosive, Energy }

    public enum LevelResult { None, LevelComplete, GameOver, AllLevelsComplete }

    public class GameEngine
    {
        // ── Игровые объекты ──────────────────────────────────────
        private StaticObject[,]   _field;
        private PlayerTank        _tank;
        private readonly List<Bullet>    _bullets      = new List<Bullet>();
        private readonly List<Bullet>    _enemyBullets = new List<Bullet>();
        private readonly List<EnemyTank> _enemies      = new List<EnemyTank>();

        private readonly List<DestructionEffect> _effects = new List<DestructionEffect>();
        public IReadOnlyList<DestructionEffect> Effects => _effects;
        public bool ShowGrid => _settings.ShowGrid;
        private readonly InputHandler    _inputHandler;
        private readonly SettingsManager _settings;

        // ── Прогресс по уровням ──────────────────────────────────
        private static readonly string[] LevelFiles =
            { "level1.lvl", "level2.lvl", "level3.lvl" };

        public int CurrentLevel { get; private set; } = 0;   // 0-based индекс
        public int TotalLevels  => LevelFiles.Length;

        // ── Состояние ────────────────────────────────────────────
        public int         Score        { get; private set; }
        public int         TotalScore   { get; private set; }  // накопленный за все уровни
        public int         BestScore    { get; private set; }
        public LevelResult Result       { get; private set; } = LevelResult.None;
        public bool        IsGameOver   => Result != LevelResult.None;
        public bool        IsPaused     { get; set; }

        public int FieldCols { get; private set; }
        public int FieldRows { get; private set; }
        public int CellSize  { get; private set; } = 32;

        // ── Публичный доступ для рендера ─────────────────────────
        public StaticObject[,]       Field        => _field;
        public PlayerTank            Tank         => _tank;
        public IReadOnlyList<Bullet>     Bullets      => _bullets;
        public IReadOnlyList<Bullet>     EnemyBullets => _enemyBullets;
        public IReadOnlyList<EnemyTank>  Enemies      => _enemies;

        public int EnemiesAlive
        {
            get { int n = 0; foreach (var e in _enemies) if (e.IsAlive) n++; return n; }
        }

        public GameEngine(InputHandler inputHandler, SettingsManager settings)
        {
            _inputHandler = inputHandler;
            _settings     = settings;
        }

        // ── Начать игру с выбранного уровня ────────────────────────
        public void StartNewGame(string levelsDir)
        {
            CurrentLevel = Array.FindIndex(LevelFiles, f => string.Equals(f, _settings.LevelFile, StringComparison.OrdinalIgnoreCase));
            if (CurrentLevel < 0) CurrentLevel = 0;
            _tank = null; // новая игра всегда начинает с полного здоровья
            TotalScore   = 0;
            BestScore    = Math.Max(BestScore, 0);
            LoadLevel(levelsDir);
        }

        // ── Загрузить текущий уровень (вызывается и при переходе) ─
        public void LoadLevel(string levelsDir)
        {
            Score  = 0;
            Result = LevelResult.None;
            IsPaused = false;
            _bullets.Clear();
            _enemyBullets.Clear();
            _enemies.Clear();
            _effects.Clear();
            _inputHandler.Reset();

            string path = Path.Combine(levelsDir, LevelFiles[CurrentLevel]);

            List<Point> enemyStarts;
            Point tankStart;
            _field = LevelLoader.LoadLevel(path, out tankStart, out enemyStarts, _settings);
            FieldRows = _field.GetLength(0);
            FieldCols = _field.GetLength(1);

            // Здоровье игрока сохраняется между уровнями, но сбрасывается в новой игре
            if (_tank == null)
            {
                _tank = new PlayerTank(
                    new Point(tankStart.X * CellSize, tankStart.Y * CellSize),
                    _settings.TankHealth, _settings.TankSpeed, CellSize);
            }
            else
            {
                // Переставляем танк на стартовую позицию нового уровня, HP не трогаем
                _tank.Position  = new Point(tankStart.X * CellSize, tankStart.Y * CellSize);
                _tank.Direction = Direction.Up;
            }

            // Создаём врагов — на каждом уровне они чуть сложнее
            int enemyHp    = 3 + CurrentLevel * 2;   // 3 / 5 / 7
            int enemySpeed = Math.Max(1, _settings.TankSpeed - 1 + CurrentLevel);
            int seed = 100 + CurrentLevel * 17;
            foreach (var ep in enemyStarts)
            {
                _enemies.Add(new EnemyTank(
                    new Point(ep.X * CellSize, ep.Y * CellSize),
                    health: enemyHp, speed: enemySpeed,
                    size:   CellSize, seed: seed++));
            }
        }

        // ── Переход на следующий уровень ─────────────────────────
        public void GoNextLevel(string levelsDir)
        {
            if (Result != LevelResult.LevelComplete) return;
            TotalScore += Score;
            Score = 0;
            if (CurrentLevel + 1 >= TotalLevels)
            {
                Result = LevelResult.AllLevelsComplete;
                UpdateBestScore();
                return;
            }
            CurrentLevel++;
            LoadLevel(levelsDir);
        }

        // ── Игровой цикл ─────────────────────────────────────────
        public void Update()
        {
            if (IsPaused && !IsGameOver) return;
            foreach (var effect in _effects) effect.Update(_settings.GameTimerInterval);
            _effects.RemoveAll(effect => effect.IsFinished);
            if (IsGameOver) return;

            // Движение игрока
            Direction dir = _inputHandler.GetDirection();
            if (dir != Direction.None) MoveTank(dir);

            // Выстрел игрока
            if (_inputHandler.ShootRequested)
            {
                AddPlayerBullet(_inputHandler.CurrentBulletType);
                _inputHandler.ShootRequested = false;
            }

            // Обновление ИИ
            foreach (var enemy in _enemies)
            {
                if (!enemy.IsAlive) continue;
                enemy.Update(_tank, _field, CellSize);
                if (enemy.WantsToShoot) AddEnemyBullet(enemy);
            }

            // Перемещение снарядов
            foreach (var b in _bullets)      b.Move();
            foreach (var b in _enemyBullets) b.Move();

            // Столкновения
            CheckPlayerBulletCollisions();
            CheckEnemyBulletCollisions();

            // Уборка
            _bullets.RemoveAll(b      => !b.IsActive);
            _enemyBullets.RemoveAll(b => !b.IsActive);

            CheckEndConditions();
        }

        // ── Движение игрока ──────────────────────────────────────
        private void MoveTank(Direction dir)
        {
            int dx = 0, dy = 0;
            switch (dir)
            {
                case Direction.Up:    dy = -_tank.Speed; break;
                case Direction.Down:  dy =  _tank.Speed; break;
                case Direction.Left:  dx = -_tank.Speed; break;
                case Direction.Right: dx =  _tank.Speed; break;
            }
            _tank.Direction = dir;

            int nx = _tank.Position.X + dx;
            int ny = _tank.Position.Y + dy;
            var nb = new Rectangle(nx + 2, ny + 2, _tank.Size - 4, _tank.Size - 4);

            if (nx < 0 || ny < 0 ||
                nx + _tank.Size > FieldCols * CellSize ||
                ny + _tank.Size > FieldRows * CellSize) return;

            for (int r = 0; r < FieldRows; r++)
                for (int c = 0; c < FieldCols; c++)
                {
                    var obj = _field[r, c];
                    if (obj == null || !obj.IsSolid || !obj.IsAlive) continue;
                    if (nb.IntersectsWith(obj.Bounds)) return;
                }

            foreach (var e in _enemies)
            {
                if (!e.IsAlive) continue;
                if (nb.IntersectsWith(e.Bounds)) return;
            }

            _tank.Position = new Point(nx, ny);
        }

        // ── Выстрелы ─────────────────────────────────────────────
        public void AddPlayerBullet(BulletType type)
        {
            int bx = _tank.Position.X + _tank.Size / 2 - 4;
            int by = _tank.Position.Y + _tank.Size / 2 - 4;
            int speed, damage;
            switch (type)
            {
                case BulletType.ArmorPiercing:
                    speed = Math.Max(1, _settings.BulletSpeed - 1); damage = 3; break;
                case BulletType.Explosive:
                    speed = Math.Max(1, _settings.BulletSpeed - 2); damage = 2; break;
                case BulletType.Energy:
                    speed = _settings.BulletSpeed; damage = 2; break;
                default:
                    speed = _settings.BulletSpeed; damage = 1; break;
            }
            _bullets.Add(new Bullet(new Point(bx, by), _tank.Direction, speed, damage, type));
        }

        private void AddEnemyBullet(EnemyTank enemy)
        {
            int bx    = enemy.Position.X + enemy.Size / 2 - 4;
            int by    = enemy.Position.Y + enemy.Size / 2 - 4;
            int speed = Math.Max(1, _settings.BulletSpeed - 1);
            _enemyBullets.Add(
                new Bullet(new Point(bx, by), enemy.Direction, speed, 1,
                           BulletType.Standard, isEnemy: true));
        }

        // ── Коллизии снарядов игрока ─────────────────────────────
        private void CheckPlayerBulletCollisions()
        {
            int W = FieldCols * CellSize, H = FieldRows * CellSize;
            foreach (var bullet in _bullets)
            {
                if (!bullet.IsActive) continue;
                if (OutOfBounds(bullet, W, H)) { bullet.IsActive = false; continue; }
                if (HitsField(bullet))          continue;

                foreach (var enemy in _enemies)
                {
                    if (!enemy.IsAlive || !bullet.IsActive) continue;
                    if (!bullet.Bounds.IntersectsWith(enemy.Bounds)) continue;

                    if (bullet.Type == BulletType.Explosive)
                        ApplyExplosive(bullet);
                    else
                        DamageEnemy(enemy, bullet.Damage);
                    bullet.IsActive = false;
                }
            }
        }

        private void ApplyExplosive(Bullet bullet)
        {
            var aoe = new Rectangle(
                bullet.Bounds.X - CellSize * 2, bullet.Bounds.Y - CellSize * 2,
                bullet.Bounds.Width + CellSize * 4, bullet.Bounds.Height + CellSize * 4);

            foreach (var e in _enemies)
            {
                if (e.IsAlive && aoe.IntersectsWith(e.Bounds))
                {
                    DamageEnemy(e, bullet.Damage);
                }
            }
            for (int r = 0; r < FieldRows; r++)
                for (int c = 0; c < FieldCols; c++)
                {
                    var obj = _field[r, c];
                    if (obj == null || !obj.IsAlive || !obj.IsDestructible) continue;
                    if (aoe.IntersectsWith(obj.Bounds))
                    {
                        DamageObject(obj, bullet.Damage, true);
                    }
                }
        }

        // ── Коллизии снарядов врагов ─────────────────────────────
        private void CheckEnemyBulletCollisions()
        {
            int W = FieldCols * CellSize, H = FieldRows * CellSize;
            foreach (var bullet in _enemyBullets)
            {
                if (!bullet.IsActive) continue;
                if (OutOfBounds(bullet, W, H)) { bullet.IsActive = false; continue; }
                if (HitsField(bullet))          continue;

                if (bullet.Bounds.IntersectsWith(_tank.Bounds))
                {
                    _tank.TakeDamage(bullet.Damage);
                    bullet.IsActive = false;
                }
            }
        }

        // ── Вспомогательные ──────────────────────────────────────
        private bool OutOfBounds(Bullet b, int w, int h) =>
            b.Position.X < 0 || b.Position.Y < 0 ||
            b.Position.X + b.Size > w || b.Position.Y + b.Size > h;

        private bool HitsField(Bullet bullet)
        {
            for (int r = 0; r < FieldRows; r++)
                for (int c = 0; c < FieldCols; c++)
                {
                    var obj = _field[r, c];
                    if (obj == null || !obj.IsAlive) continue;
                    if (!bullet.Bounds.IntersectsWith(obj.Bounds)) continue;
                    if (obj.IsDestructible)
                    {
                        if (!bullet.IsEnemy && bullet.Type == BulletType.Explosive)
                            ApplyExplosive(bullet);
                        else
                            DamageObject(obj, bullet.Damage, !bullet.IsEnemy);
                    }
                    bullet.IsActive = false;
                    return true;
                }
            return false;
        }

        // Очки начисляются только при переходе из живого состояния в разрушенное.
        private void DamageEnemy(EnemyTank enemy, int damage)
        {
            if (!enemy.IsAlive) return;
            enemy.TakeDamage(damage);
            if (!enemy.IsAlive) Score += 100 + CurrentLevel * 50;
        }

        private void DamageObject(StaticObject obj, int damage, bool awardPoints)
        {
            if (!obj.IsAlive || !obj.IsDestructible) return;
            obj.TakeDamage(damage);
            if (obj.IsAlive) return;
            if (awardPoints) Score += obj.ScoreValue;
            _effects.Add(new DestructionEffect(obj.Bounds,
                obj is BrickWall ? Color.Firebrick : obj is SteelArmor ? Color.Silver : Color.Gray));
        }

        // ── Условия завершения уровня ────────────────────────────
        private void CheckEndConditions()
        {
            if (_tank.Health <= 0)
            {
                Result = LevelResult.GameOver;
                UpdateBestScore();
                return;
            }

            // Уровень пройден — все враги уничтожены
            if (EnemiesAlive == 0)
            {
                Score += 50 * _tank.Health;   // бонус за оставшееся здоровье
                Result = LevelResult.LevelComplete;
                UpdateBestScore();
            }
        }

        private void UpdateBestScore()
        {
            int total = TotalScore + Score;
            if (total > BestScore) BestScore = total;
        }
    }
}
