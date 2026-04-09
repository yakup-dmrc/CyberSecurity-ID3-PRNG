using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Radar_Knn_Terminal
{
    public partial class Form1 : Form
    {
        // --- ARAYÜZ ELEMANLARI ---
        Panel pnlRadar;
        Label lblStatus;
        NumericUpDown numK;
        Button btnReset;

        // --- VERİ LİSTELERİ ---
        List<RadarPoint> points = new List<RadarPoint>();
        RadarPoint targetPoint = null;

        public Form1()
        {
            InitializeTerminalUI();
            GenerateData();
        }

        // --- EKRAN TASARIMI (Sürükle-Bırak yerine kodla oluşturuyoruz) ---
        private void InitializeTerminalUI()
        {
            this.Text = "[RADAR_SİSTEMİ] v3.0 - K-NN Analizi";
            this.Size = new Size(600, 700);
            this.BackColor = Color.FromArgb(15, 23, 42); // Koyu Lacivert arka plan
            this.StartPosition = FormStartPosition.CenterScreen;

            // K Değeri Seçici
            Label lblK = new Label() { Text = "K (Komşu) Değeri:", ForeColor = Color.LightSkyBlue, Location = new Point(20, 20), AutoSize = true, Font = new Font("Consolas", 10F, FontStyle.Bold) };
            this.Controls.Add(lblK);

            numK = new NumericUpDown() { Location = new Point(160, 18), Size = new Size(50, 25), Value = 3, Minimum = 1, Maximum = 11, BackColor = Color.Black, ForeColor = Color.Lime };
            this.Controls.Add(numK);

            // Temizle Butonu
            btnReset = new Button() { Text = "RADARI SIFIRLA", Location = new Point(420, 15), Size = new Size(140, 30), BackColor = Color.Crimson, ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            btnReset.Click += (s, e) => { targetPoint = null; GenerateData(); pnlRadar.Invalidate(); lblStatus.Text = "> Sistem sıfırlandı. Yeni analiz için radara tıklayın."; };
            this.Controls.Add(btnReset);

            // Radar Ekranı (Panel)
            pnlRadar = new Panel() { Location = new Point(20, 60), Size = new Size(540, 500), BackColor = Color.FromArgb(30, 41, 59), Cursor = Cursors.Cross };
            pnlRadar.Paint += PnlRadar_Paint;
            pnlRadar.MouseClick += PnlRadar_MouseClick;
            this.Controls.Add(pnlRadar);

            // Durum Ekranı
            lblStatus = new Label() { Text = "> Sistem Hazır. Bilinmeyen bir sinyal için ekrana tıklayın.", Location = new Point(20, 580), AutoSize = true, ForeColor = Color.Lime, Font = new Font("Consolas", 11F) };
            this.Controls.Add(lblStatus);

            // Lejant (Bilgi)
            Label lblLegend = new Label() { Text = "■ Düşman (Kırmızı)   |   ■ Dost (Yeşil)   |   ● Tıklanan Hedef (Sarı)", Location = new Point(20, 610), AutoSize = true, ForeColor = Color.White };
            this.Controls.Add(lblLegend);
        }

        // --- VERİ ÜRETİMİ (Düşmanlar ve Dostlar) ---
        private void GenerateData()
        {
            points.Clear();
            Random rnd = new Random();

            // Sol üste Düşmanları yerleştir
            for (int i = 0; i < 20; i++)
                points.Add(new RadarPoint { X = rnd.Next(50, 250), Y = rnd.Next(50, 250), Type = "DÜŞMAN", Color = Color.Crimson });

            // Sağ alta Dostları yerleştir
            for (int i = 0; i < 20; i++)
                points.Add(new RadarPoint { X = rnd.Next(250, 480), Y = rnd.Next(250, 480), Type = "DOST", Color = Color.LimeGreen });

            // Araya sızmış 2 tane ajan (Düşman ama dostların bölgesinde)
            points.Add(new RadarPoint { X = 350, Y = 360, Type = "DÜŞMAN", Color = Color.Crimson });
            points.Add(new RadarPoint { X = 380, Y = 320, Type = "DÜŞMAN", Color = Color.Crimson });
        }

        // --- RADAR ÇİZİMİ ---
        private void PnlRadar_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Radar çizgileri
            Pen gridPen = new Pen(Color.FromArgb(50, 56, 189, 248), 1);
            g.DrawEllipse(gridPen, 20, 0, 500, 500);
            g.DrawEllipse(gridPen, 120, 100, 300, 300);
            g.DrawLine(gridPen, 270, 0, 270, 500);
            g.DrawLine(gridPen, 0, 250, 540, 250);

            // Noktaları çiz
            foreach (var p in points)
            {
                g.FillRectangle(new SolidBrush(p.Color), p.X, p.Y, 8, 8);
            }

            // Eğer bir yere tıkladıysak hedefi çiz
            if (targetPoint != null)
            {
                g.FillEllipse(Brushes.Yellow, targetPoint.X - 5, targetPoint.Y - 5, 12, 12);
                g.DrawEllipse(new Pen(Color.Yellow, 2), targetPoint.X - 10, targetPoint.Y - 10, 22, 22);
            }
        }

        // --- K-NN ALGORİTMASI (TIKLAMA OLAYI) ---
        private void PnlRadar_MouseClick(object sender, MouseEventArgs e)
        {
            targetPoint = new RadarPoint { X = e.X, Y = e.Y };
            int k = (int)numK.Value;

            // 1. Tıklanan noktanın diğer tüm noktalara olan uzaklığını hesapla
            var distances = points.Select(p => new
            {
                Point = p,
                Distance = Math.Sqrt(Math.Pow(p.X - e.X, 2) + Math.Pow(p.Y - e.Y, 2))
            }).ToList();

            // 2. Uzaklıkları küçükten büyüğe sırala ve ilk K tanesini (en yakınları) al
            var nearestNeighbors = distances.OrderBy(d => d.Distance).Take(k).ToList();

            // 3. Oylama yap (Dost mu çok, Düşman mı?)
            int enemyCount = nearestNeighbors.Count(n => n.Point.Type == "DÜŞMAN");
            int friendCount = nearestNeighbors.Count(n => n.Point.Type == "DOST");

            string result = enemyCount > friendCount ? "DÜŞMAN" : "DOST";

            // Ekranı güncelle
            lblStatus.Text = $"> ANALİZ SONUCU: {result} | ({k} komşuya soruldu: {enemyCount} Düşman, {friendCount} Dost)";
            lblStatus.ForeColor = result == "DÜŞMAN" ? Color.Crimson : Color.LimeGreen;
            pnlRadar.Invalidate(); // Radarı yeniden çizdirir
        }
    }

    // Basit bir veri modeli sınıfı
    public class RadarPoint
    {
        public int X { get; set; }
        public int Y { get; set; }
        public string Type { get; set; }
        public Color Color { get; set; }
    }
}