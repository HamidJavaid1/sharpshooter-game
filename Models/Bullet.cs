using System;

namespace SharpShooter.Models
{
    public class Bullet
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Speed { get; set; }
        public int HorizontalSpeed { get; set; }
        public bool IsExplosive { get; set; }

        public Bullet(int x, int y, int speed, int hSpeed = 0, bool explosive = false)
        {
            X = x;
            Y = y;
            Speed = speed;
            HorizontalSpeed = hSpeed;
            IsExplosive = explosive;
        }
    }
}
