using DotAndGame.Shared;
using Microsoft.Maui.Graphics;

namespace DotAndGame.Graphics;

public class GameFieldDrawable : IDrawable
{
    public List<GamePoint> Points { get; } = new();

    public void Draw(ICanvas canvas, RectF dirtyRect)
    {
        canvas.FillColor = Colors.White;
        canvas.FillRectangle(dirtyRect);

        foreach (GamePoint point in Points)
        {
            float x = point.X * dirtyRect.Width;
            float y = point.Y * dirtyRect.Height;

            canvas.FillColor = string.IsNullOrEmpty(point.Color)
                ? Colors.Black
                : Color.FromArgb(point.Color);

            canvas.FillCircle(x, y, 6);
        }
    }
}
