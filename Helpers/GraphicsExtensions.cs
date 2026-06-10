using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace SharpShooter.Helpers
{
    public static class GraphicsExtensions
    {
        public static void FillRoundedRectangle(this Graphics g, Brush brush, Rectangle rect, int radius)
        {
            using (GraphicsPath path = RoundedRect(rect, radius))
                g.FillPath(brush, path);
        }

        public static void DrawRoundedRectangle(this Graphics g, Pen pen, Rectangle rect, int radius)
        {
            using (GraphicsPath path = RoundedRect(rect, radius))
                g.DrawPath(pen, path);
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle corner = new Rectangle(bounds.Location, size);
            GraphicsPath path = new GraphicsPath();

            if (radius == 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(corner, 180, 90);
            corner.X = bounds.Right - diameter;
            path.AddArc(corner, 270, 90);
            corner.Y = bounds.Bottom - diameter;
            path.AddArc(corner, 0, 90);
            corner.X = bounds.Left;
            path.AddArc(corner, 90, 90);
            path.CloseFigure();
            return path;
        }
    }
}
