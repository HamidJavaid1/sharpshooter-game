using System;

namespace SharpShooter.Models
{
    public class Explosion
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Radius { get; set; }
        public int Life { get; set; }
        public bool FromPlayer { get; set; }

        public Explosion(int x, int y, bool fromPlayer)
        {
            X = x;
            Y = y;
            Radius = 10;
            Life = 30;
            FromPlayer = fromPlayer;
        }
    }
}
