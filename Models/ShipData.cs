using System;
using System.Drawing;

namespace SharpShooter.Models
{
    public class ShipData
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public Image Img { get; set; }
        public int Speed { get; set; }
        public int FireRate { get; set; }
        public int MaxHealth { get; set; }

        public ShipData(string name, string desc, Image img, int speed, int fr, int hp)
        {
            Name = name;
            Description = desc;
            Img = img;
            Speed = speed;
            FireRate = fr;
            MaxHealth = hp;
        }
    }
}
