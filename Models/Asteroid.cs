using System;

namespace SharpShooter.Models
{
    public class Asteroid
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Size { get; set; }
        public int Health { get; set; }
        public int Speed { get; set; }
        public float Rotation { get; set; }

        public Asteroid(int x, int y, int size)
        {
            X = x;
            Y = y;
            Size = size;
            Health = size / 20;
            Speed = 3;
            Rotation = 0;
        }
    }
}
