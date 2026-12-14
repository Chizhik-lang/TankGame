using System;
using System.Drawing;

namespace TankGame.Core
{
    // Визуальный эффект разрушения: 16 фрагментов плавно расходятся и исчезают.
    public sealed class DestructionEffect
    {
        private readonly Rectangle _bounds;
        private readonly Color _color;
        private int _elapsed;
        public const int Duration = 420;
        public bool IsFinished => _elapsed >= Duration;

        public DestructionEffect(Rectangle bounds, Color color)
        {
            _bounds = bounds;
            _color = color;
        }

        public void Update(int milliseconds)
        {
            _elapsed = Math.Min(Duration, _elapsed + Math.Max(0, milliseconds));
        }

        public void Draw(Graphics g)
        {
            if (IsFinished) return;
            float t = (float)_elapsed / Duration;
            float size = _bounds.Width / 4f;
            using (var brush = new SolidBrush(Color.FromArgb((int)(255 * (1 - t)), _color)))
                for (int row = 0; row < 4; row++)
                    for (int col = 0; col < 4; col++)
                    {
                        float x = _bounds.X + col * size + (col - 1.5f) * 12 * t;
                        float y = _bounds.Y + row * size + (row - 1.5f) * 12 * t;
                        float fragment = size * (1 - 0.6f * t);
                        g.FillRectangle(brush, x, y, fragment, fragment);
                    }
        }
    }
}
