using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using TankGame.Core;
using TankGame.IO;
using TankGame.Objects;

// Standalone checks for the game model; no window is opened.
internal static class GameChecks
{
    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception("FAILED: " + name);
        Console.WriteLine("OK: " + name);
    }

    private static void Invoke(GameEngine engine, string name, params object[] args)
    {
        typeof(GameEngine).GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(engine, args);
    }

    private static void FinishLevel(GameEngine engine)
    {
        foreach (EnemyTank enemy in engine.Enemies)
            Invoke(engine, "DamageEnemy", enemy, enemy.Health);
        Invoke(engine, "CheckEndConditions");
    }

    private static int Main(string[] args)
    {
        string temp = Path.Combine(Path.GetTempPath(), "TankGameChecks_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try
        {
            string stock = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "levels");
            string config = Path.Combine(temp, "settings.cfg");
            var settings = new SettingsManager(config);
            settings.LevelFile = "level2.lvl";
            settings.TankHealth = 7;
            settings.ShowGrid = true;
            settings.ShowHints = false;
            settings.Save();
            var loaded = new SettingsManager(config);
            loaded.Load();
            Check(loaded.ShowGrid && !loaded.ShowHints && loaded.TankHealth == 7 && loaded.LevelFile == "level2.lvl", "settings round trip");
            var input = new InputHandler();
            input.KeyDown(Keys.H);
            Check(input.ShootRequested && input.CurrentBulletType == BulletType.Energy, "fourth type input");
            input.Reset();
            var engine = new GameEngine(input, loaded);
            engine.StartNewGame(stock);
            Check(engine.CurrentLevel == 1 && engine.Tank.Health == 7 && engine.Score == 0, "selected start level and fresh state");
            Check(engine.ShowGrid, "grid setting reaches engine");
            foreach (BulletType type in Enum.GetValues(typeof(BulletType))) engine.AddPlayerBullet(type);
            Check(engine.Bullets.Count == 4 && engine.Bullets[3].Type == BulletType.Energy, "four distinct projectile types");
            engine.Tank.TakeDamage(2);
            FinishLevel(engine);
            int score2 = engine.Score;
            Check(engine.Result == LevelResult.LevelComplete, "level completion");
            engine.GoNextLevel(stock);
            Check(engine.CurrentLevel == 2 && engine.Tank.Health == 5 && engine.TotalScore == score2 && engine.Score == 0, "progress and health carry");
            FinishLevel(engine);
            int final = score2 + engine.Score;
            engine.GoNextLevel(stock);
            engine.GoNextLevel(stock);
            Check(engine.TotalScore == final && engine.Score == 0 && engine.Result == LevelResult.AllLevelsComplete, "final total counted once");
            engine.StartNewGame(stock);
            Check(engine.CurrentLevel == 1 && engine.Tank.Health == 7 && engine.TotalScore == 0, "restart restores health and resets score");

            // An isolated map makes scoring assertions independent of other game objects.
            var lines = new string[10];
            for (int r = 0; r < 10; r++)
            {
                var cells = new string[10];
                for (int c = 0; c < 10; c++) cells[c] = "0";
                if (r == 1) cells[1] = "T";
                if (r == 2) { cells[2] = "1"; cells[3] = "1"; }
                if (r == 7) cells[7] = "E";
                lines[r] = string.Join(" ", cells);
            }
            File.WriteAllLines(Path.Combine(temp, "level1.lvl"), lines);
            loaded.LevelFile = "level1.lvl";
            engine.StartNewGame(temp);
            StaticObject wall = engine.Field[2, 2];
            Invoke(engine, "DamageObject", wall, 2, true);
            Invoke(engine, "DamageObject", wall, 2, true);
            Check(!wall.IsAlive && engine.Score == 10 && engine.Effects.Count == 1, "wall score and effect occur once");
            Invoke(engine, "DamageObject", engine.Field[2, 3], 2, false);
            Check(engine.Score == 10 && engine.Effects.Count == 2, "non-player destruction grants no points");
            var effect = new DestructionEffect(new Rectangle(0, 0, 32, 32), Color.Gray);
            effect.Update(200);
            Check(!effect.IsFinished, "animation remains active");
            effect.Update(220);
            Check(effect.IsFinished, "animation expires");
            EnemyTank target = engine.Enemies[0];
            target.TakeDamage(1);
            var bullets = (List<Bullet>)typeof(GameEngine).GetField("_bullets", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(engine);
            bullets.Add(new Bullet(target.Position, Direction.Right, 1, 2, BulletType.Explosive));
            Invoke(engine, "CheckPlayerBulletCollisions");
            Check(!target.IsAlive && engine.Score == 110, "area effect does not double-count enemy");
            Console.WriteLine("All game checks passed.");
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { Directory.Delete(temp, true); }
    }
}
