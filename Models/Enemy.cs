using System;
using System.Drawing;

namespace SharpShooter.Models
{
    public enum EnemyType { Fighter = 1, Kamikaze = 2, Sniper = 3 }

    public class Enemy
    {
        public int X { get; set; }
        public int Y { get; set; }
        public Image Img { get; set; }
        public int Health { get; set; }
        public EnemyType Type { get; set; }

        public Enemy(int x, int y, Image img, EnemyType type, int health = 1)
        {
            X = x;
            Y = y;
            Img = img;
            Type = type;
            Health = health;
        }
    }
}
