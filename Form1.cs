using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.IO;
using SharpShooter.Models;
using SharpShooter.Helpers;

namespace SharpShooter
{
    public enum GameState { Start, Selection, Playing, Paused, GameOver }

    public partial class Form1 : Form
    {
        private System.Windows.Forms.Timer gameTimer;
        private Image playerImage;
        private Image[] enemyImages;
        private List<Bullet> playerBullets;
        private List<Bullet> enemyBullets;
        private List<Enemy> enemies;
        private List<PowerUp> powerUps;
        private List<Explosion> explosions;
        private List<Point> stars;
        private Random random;
        
        private Point playerPos;
        private int playerSpeed = 15;
        private int fireRate = 3;
        private int fireCooldown = 0;
        private int score = 0;
        private int highScore = 0;
        private GameState currentState = GameState.Start;
        
        private HashSet<Keys> pressedKeys;
        
        private int screenWidth = 1000;
        private int screenHeight = 800;
        private int starScrollOffset = 0;
        
        private float difficultyMultiplier = 1.0f;
        private int enemySpawnThreshold = 40;

        private int playerHealth = 100;
        private int playerMaxHealth = 100;
        private int weaponLevel = 1;
        private const int MaxWeaponLevel = 5;

        // Boss System
        private bool isBossActive = false;
        private int bossHealth = 0;
        private int bossMaxHealth = 50;
        private PointF bossPos;
        private int bossDirection = 1;
        private int bossSpawnScore = 500;
        private int bossBlinkFactor = 0;
        private int stage = 1;
        private int scoreMultiplier = 1;
        private int comboTimer = 0;
        private float screenShakeAmount = 0;
        private int shieldHealth = 0;
        private const int MaxShield = 100;

        private List<ShipData> availableShips;
        private int selectedShipIndex = 0;

        private Rectangle pauseButtonRect;
        private List<Asteroid> asteroids;
        private Rectangle exitButtonRect;
        private Rectangle startButtonRect;
        private Rectangle menuButtonRect;
        private Rectangle resumeButtonRect;
        private Rectangle restartButtonRect;
        private Rectangle changeShipButtonRect;
        private Rectangle selectionBackButtonRect;
        private string highScoreFile = "highscore.txt";
        private int bombTime = 0;
        private bool autoFire = true;
        private int powerUpSpawnTimer = 0;

        public Form1()
        {
            InitializeComponent();
            LoadHighScore();
            SetupGame();
        }

        private void LoadHighScore()
        {
            try { if (File.Exists(highScoreFile)) highScore = int.Parse(File.ReadAllText(highScoreFile)); }
            catch { highScore = 0; }
        }

        private void SaveHighScore()
        {
            try { if (score > highScore) { highScore = score; File.WriteAllText(highScoreFile, highScore.ToString()); } }
            catch { }
        }

        private void SetupGame()
        {
            this.Text = "Sharp Shooter";
            this.ClientSize = new Size(screenWidth, screenHeight);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.DoubleBuffered = true;
            this.BackColor = Color.Black;
            this.KeyPreview = true;
            this.Focus();

            random = new Random();
            pressedKeys = new HashSet<Keys>();
            playerBullets = new List<Bullet>();
            enemyBullets = new List<Bullet>();
            enemies = new List<Enemy>();
            powerUps = new List<PowerUp>();
            explosions = new List<Explosion>();
            stars = new List<Point>();
            asteroids = new List<Asteroid>();

            pauseButtonRect = new Rectangle(screenWidth - 70, 15, 55, 55);
            exitButtonRect = new Rectangle(screenWidth / 2 - 110, 620, 220, 65);
            restartButtonRect = new Rectangle(screenWidth / 2 - 230, 480, 210, 65);
            changeShipButtonRect = new Rectangle(screenWidth / 2 + 20, 480, 210, 65);
            selectionBackButtonRect = new Rectangle(25, 25, 130, 50);
            menuButtonRect = new Rectangle(screenWidth / 2 - 110, 580, 220, 65);
            resumeButtonRect = new Rectangle(screenWidth / 2 - 110, 480, 220, 65);
            startButtonRect = new Rectangle(screenWidth / 2 - 140, 480, 280, 70);

            for (int i = 0; i < 150; i++) stars.Add(new Point(random.Next(screenWidth), random.Next(screenHeight)));

            try
            {
                string assetsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
                if (!Directory.Exists(assetsPath)) assetsPath = "Assets";

                Image basePlayer = Image.FromFile(Path.Combine(assetsPath, "player.png"));
                basePlayer.RotateFlip(RotateFlipType.Rotate180FlipNone);
                
                Image ship2Img = Image.FromFile(Path.Combine(assetsPath, "enemy_grey.png"));
                ship2Img.RotateFlip(RotateFlipType.Rotate180FlipNone);

                Image ship3Img = Image.FromFile(Path.Combine(assetsPath, "enemy_red.png"));
                ship3Img.RotateFlip(RotateFlipType.Rotate180FlipNone);

                availableShips = new List<ShipData>
                {
                    new ShipData("STINGER", "Balanced statistics", basePlayer, 15, 3, 100),
                    new ShipData("WRAITH", "High speed, fragile hull", ship2Img, 22, 2, 70),
                    new ShipData("TITAN", "Slow, extremely durable", ship3Img, 10, 5, 250)
                };

                playerImage = availableShips[0].Img;

                enemyImages = new Image[]
                {
                    Image.FromFile(Path.Combine(assetsPath, "enemy_yellow.png")),
                    Image.FromFile(Path.Combine(assetsPath, "enemy_red.png")),
                    Image.FromFile(Path.Combine(assetsPath, "enemy_grey.png")),
                    Image.FromFile(Path.Combine(assetsPath, "enemy_tan.png"))
                };
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading assets: " + ex.Message);
                playerImage = CreatePlaceholder(Color.Blue, 50, 50);
                enemyImages = new Image[] { CreatePlaceholder(Color.Red, 40, 40) };
            }

            playerPos = new Point(screenWidth / 2 - 25, screenHeight - 100);
            stage = 1; scoreMultiplier = 1; comboTimer = 0; shieldHealth = 0;
            asteroids = new List<Asteroid>();
            explosions = new List<Explosion>();

            gameTimer = new System.Windows.Forms.Timer();
            gameTimer.Interval = 20; 
            gameTimer.Tick += GameLoop;
            gameTimer.Start();

            this.KeyDown += Form1_KeyDown;
            this.KeyUp += Form1_KeyUp;
            this.MouseDown += Form1_MouseDown;
        }

