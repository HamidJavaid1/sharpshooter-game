using System;

namespace SharpShooter.Models
{
    public enum PowerUpType { Health, Bomb, Upgrade, Shield }

    public class PowerUp
    {
        public int X { get; set; }
        public int Y { get; set; }
        public PowerUpType Type { get; set; }

        public PowerUp(int x, int y, PowerUpType type)
        {
            X = x;
            Y = y;
            Type = type;
        }
    }
}
