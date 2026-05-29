using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Windows.Forms;

namespace EWF1
{
    public partial class Form1 : Form
    {
        private int tapCount;
        private SoundPlayer soundPlayer;
        private bool hasSound;
        private Timer animTimer;
        private int animPhase;
        private Point fishOrigin;
        private Size fishOriginSize;
        private const int ANIM_STEPS = 14;
        private static readonly int[] AnimOffsetY =
        {
            3, 3, 3, 3,
            -3, -3, -3, -3,
            2, 2,
            -2, -2,
            1,
            -1,
        };
        private PictureBox fishPicture;
        private Label countLabel;
        private Button resetButton;

        public Form1()
        {
            InitializeComponent();
            LoadCounter();
            InitUI();
        }

        private void LoadCounter()
        {
            try { tapCount = Properties.Settings.Default.TapCount; }
            catch { tapCount = 0; }
        }

        private void SaveCounter()
        {
            try
            {
                Properties.Settings.Default.TapCount = tapCount;
                Properties.Settings.Default.Save();
            }
            catch { }
        }

        private void InitUI()
        {
            this.Text = "电子木鱼";
            this.Size = new Size(520, 620);
            this.MinimumSize = new Size(400, 500);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(245, 240, 230);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;

            fishPicture = new PictureBox
            {
                Size = new Size(340, 340),
                SizeMode = PictureBoxSizeMode.Zoom,
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent,
            };
            LoadFishImage();
            fishPicture.Click += OnFishClick;
            this.Controls.Add(fishPicture);

            countLabel = new Label
            {
                Text = string.Format("功德: {0}", tapCount),
                Font = new Font("微软雅黑", 22, FontStyle.Bold),
                ForeColor = Color.FromArgb(160, 100, 50),
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleCenter,
            };
            this.Controls.Add(countLabel);

            resetButton = new Button
            {
                Text = "功德归零",
                Font = new Font("微软雅黑", 12, FontStyle.Regular),
                Size = new Size(120, 40),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
            };
            resetButton.FlatAppearance.BorderSize = 0;
            resetButton.Click += OnResetClick;
            this.Controls.Add(resetButton);

            this.Resize += (s, e) => CenterControls();
            CenterControls();

            InitSound();

            animTimer = new Timer { Interval = 25 };
            animTimer.Tick += AnimTick;
        }

        private void CenterControls()
        {
            int cx = this.ClientSize.Width / 2;
            fishPicture.Location = new Point(cx - fishPicture.Width / 2, 30);
            fishOrigin = fishPicture.Location;
            fishOriginSize = fishPicture.Size;
            countLabel.Location = new Point(cx - countLabel.Width / 2, fishPicture.Bottom + 15);
            resetButton.Location = new Point(cx - resetButton.Width / 2, countLabel.Bottom + 15);
            resetButton.BackColor = Color.FromArgb(230, 200, 160);
            resetButton.ForeColor = Color.FromArgb(140, 90, 40);
        }

        private void LoadFishImage()
        {
            string[] candidates = { "wooden_fish.png", "wooden_fish.jpg", "wooden_fish.jpeg" };
            foreach (var name in candidates)
            {
                try
                {
                    string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
                    if (File.Exists(path))
                    {
                        fishPicture.Image = Image.FromFile(path);
                        return;
                    }
                }
                catch { }
            }
            fishPicture.BackColor = Color.FromArgb(245, 240, 230);
            fishPicture.Paint += DrawWoodenFish;
        }