        private Bitmap CreatePlaceholder(Color color, int w, int h)
        {
            Bitmap bmp = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(bmp)) g.Clear(color);
            return bmp;
        }

        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (currentState == GameState.Selection)
            {
                if (selectionBackButtonRect.Contains(e.Location)) { currentState = GameState.Start; return; }
                for (int i = 0; i < availableShips.Count; i++)
                {
                    Rectangle rect = new Rectangle(screenWidth / 2 - 360, 145 + (i * 175), 720, 155);
                    if (rect.Contains(e.Location)) { selectedShipIndex = i; StartWithSelectedShip(); return; }
                }
            }
            else if (currentState == GameState.Start && exitButtonRect.Contains(e.Location))
            {
                Application.Exit();
            }
            else if (currentState == GameState.Start && startButtonRect.Contains(e.Location))
            {
                currentState = GameState.Selection;
            }
            else if (currentState == GameState.Paused && menuButtonRect.Contains(e.Location))
            {
                currentState = GameState.Start;
            }
            else if (currentState == GameState.Paused && resumeButtonRect.Contains(e.Location))
            {
                currentState = GameState.Playing;
            }
            else if (currentState == GameState.GameOver)
            {
                if (restartButtonRect.Contains(e.Location)) RestartGame();
                else if (changeShipButtonRect.Contains(e.Location)) { currentState = GameState.Selection; }
                else if (menuButtonRect.Contains(e.Location)) { currentState = GameState.Start; }
            }
            else if ((currentState == GameState.Playing || currentState == GameState.Paused) && pauseButtonRect.Contains(e.Location))
            {
                currentState = (currentState == GameState.Playing) ? GameState.Paused : GameState.Playing;
            }
        }

        private void Form1_KeyDown(object sender, KeyEventArgs e)
        {
            if (currentState == GameState.Start)
            {
                if (e.KeyCode == Keys.Space) currentState = GameState.Selection;
                if (e.KeyCode == Keys.Escape) Application.Exit();
            }
            else if (currentState == GameState.Selection)
            {
                if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) StartWithSelectedShip();
                if (e.KeyCode == Keys.Down || e.KeyCode == Keys.S) selectedShipIndex = (selectedShipIndex + 1) % availableShips.Count;
                if (e.KeyCode == Keys.Up || e.KeyCode == Keys.W) selectedShipIndex = (selectedShipIndex - 1 + availableShips.Count) % availableShips.Count;
                if (e.KeyCode == Keys.Escape) currentState = GameState.Start;
            }
            else if (currentState == GameState.Paused)
            {
                if (e.KeyCode == Keys.M) currentState = GameState.Start;
                if (e.KeyCode == Keys.P) currentState = GameState.Playing;
            }
            else if (currentState == GameState.GameOver)
            {
                if (e.KeyCode == Keys.R) RestartGame();
                if (e.KeyCode == Keys.C) currentState = GameState.Selection;
                if (e.KeyCode == Keys.M) currentState = GameState.Start;
            }
            else if (currentState == GameState.Playing)
            {
                // Only add keys to pressedKeys during actual gameplay
                if (!pressedKeys.Contains(e.KeyCode)) pressedKeys.Add(e.KeyCode);
                if (e.KeyCode == Keys.P) currentState = GameState.Paused;
            }
        }

        private void Form1_KeyUp(object sender, KeyEventArgs e) 
        { 
            if (pressedKeys.Contains(e.KeyCode)) 
                pressedKeys.Remove(e.KeyCode); 
        }

        private void StartWithSelectedShip()
        {
            pressedKeys.Clear(); // Clear all keys to prevent auto-firing
            var ship = availableShips[selectedShipIndex];
            playerImage = ship.Img;
            playerSpeed = ship.Speed;
            fireRate = ship.FireRate;
            playerMaxHealth = ship.MaxHealth;
            playerHealth = playerMaxHealth;
            currentState = GameState.Playing;
            RestartGame();
        }

        private void RestartGame()
        {
            score = 0; difficultyMultiplier = 1.0f; enemySpawnThreshold = 40; weaponLevel = 1;
            playerBullets.Clear(); enemyBullets.Clear(); enemies.Clear(); powerUps.Clear();
            explosions.Clear();
            bombTime = 0; isBossActive = false; bossSpawnScore = 500;
            playerPos = new Point(screenWidth / 2 - 25, screenHeight - 100);
            playerHealth = playerMaxHealth;
            stage = 1; scoreMultiplier = 1; comboTimer = 0; shieldHealth = 0;
            asteroids.Clear();
            currentState = GameState.Playing;
        }

        private void GameLoop(object sender, EventArgs e)
        {
            if (currentState == GameState.Playing)
            {
                UpdatePlayer(); UpdateBullets(); UpdatePowerUps(); UpdateDifficulty();
                UpdateEnemies(); UpdateExplosions(); UpdateAsteroids();
                if (isBossActive) UpdateBoss();
                if (comboTimer > 0) comboTimer--; else scoreMultiplier = 1;
                if (screenShakeAmount > 0) screenShakeAmount *= 0.9f;
            }
            UpdateBackground(); this.Invalidate();
        }

        private void UpdatePowerUps()
        {
            if (bombTime > 0) bombTime--;
            if (++powerUpSpawnTimer > 300) 
            { 
                powerUpSpawnTimer = 0; 
                int r = random.Next(4);
                PowerUpType t = r == 0 ? PowerUpType.Health : (r == 1 ? PowerUpType.Bomb : (r == 2 ? PowerUpType.Upgrade : PowerUpType.Shield));
                powerUps.Add(new PowerUp(random.Next(50, screenWidth - 50), -30, t)); 
            }
            for (int i = powerUps.Count - 1; i >= 0; i--)
            {
                powerUps[i].Y += 3;
                if (new Rectangle(playerPos.X, playerPos.Y, 50, 50).IntersectsWith(new Rectangle(powerUps[i].X, powerUps[i].Y, 30, 30)))
                {
                    if (powerUps[i].Type == PowerUpType.Health) playerHealth = Math.Min(playerMaxHealth, playerHealth + 37);
                    else if (powerUps[i].Type == PowerUpType.Upgrade) weaponLevel = Math.Min(MaxWeaponLevel, weaponLevel + 1);
                    else if (powerUps[i].Type == PowerUpType.Shield) shieldHealth = MaxShield;
                    else bombTime = 300;
                    powerUps.RemoveAt(i);
                }
                else if (powerUps[i].Y > screenHeight) powerUps.RemoveAt(i);
            }
        }

        private void UpdateDifficulty() { difficultyMultiplier += 0.00015f; if (score > 0 && score % 100 == 0 && enemySpawnThreshold > 10) enemySpawnThreshold--; }

        private void UpdatePlayer()
        {
            if (pressedKeys.Contains(Keys.Left) || pressedKeys.Contains(Keys.A)) if (playerPos.X > 0) playerPos.X -= playerSpeed;
            if (pressedKeys.Contains(Keys.Right) || pressedKeys.Contains(Keys.D)) if (playerPos.X < screenWidth - 50) playerPos.X += playerSpeed;
            if (pressedKeys.Contains(Keys.Up) || pressedKeys.Contains(Keys.W)) if (playerPos.Y > 0) playerPos.Y -= playerSpeed;
            if (pressedKeys.Contains(Keys.Down) || pressedKeys.Contains(Keys.S)) if (playerPos.Y < screenHeight - 50) playerPos.Y += playerSpeed;
            
            // Automatic firing when autoFire is enabled
            if (autoFire && fireCooldown <= 0)
            {
                // Always fire the ship's primary weapon
                FireWeapon(availableShips[selectedShipIndex].Name);

                // If bomb mode active, additionally fire a heavy bomb
                if (bombTime > 0)
                {
                    playerBullets.Add(new Bullet(playerPos.X + 22, playerPos.Y, -10, 0, true));
                    screenShakeAmount = 8; // Impactful shake for the bomb
                }

                fireCooldown = fireRate;
            }
            if (fireCooldown > 0) fireCooldown--;
        }

        private void FireWeapon(string ship)
        {
            int x = playerPos.X + 22;
            int y = playerPos.Y;

            if (ship == "STINGER") // Balanced Forward Pattern
            {
                playerBullets.Add(new Bullet(x, y, -25, 0));
                if (weaponLevel >= 2) playerBullets.Add(new Bullet(x - 15, y + 10, -25, 0));
                if (weaponLevel >= 2) playerBullets.Add(new Bullet(x + 15, y + 10, -25, 0));
                if (weaponLevel >= 4) { playerBullets.Add(new Bullet(x - 25, y + 20, -22, -2)); playerBullets.Add(new Bullet(x + 25, y + 20, -22, 2)); }
            }
            else if (ship == "WRAITH") // High-Speed Rapid Stream
            {
                playerBullets.Add(new Bullet(x-5, y, -30, 0));
                playerBullets.Add(new Bullet(x+5, y, -30, 0));
                if (weaponLevel >= 3) { playerBullets.Add(new Bullet(x - 15, y + 5, -30, 0)); playerBullets.Add(new Bullet(x + 15, y + 5, -30, 0)); }
                if (weaponLevel == 5) { playerBullets.Add(new Bullet(x, y - 10, -35, 0)); }
            }
            else if (ship == "TITAN") // Heavy Wide Wave
            {
                playerBullets.Add(new Bullet(x, y, -18, 0));
                if (weaponLevel >= 2) { playerBullets.Add(new Bullet(x - 20, y, -18, -1)); playerBullets.Add(new Bullet(x + 20, y, -18, 1)); }
                if (weaponLevel >= 4) { playerBullets.Add(new Bullet(x - 40, y + 10, -15, -3)); playerBullets.Add(new Bullet(x + 40, y + 10, -15, 3)); }
            }
        }

        private void UpdateBullets()
        {
            for (int i = playerBullets.Count - 1; i >= 0; i--) 
            { 
                playerBullets[i].X += playerBullets[i].HorizontalSpeed;
                playerBullets[i].Y += playerBullets[i].Speed;
                
                if (playerBullets[i].Y < -20 || playerBullets[i].X < -20 || playerBullets[i].X > screenWidth + 20) 
                    playerBullets.RemoveAt(i);
                else if (playerBullets[i].IsExplosive && playerBullets[i].Y < playerPos.Y - 300) // Explode after distance
                {
                    TriggerExplosion(playerBullets[i].X, playerBullets[i].Y, true);
                    playerBullets.RemoveAt(i);
                }
            }
            for (int i = enemyBullets.Count - 1; i >= 0; i--)
            {
                enemyBullets[i].Y += enemyBullets[i].Speed;
                Rectangle bRect = new Rectangle(enemyBullets[i].X, enemyBullets[i].Y, 6, 15);
                if (new Rectangle(playerPos.X, playerPos.Y, 50, 50).IntersectsWith(bRect)) 
                { 
                    if (enemyBullets[i].IsExplosive) TriggerExplosion(enemyBullets[i].X, enemyBullets[i].Y, false);
                    TakeDamage(enemyBullets[i].IsExplosive ? 20 : 5);
                    enemyBullets.RemoveAt(i); 
                }
                else if (enemyBullets[i].IsExplosive && enemyBullets[i].Y > screenHeight - 200)
                {
                     TriggerExplosion(enemyBullets[i].X, enemyBullets[i].Y, false);
                     enemyBullets.RemoveAt(i);
                }
                else if (enemyBullets[i].Y > screenHeight) enemyBullets.RemoveAt(i);
            }
            if (isBossActive)
            {
                Rectangle bossRect = new Rectangle((int)bossPos.X, (int)bossPos.Y, 150, 100);
                for (int i = playerBullets.Count - 1; i >= 0; i--) 
                    if (bossRect.IntersectsWith(new Rectangle(playerBullets[i].X, playerBullets[i].Y, 10, 10))) 
                    { 
                        if (playerBullets[i].IsExplosive) TriggerExplosion(playerBullets[i].X, playerBullets[i].Y, true);
                        else bossHealth--;
                        playerBullets.RemoveAt(i); 
                        if (bossHealth <= 0) { isBossActive = false; AddScore(500); bossSpawnScore += 1000 + (stage * 500); stage++; screenShakeAmount = 20; } 
                    }
            }
        }

        private void UpdateEnemies()
        {
            if (score >= bossSpawnScore && !isBossActive) SpawnBoss();
            if (!isBossActive && random.Next(0, Math.Max(5, enemySpawnThreshold)) == 1) 
            {
                int type = random.Next(0, 10);
                if (type < 7) enemies.Add(new Enemy(random.Next(0, screenWidth - 40), -50, enemyImages[random.Next(enemyImages.Length)], EnemyType.Fighter, score > 1000 ? 2 : 1));
                else if (type < 9) enemies.Add(new Enemy(random.Next(0, screenWidth - 40), -50, enemyImages[random.Next(enemyImages.Length)], EnemyType.Sniper, 2));
                else enemies.Add(new Enemy(random.Next(0, screenWidth - 40), -50, enemyImages[random.Next(enemyImages.Length)], EnemyType.Kamikaze, 1));
            }
            for (int i = enemies.Count - 1; i >= 0; i--)
            {
                var enemy = enemies[i];
                if (enemy.Type == EnemyType.Kamikaze)
                {
                    float angle = (float)Math.Atan2(playerPos.Y - enemy.Y, playerPos.X - enemy.X);
                    enemy.X += (int)(Math.Cos(angle) * 7);
                    enemy.Y += (int)(Math.Sin(angle) * 7);
                }
                else
                {
                    enemy.Y += (int)(5 * difficultyMultiplier);
                    if (enemy.Type == EnemyType.Sniper && random.Next(50) == 1)
                    {
                        float angle = (float)Math.Atan2(playerPos.Y - enemy.Y, playerPos.X - enemy.X);
                        enemyBullets.Add(new Bullet(enemy.X + 17, enemy.Y + 40, (int)(12 * Math.Sin(angle)), (int)(12 * Math.Cos(angle))));
                    }
                    else if (random.Next(100) == 1) enemyBullets.Add(new Bullet(enemy.X + 17, enemy.Y + 40, (int)(10 * difficultyMultiplier), 0));
                }

                Rectangle enemyRect = new Rectangle(enemy.X, enemy.Y, 40, 40);
                if (new Rectangle(playerPos.X, playerPos.Y, 50, 50).IntersectsWith(enemyRect)) { TakeDamage(15); TriggerExplosion(enemy.X, enemy.Y, false); enemies.RemoveAt(i); continue; }
                
                for (int j = playerBullets.Count - 1; j >= 0; j--) 
                    if (new Rectangle(playerBullets[j].X, playerBullets[j].Y, 10, 10).IntersectsWith(enemyRect)) 
                    { 
                        if (playerBullets[j].IsExplosive) TriggerExplosion(playerBullets[j].X, playerBullets[j].Y, true);
                        else enemies[i].Health--;
                        playerBullets.RemoveAt(j); 
                        if (enemies[i].Health <= 0) { TriggerExplosion(enemies[i].X, enemies[i].Y, true); AddScore(10 * (int)enemies[i].Type); enemies.RemoveAt(i); break; } 
                    }
                if (i < enemies.Count && enemy.Y > screenHeight) { enemies.RemoveAt(i); TakeDamage(4); }
            }
        }

        private void AddScore(int amount)
        {
            score += amount * scoreMultiplier;
            comboTimer = 100;
            scoreMultiplier = Math.Min(10, scoreMultiplier + 1);
        }

        private void UpdateAsteroids()
        {
            // Limit max asteroids for performance
            if (asteroids.Count > 8)
            {
                for (int i = asteroids.Count - 1; i >= 8; i--)
                    asteroids.RemoveAt(i);
            }
            
            for (int i = asteroids.Count - 1; i >= 0; i--)
            {
                asteroids[i].Y += asteroids[i].Speed;
                asteroids[i].Rotation += 2;
                Rectangle astRect = new Rectangle(asteroids[i].X, asteroids[i].Y, asteroids[i].Size, asteroids[i].Size);
                
                if (new Rectangle(playerPos.X, playerPos.Y, 50, 50).IntersectsWith(astRect))
                {
                    TakeDamage(20);
                    TriggerExplosion(asteroids[i].X + asteroids[i].Size / 2, asteroids[i].Y + asteroids[i].Size / 2, false);
                    asteroids.RemoveAt(i);
                    continue;
                }

                for (int j = playerBullets.Count - 1; j >= 0; j--)
                {
                    if (astRect.IntersectsWith(new Rectangle(playerBullets[j].X, playerBullets[j].Y, 10, 10)))
                    {
                        asteroids[i].Health--;
                        playerBullets.RemoveAt(j);
                        if (asteroids[i].Health <= 0)
                        {
                            TriggerExplosion(asteroids[i].X + asteroids[i].Size / 2, asteroids[i].Y + asteroids[i].Size / 2, true);
                            AddScore(50);
                            asteroids.RemoveAt(i);
                            break;
                        }
                    }
                }
                if (i < asteroids.Count && asteroids[i].Y > screenHeight) asteroids.RemoveAt(i);
            }
            
            // Reduced spawn rate for better performance
            if (asteroids.Count < 5 && random.Next(250) == 1) 
                asteroids.Add(new Asteroid(random.Next(0, screenWidth), -100, random.Next(40, 80)));
        }

        private void TakeDamage(int amount)
        {
            screenShakeAmount = amount / 2;
            if (shieldHealth > 0) 
            { 
                shieldHealth -= amount; 
                if (shieldHealth < 0) 
                { 
                    playerHealth += shieldHealth; 
                    shieldHealth = 0; 
                } 
            }
            else playerHealth -= amount;
            
            if (playerHealth <= 0) 
            { 
                playerHealth = 0; 
                GameOver(); 
            }
        }

        private void TriggerExplosion(int x, int y, bool fromPlayer)
        {
            explosions.Add(new Explosion(x, y, fromPlayer));
        }

        private void UpdateExplosions()
        {
            for (int i = explosions.Count - 1; i >= 0; i--)
            {
                explosions[i].Life--;
                explosions[i].Radius += 4;
                
                // Deal Damage
                Rectangle expRect = new Rectangle(explosions[i].X - explosions[i].Radius, explosions[i].Y - explosions[i].Radius, explosions[i].Radius * 2, explosions[i].Radius * 2);
                
                if (explosions[i].FromPlayer)
                {
                    for (int j = enemies.Count - 1; j >= 0; j--)
                    {
                        if (expRect.IntersectsWith(new Rectangle(enemies[j].X, enemies[j].Y, 40, 40)))
                        {
                            enemies.RemoveAt(j); score += 10;
                        }
                    }
                    if (isBossActive && expRect.IntersectsWith(new Rectangle((int)bossPos.X, (int)bossPos.Y, 150, 100)))
                    {
                        bossHealth--; // Continuous damage while in explosion
                    }
                }
                else
                {
                    if (expRect.IntersectsWith(new Rectangle(playerPos.X, playerPos.Y, 50, 50)) && explosions[i].Life % 5 == 0)
                    {
                        TakeDamage(2);
                    }
                }

                if (explosions[i].Life <= 0) explosions.RemoveAt(i);
            }
        }

        private void SpawnBoss() { isBossActive = true; bossHealth = bossMaxHealth; bossPos = new PointF(screenWidth / 2 - 75, -120); }

        private void UpdateBoss()
        {
            if (bossPos.Y < 80) bossPos.Y += 2;
            else { bossPos.X += bossDirection * 4; if (bossPos.X <= 20 || bossPos.X >= screenWidth - 170) bossDirection *= -1; if (random.Next(10) == 1) enemyBullets.Add(new Bullet((int)bossPos.X + 75, (int)bossPos.Y + 100, 15, random.Next(-5, 6))); if (random.Next(60) == 1) { enemyBullets.Add(new Bullet((int)bossPos.X + 30, (int)bossPos.Y + 100, 8, 0, true)); enemyBullets.Add(new Bullet((int)bossPos.X + 120, (int)bossPos.Y + 100, 8, 0, true)); } }
            if (bossHealth < bossMaxHealth * 0.3) bossBlinkFactor++;
            if (new Rectangle(playerPos.X, playerPos.Y, 50, 50).IntersectsWith(new Rectangle((int)bossPos.X, (int)bossPos.Y, 150, 100))) { TakeDamage(1); }
        }

        private void GameOver() 
        { 
            currentState = GameState.GameOver; 
            screenShakeAmount = 0; // Stop shaking on game over
            SaveHighScore(); 
        }
        private void UpdateBackground() { starScrollOffset = (starScrollOffset + (int)(2 * difficultyMultiplier)) % 1000; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; g.SmoothingMode = SmoothingMode.AntiAlias;
            // Only apply screen shake during active gameplay
            if (screenShakeAmount > 0 && currentState == GameState.Playing) 
                g.TranslateTransform((float)((random.NextDouble() - 0.5) * screenShakeAmount), (float)((random.NextDouble() - 0.5) * screenShakeAmount));
            
            for (int i = 0; i < stars.Count; i++) { int speed = (i % 3) + 1; int y = (stars[i].Y + starScrollOffset * speed) % screenHeight; g.FillEllipse(speed == 1 ? Brushes.DimGray : (speed == 2 ? Brushes.Gray : Brushes.White), stars[i].X, y, speed, speed); }
            if (currentState == GameState.Start) { DrawStartScreen(g); return; }
            if (currentState == GameState.Selection) { DrawSelectionScreen(g); return; }
            
            foreach (var ast in asteroids)
            {
                g.TranslateTransform(ast.X + ast.Size / 2, ast.Y + ast.Size / 2);
                g.RotateTransform(ast.Rotation);
                g.FillEllipse(Brushes.SaddleBrown, -ast.Size / 2, -ast.Size / 2, ast.Size, ast.Size);
                g.DrawEllipse(Pens.Gray, -ast.Size / 2, -ast.Size / 2, ast.Size, ast.Size);
                g.ResetTransform();
                if (screenShakeAmount > 0) g.TranslateTransform((float)((random.NextDouble() - 0.5) * screenShakeAmount), (float)((random.NextDouble() - 0.5) * screenShakeAmount));
            }

            if (playerHealth > 0 && (playerHealth >= 20 || (Environment.TickCount / 100) % 2 == 0)) 
            {
                g.DrawImage(playerImage, playerPos.X, playerPos.Y, 50, 50);
                if (shieldHealth > 0)
                {
                    int sAlpha = (int)(100 * (shieldHealth / (float)MaxShield));
                    using (Brush sBrush = new SolidBrush(Color.FromArgb(sAlpha, Color.Cyan)))
                    {
                        g.FillEllipse(sBrush, playerPos.X - 10, playerPos.Y - 10, 70, 70);
                        g.DrawEllipse(new Pen(Color.Cyan, 2), playerPos.X - 10, playerPos.Y - 10, 70, 70);
                    }
                }
            }
            foreach (var b in playerBullets) 
            { 
                if (b.IsExplosive) { g.FillEllipse(Brushes.Cyan, b.X - 5, b.Y, 12, 12); g.DrawEllipse(Pens.White, b.X - 5, b.Y, 12, 12); }
                else { g.FillRectangle(Brushes.Cyan, b.X, b.Y, 2, 10); g.FillRectangle(Brushes.White, b.X + 1, b.Y, 1, 10); }
            }
            foreach (var b in enemyBullets) 
            { 
                if (b.IsExplosive) { g.FillEllipse(Brushes.OrangeRed, b.X - 5, b.Y, 12, 12); g.DrawEllipse(Pens.Yellow, b.X - 5, b.Y, 12, 12); }
                else { g.FillRectangle(Brushes.Red, b.X, b.Y, 4, 12); g.FillRectangle(Brushes.Orange, b.X + 1, b.Y, 2, 12); }
            }
            foreach (var enemy in enemies) g.DrawImage(enemy.Img, enemy.X, enemy.Y, 40, 40);
            foreach (var p in powerUps) 
            { 
                Brush pBrush = p.Type == PowerUpType.Health ? Brushes.Lime : (p.Type == PowerUpType.Upgrade ? Brushes.Violet : Brushes.OrangeRed); 
                g.FillEllipse(pBrush, p.X, p.Y, 30, 30); g.DrawEllipse(Pens.White, p.X, p.Y, 30, 30); 
                string label = p.Type == PowerUpType.Health ? "H" : (p.Type == PowerUpType.Upgrade ? "W" : "B");
                g.DrawString(label, new Font("Arial", 14, FontStyle.Bold), Brushes.Black, p.X + 7, p.Y + 5); 
            }
            g.DrawString("SCORE", new Font("Segoe UI", 10, FontStyle.Bold), Brushes.Gray, 12, 12);
            g.DrawString(score.ToString("N0"), new Font("Impact", 26), Brushes.White, 10, 28);
            if (scoreMultiplier > 1) 
            {
                StringFormat sfCombo = new StringFormat { Alignment = StringAlignment.Center };
                g.DrawString($"COMBO X{scoreMultiplier}", new Font("Impact", 20), Brushes.Orange, new Rectangle(0, 45, screenWidth, 50), sfCombo);
            }
            g.DrawString("STAGE " + stage, new Font("Impact", 14), Brushes.Cyan, screenWidth / 2 - 40, 10);
            g.DrawString($"WEAPON LEVEL: {weaponLevel}", new Font("Segoe UI", 10, FontStyle.Bold), Brushes.Violet, 12, 128);
            DrawHealthBar(g); if (isBossActive) DrawBoss(g); DrawPauseButton(g);
            foreach (var ex in explosions)
            {
                int alpha = (int)(255 * (ex.Life / 30.0));
                using (Brush b = new SolidBrush(Color.FromArgb(alpha, ex.FromPlayer ? Color.Cyan : Color.OrangeRed)))
                {
                    g.FillEllipse(b, ex.X - ex.Radius, ex.Y - ex.Radius, ex.Radius * 2, ex.Radius * 2);
                }
            }
            if (bombTime > 0) { g.DrawString("BOMB MODE!", new Font("Impact", 20), Brushes.OrangeRed, screenWidth / 2 - 80, 20); g.FillRectangle(Brushes.OrangeRed, screenWidth / 2 - 80, 55, (int)(160 * (bombTime / 300.0)), 5); }
            if (currentState == GameState.Paused) 
            {
                DrawOverlay(g, "SYSTEM PAUSED", "Tactical operations suspended", Brushes.Yellow);
                
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                
                // Resume Button
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 20, 100, 20)), resumeButtonRect, 12);
                g.DrawRoundedRectangle(new Pen(Color.Lime, 2), resumeButtonRect, 12);
                g.DrawString("RESUME (P)", new Font("Segoe UI", 14, FontStyle.Bold), Brushes.Lime, resumeButtonRect, sf);
                
                // Menu Button
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 40, 40, 40)), menuButtonRect, 12);
                g.DrawRoundedRectangle(new Pen(Color.Yellow, 2), menuButtonRect, 12);
                g.DrawString("BACK TO MENU (M)", new Font("Segoe UI", 14, FontStyle.Bold), Brushes.Yellow, menuButtonRect, sf);
            }
            else if (currentState == GameState.GameOver)
            {
                DrawOverlay(g, "MISSION FAILED", $"Your journey ends with {score:N0} points", Brushes.Red);
                
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                
                // Restart Button
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 20, 60, 20)), restartButtonRect, 12);
                g.DrawRoundedRectangle(new Pen(Color.Lime, 2), restartButtonRect, 12);
                g.DrawString("RESTART (R)", new Font("Segoe UI", 14, FontStyle.Bold), Brushes.Lime, restartButtonRect, sf);

                // Change Ship Button
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 20, 60, 60)), changeShipButtonRect, 12);
                g.DrawRoundedRectangle(new Pen(Color.Cyan, 2), changeShipButtonRect, 12);
                g.DrawString("CHANGE SHIP (C)", new Font("Segoe UI", 13, FontStyle.Bold), Brushes.Cyan, changeShipButtonRect, sf);

                // Menu Button
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 40, 40, 40)), menuButtonRect, 12);
                g.DrawRoundedRectangle(new Pen(Color.White, 2), menuButtonRect, 12);
                g.DrawString("EXIT TO MENU (M)", new Font("Segoe UI", 14, FontStyle.Bold), Brushes.White, menuButtonRect, sf);
            }
        }

        private void DrawSelectionScreen(Graphics g)
        {
            // Darker, more professional background
            g.FillRectangle(new SolidBrush(Color.FromArgb(240, 10, 10, 15)), 0, 0, screenWidth, screenHeight);
            StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            StringFormat sfLeft = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center };
            
            // Back Button - Premium Tactical Look
            bool backHover = selectionBackButtonRect.Contains(this.PointToClient(Cursor.Position));
            if (backHover)
            {
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(100, 0, 255, 255)), selectionBackButtonRect, 8);
                g.DrawRoundedRectangle(new Pen(Color.Cyan, 2), selectionBackButtonRect, 8);
                g.DrawString("← BACK", new Font("Segoe UI", 12, FontStyle.Bold), Brushes.White, selectionBackButtonRect, sf);
            }
            else
            {
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(40, 60, 60, 70)), selectionBackButtonRect, 8);
                g.DrawRoundedRectangle(new Pen(Color.FromArgb(180, 100, 100, 120), 1), selectionBackButtonRect, 8);
                g.DrawString("← BACK", new Font("Segoe UI", 11, FontStyle.Bold), Brushes.LightGray, selectionBackButtonRect, sf);
            }

            // Title with underline accent
            g.DrawString("CHOOSE YOUR STARSHIP", new Font("Impact", 36), Brushes.Cyan, new Rectangle(0, 50, screenWidth, 70), sf);
            using (Pen accentLine = new Pen(Color.FromArgb(150, 0, 255, 255), 2))
            {
                g.DrawLine(accentLine, screenWidth / 2 - 180, 110, screenWidth / 2 + 180, 110);
            }
            
            for (int i = 0; i < availableShips.Count; i++)
            {
                var ship = availableShips[i]; 
                Rectangle rect = new Rectangle(screenWidth / 2 - 360, 145 + (i * 175), 720, 155);
                bool hovered = rect.Contains(this.PointToClient(Cursor.Position));
                
                // Card background with depth
                if (i == selectedShipIndex) 
                { 
                    // Selected: Bright glow effect
                    g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 0, 80, 100)), rect, 12);
                    g.DrawRoundedRectangle(new Pen(Color.Cyan, 3), rect, 12);
                    
                    // Inner glow
                    Rectangle innerGlow = new Rectangle(rect.X + 3, rect.Y + 3, rect.Width - 6, rect.Height - 6);
                    g.DrawRoundedRectangle(new Pen(Color.FromArgb(100, 0, 255, 255), 1), innerGlow, 10);
                }
                else 
                {
                    // Unselected: Subtle dark card
                    Color cardColor = hovered ? Color.FromArgb(120, 40, 45, 50) : Color.FromArgb(80, 25, 28, 32);
                    g.FillRoundedRectangle(new SolidBrush(cardColor), rect, 12);
                    g.DrawRoundedRectangle(new Pen(Color.FromArgb(100, 60, 60, 60), 1), rect, 12);
                }

                // Ship image with background circle
                int imgX = rect.X + 25, imgY = rect.Y + 37;
                g.FillEllipse(new SolidBrush(Color.FromArgb(60, 255, 255, 255)), imgX - 8, imgY - 8, 96, 96);
                g.DrawImage(ship.Img, imgX, imgY, 80, 80);
                
                // Ship name and description on one line
                int textX = rect.X + 140;
                Font nameFont = new Font("Impact", 28);
                g.DrawString(ship.Name, nameFont, i == selectedShipIndex ? Brushes.Cyan : Brushes.White, textX, rect.Y + 12);
                
                // Calculate position to draw description after name
                SizeF nameSize = g.MeasureString(ship.Name, nameFont);
                g.DrawString("— " + ship.Description.ToUpper(), new Font("Segoe UI", 9, FontStyle.Bold), Brushes.DeepSkyBlue, textX + nameSize.Width - 10, rect.Y + 32);
                
                // Professional stat bars
                int barY = rect.Y + 70; // Moved up to reclaim space from the removed description line
                int barWidth = 480;
                int barHeight = 14;
                
                // Speed stat
                DrawStatBar(g, "SPEED", ship.Speed, 25, textX, barY, barWidth, barHeight, Color.FromArgb(100, 255, 200), Color.FromArgb(50, 150, 100));
                
                // Fire Rate stat
                DrawStatBar(g, "FIRE RATE", 10 - ship.FireRate, 10, textX, barY + 24, barWidth, barHeight, Color.FromArgb(255, 150, 50), Color.FromArgb(150, 80, 20));
                
                // Hull stat  
                DrawStatBar(g, "HULL", ship.MaxHealth, 250, textX, barY + 48, barWidth, barHeight, Color.FromArgb(100, 200, 255), Color.FromArgb(50, 100, 150));
            }
            
            // Bottom instruction text
            g.DrawString("USE ↑↓ ARROW KEYS OR MOUSE TO SELECT   •   PRESS SPACE TO LAUNCH", 
                new Font("Segoe UI", 9, FontStyle.Bold), 
                Brushes.DarkGray, 
                new Rectangle(0, screenHeight - 40, screenWidth, 30), sf);
        }

        private void DrawStatBar(Graphics g, string label, int value, int maxValue, int x, int y, int width, int height, Color fillColor, Color bgColor)
        {
            // Label
            g.DrawString(label, new Font("Segoe UI", 8, FontStyle.Bold), Brushes.LightGray, x, y);
            
            // Background bar
            Rectangle bgRect = new Rectangle(x + 90, y + 1, width - 90, height);
            g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(100, 20, 20, 25)), bgRect, 4);
            
            // Fill bar
            float percentage = (float)value / maxValue;
            int fillWidth = (int)((width - 90) * percentage);
            if (fillWidth > 0)
            {
                Rectangle fillRect = new Rectangle(x + 90, y + 1, fillWidth, height);
                using (LinearGradientBrush lgb = new LinearGradientBrush(fillRect, fillColor, bgColor, 0f))
                {
                    g.FillRoundedRectangle(lgb, fillRect, 4);
                }
            }
            
            // Value text
            g.DrawString(value.ToString(), new Font("Consolas", 9, FontStyle.Bold), Brushes.White, x + width - 30, y + 1);
        }

        private void DrawStartScreen(Graphics g)
        {
            g.FillRectangle(new SolidBrush(Color.FromArgb(220, 0, 0, 0)), 0, 0, screenWidth, screenHeight);
            StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            
            // Fixed Title Scaling
            g.DrawString("SHARP SHOOTER", new Font("Impact", 70), Brushes.Cyan, new Rectangle(0, 150, screenWidth, 120), sf);
            g.DrawString($"GALAXY HIGH SCORE: {highScore:N0}", new Font("Segoe UI", 26, FontStyle.Bold), Brushes.Gold, new Rectangle(0, 320, screenWidth, 60), sf);
            
            // Start Button
            g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 0, 100, 150)), startButtonRect, 12);
            g.DrawRoundedRectangle(new Pen(Color.Cyan, 3), startButtonRect, 12);
            g.DrawString("START GAME", new Font("Impact", 24, FontStyle.Bold), Brushes.Cyan, startButtonRect, sf);
            
            // Redesigned Quit Button
            StringFormat sfQuit = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(180, 60, 20, 20)), exitButtonRect, 12);
            g.DrawRoundedRectangle(new Pen(Color.Red, 2), exitButtonRect, 12);
            g.DrawString("EXIT GAME", new Font("Segoe UI", 16, FontStyle.Bold), Brushes.White, exitButtonRect, sfQuit);
        }

        private void DrawPauseButton(Graphics g)
        {
            g.FillEllipse(currentState == GameState.Paused ? Brushes.DarkGray : Brushes.Gray, pauseButtonRect);
            if (currentState == GameState.Playing) { g.FillRectangle(Brushes.White, pauseButtonRect.X + 15, pauseButtonRect.Y + 15, 6, 20); g.FillRectangle(Brushes.White, pauseButtonRect.X + 29, pauseButtonRect.Y + 15, 6, 20); }
            else if (currentState == GameState.Paused) { Point[] pts = { new Point(pauseButtonRect.X + 18, pauseButtonRect.Y + 15), new Point(pauseButtonRect.X + 18, pauseButtonRect.Y + 35), new Point(pauseButtonRect.X + 38, pauseButtonRect.Y + 25) }; g.FillPolygon(Brushes.White, pts); }
        }

        private void DrawHealthBar(Graphics g) 
        { 
            int barWidth = 220, barHeight = 18, x = 10, y = 98; 
            // Background
            g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(80, 255, 255, 255)), new Rectangle(x-2, y-2, barWidth+4, barHeight+4), 4);
            g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(200, 30, 30, 30)), new Rectangle(x, y, barWidth, barHeight), 4); 
            
            float healthPct = (float)playerHealth / playerMaxHealth;
            if (healthPct > 0)
            {
                Rectangle healthRect = new Rectangle(x, y, (int)(barWidth * healthPct), barHeight);
                Color healthColor = healthPct > 0.6 ? Color.Lime : (healthPct > 0.3 ? Color.Orange : Color.Red);
                using (LinearGradientBrush lgb = new LinearGradientBrush(healthRect, healthColor, Color.DarkGreen, 90.0f)) g.FillRoundedRectangle(lgb, healthRect, 4);
            }
            // Shield Overlay
            if (shieldHealth > 0)
            {
                int sWidth = (int)(barWidth * (shieldHealth / (float)MaxShield));
                g.FillRoundedRectangle(new SolidBrush(Color.FromArgb(150, Color.Cyan)), new Rectangle(x, y, sWidth, barHeight), 4);
            }
            
            StringFormat sfHealth = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString($"{playerHealth} HP | {shieldHealth} SHD", new Font("Segoe UI", 8, FontStyle.Bold), Brushes.White, new Rectangle(x, y, barWidth, barHeight), sfHealth); 
        }

        private void DrawBoss(Graphics g)
        {
            if (bossHealth < bossMaxHealth * 0.3 && bossBlinkFactor % 4 < 2) return;
            Point[] bossBody = { new Point((int)bossPos.X + 75, (int)bossPos.Y), new Point((int)bossPos.X + 150, (int)bossPos.Y + 50), new Point((int)bossPos.X + 75, (int)bossPos.Y + 100), new Point((int)bossPos.X, (int)bossPos.Y + 50) };
            g.FillPolygon(new SolidBrush(Color.FromArgb(200, 100, 0, 0)), bossBody); 
            g.DrawPolygon(new Pen(Color.Red, 2), bossBody); g.FillEllipse(Brushes.Yellow, (int)bossPos.X + 40, (int)bossPos.Y + 30, 20, 20); g.FillEllipse(Brushes.Yellow, (int)bossPos.X + 90, (int)bossPos.Y + 30, 20, 20);
            
            int barWidth = 300, x = (int)bossPos.X + 75 - (barWidth / 2), y = (int)bossPos.Y - 25; 
            g.FillRoundedRectangle(Brushes.DimGray, new Rectangle(x, y, barWidth, 12), 4); 
            g.FillRoundedRectangle(Brushes.Red, new Rectangle(x, y, (int)(barWidth * ((float)bossHealth / bossMaxHealth)), 12), 4); 
            g.DrawRoundedRectangle(Pens.White, new Rectangle(x, y, barWidth, 12), 4); 
            g.DrawString("COMMANDER UNIT", new Font("Impact", 11), Brushes.Red, x, y - 18);
        }

        private void DrawOverlay(Graphics g, string title, string sub, Brush titleBrush) 
        { 
            g.FillRectangle(new SolidBrush(Color.FromArgb(180, 10, 10, 15)), 0, 0, screenWidth, screenHeight); 
            StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }; 
            using (Font bigFont = new Font("Impact", 60)) 
            using (Font smallFont = new Font("Segoe UI", 18, FontStyle.Italic)) 
            { 
                g.DrawString(title, bigFont, titleBrush, new Rectangle(0, screenHeight / 2 - 160, screenWidth, 120), sf); 
                g.DrawString(sub, smallFont, Brushes.LightGray, new Rectangle(0, screenHeight / 2 - 40, screenWidth, 60), sf); 
            } 
        }
    }
}