        // ==================== 简洁木鱼 ====================
        private void DrawWoodenFish(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = ((PictureBox)sender).ClientRectangle;

            int cx = r.Width / 2;
            int cy = r.Height / 2;
            int bw = 200;
            int bh = 140;

            // 木鱼主体
            using (var brush = new LinearGradientBrush(
                new Point(cx - bw / 2, cy - bh / 2),
                new Point(cx + bw / 2, cy + bh / 2),
                Color.FromArgb(210, 150, 90),
                Color.FromArgb(160, 100, 50)))
            {
                g.FillEllipse(brush, cx - bw / 2, cy - bh / 2, bw, bh);
            }
            using (var pen = new Pen(Color.FromArgb(120, 70, 30), 4))
            {
                g.DrawEllipse(pen, cx - bw / 2, cy - bh / 2, bw, bh);
            }

            // 顶部小把手
            using (var brush = new SolidBrush(Color.FromArgb(180, 120, 65)))
            {
                g.FillEllipse(brush, cx - 15, cy - bh / 2 - 18, 30, 30);
            }
            using (var pen = new Pen(Color.FromArgb(120, 70, 30), 3))
            {
                g.DrawEllipse(pen, cx - 15, cy - bh / 2 - 18, 30, 30);
            }

            // 中间开口缝
            using (var pen = new Pen(Color.FromArgb(90, 50, 20), 3))
            {
                g.DrawLine(pen, cx, cy - bh / 2 + 20, cx, cy + bh / 2 - 20);
            }

            // 敲击点
            int dotR = 16;
            using (var brush = new SolidBrush(Color.FromArgb(140, 80, 35)))
            {
                g.FillEllipse(brush, cx - dotR, cy + 10, dotR * 2, dotR * 2);
            }
        }

        private void InitSound()
        {
            try
            {
                string wavPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "wooden_fish.wav");
                if (File.Exists(wavPath))
                {
                    soundPlayer = new SoundPlayer(wavPath);
                    soundPlayer.Load();
                    hasSound = true;
                    return;
                }
            }
            catch { }
            hasSound = false;
        }

        private void PlayKnockSound()
        {
            if (hasSound && soundPlayer != null)
            {
                try { soundPlayer.Play(); } catch { }
            }
            else
            {
                SystemSounds.Beep.Play();
            }
        }

        private void OnFishClick(object sender, EventArgs e)
        {
            PlayKnockSound();
            tapCount++;
            UpdateCountDisplay();
            SaveCounter();
            StartKnockAnimation();
        }

        private void OnResetClick(object sender, EventArgs e)
        {
            if (tapCount == 0) return;
            var result = MessageBox.Show(
                string.Format("当前功德: {0}\n确定要归零吗？", tapCount),
                "功德归零",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                tapCount = 0;
                UpdateCountDisplay();
                SaveCounter();
            }
        }

        private void UpdateCountDisplay()
        {
            countLabel.Text = string.Format("功德: {0}", tapCount);
            countLabel.ForeColor = Color.FromArgb(200, 60, 30);
            var flash = new Timer { Interval = 120 };
            flash.Tick += (s1, e1) =>
            {
                countLabel.ForeColor = Color.FromArgb(160, 100, 50);
                flash.Stop();
                flash.Dispose();
            };
            flash.Start();
        }

        private void StartKnockAnimation()
        {
            if (animTimer.Enabled) return;
            animPhase = 0;
            animTimer.Start();
        }

        private void AnimTick(object sender, EventArgs e)
        {
            if (animPhase >= ANIM_STEPS)
            {
                fishPicture.Location = fishOrigin;
                fishPicture.Size = fishOriginSize;
                fishPicture.Invalidate();
                animTimer.Stop();
                return;
            }

            int dy = AnimOffsetY[animPhase];
            fishPicture.Location = new Point(fishOrigin.X, fishOrigin.Y + dy);

            float scale;
            if (animPhase < 4)
                scale = 1.0f - animPhase * 0.025f;
            else if (animPhase < 8)
                scale = 0.90f + (animPhase - 4) * 0.025f;
            else if (animPhase < 10)
                scale = 1.0f - (animPhase - 8) * 0.015f;
            else
                scale = 0.97f + (animPhase - 10) * 0.01f;

            int newW = (int)(fishOriginSize.Width * scale);
            int newH = (int)(fishOriginSize.Height * scale);
            int dx = (fishOriginSize.Width - newW) / 2;
            fishPicture.Size = new Size(newW, newH);
            fishPicture.Location = new Point(fishOrigin.X + dx, fishPicture.Location.Y);

            animPhase++;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveCounter();
            if (animTimer != null)
            {
                animTimer.Stop();
                animTimer.Dispose();
            }
            if (soundPlayer != null)
            {
                soundPlayer.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}