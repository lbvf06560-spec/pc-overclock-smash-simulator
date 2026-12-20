using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Windows.Forms;

namespace PC_Simulator
{
    public class ShopItem
    {
        public string Id, Name;
        public int Price, Pwr, Watts, MaxT;
        public double MaxV;
        public ShopItem(string id, string name, int price, int pwr, int w, int maxT, double maxV)
        {
            Id = id; Name = name; Price = price; Pwr = pwr; Watts = w; MaxT = maxT; MaxV = maxV;
        }
    }

    public class Part
    {
        public string Id, Name;
        public Rectangle R;
        public Color C;
        public bool Ins = true;
        public int Hp = 100, Watts = 30, MaxT = 90, Pwr = 20;
        public double Temp = 35, MaxV = 1.45;
        public Part(string id, string name, Rectangle r, Color c, int w, int maxT, double maxV, int pwr)
        {
            Id = id; Name = name; R = r; C = c; Watts = w; MaxT = maxT; MaxV = maxV; Pwr = pwr;
        }
    }

    public class Pt { public double X, Y, Vx, Vy; public int Sz, Life; public Color C; }

    public class PCSim : Form
    {
        int money = 15000, fps = 0, watts = 0;
        double fanAng = 0;
        bool run = false, soundOn = true;
        string tool = "ins";
        List<string> usedPromos = new List<string>();
        Random rnd = new Random();
        List<Part> parts = new List<Part>();
        List<ShopItem> catalog = new List<ShopItem>();
        List<ShopItem> owned = new List<ShopItem>();
        List<Pt> pts = new List<Pt>();
        Panel pnlMenu = new Panel(), pnlGame = new Panel();
        TrackBar tbVolt, tbLoad, tbFan;
        Label lblStats, lblVolt, lblLoad, lblFan, lblMoney;
        ListBox lbLog;
        PictureBox pb;

        public PCSim()
        {
            Text = "PC Overclock & Smash Simulator v0.0.2.4";
            Size = new Size(1040, 690);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(24, 26, 32);
            ForeColor = Color.White;
            Font = new Font("Segoe UI", 9f);
            BuildMenu();
            BuildGame();
            LoadGame();
            pnlGame.Visible = false;
            Controls.Add(pnlMenu);
            Controls.Add(pnlGame);
            KeyPreview = true;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.F12) OpenDevCheats(); };
            FormClosing += (s, e) => SaveGame();
        }

        string GetSavePath()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "PC_Overclock_Sim");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "save.txt");
        }

        void SaveGame()
        {
            try
            {
                
List<string> lines = new List<string>();
                lines.Add("PROMO=" + string.Join(",", usedPromos.ToArray()));
                lines.Add("MONEY=" + money);
                foreach (var p in parts)
                    lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture, "PART={0}|{1}|{2}|{3}|{4}|{5}|{6}|{7}", p.Id, p.Name, p.Pwr, p.Watts, p.MaxT, p.MaxV, p.Hp, p.Ins ? 1 : 0));
                foreach (var o in owned)
                    lines.Add("OWN=" + o.Name);
                File.WriteAllLines(GetSavePath(), lines.ToArray(), Encoding.UTF8);
            }
            catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
        }

        void LoadGame()
        {
            try
            {
                string path = GetSavePath();
                if (!File.Exists(path)) return;
                owned.Clear();
                foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    if (line.StartsWith("MONEY=")) int.TryParse(line.Substring(6), out money);
                    else if (line.StartsWith("PROMO=")) usedPromos = new List<string>(line.Substring(6).Split(new char[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                    else if (line.StartsWith("PART="))
                    {
                        string[] d = line.Substring(5).Split('|');
                        var s = parts.FirstOrDefault(x => x.Id == d[0]);
                        if (s != null && d.Length >= 8)
                        {
                            s.Name = d[1]; s.Pwr = int.Parse(d[2]); s.Watts = int.Parse(d[3]);
                            s.MaxT = int.Parse(d[4]); s.MaxV = double.Parse(d[5], System.Globalization.CultureInfo.InvariantCulture);
                            s.Hp = int.Parse(d[6]); s.Ins = d[7] == "1";
                        }
                    }
                    else if (line.StartsWith("OWN="))
                    {
                        var item = catalog.FirstOrDefault(x => x.Name == line.Substring(4));
                        if (item != null) owned.Add(item);
                    }
                }
                lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money);
                pb.Invalidate();
                Log("Сохранение загружено!");
            }
            catch { }
        }

        void ResetSave()
        {
            if (MessageBox.Show("Сбросить весь прогресс, деньги, детали и промокоды?", "Новая игра", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try
            {
                string path = GetSavePath();
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
            money = 15000;
            owned.Clear();
            usedPromos.Clear();
            parts.Clear();
            run = false;
            InitParts();
            lblMoney.Text = "Баланс: 15 000 ₽";
            SaveGame();
            pb.Invalidate();
            MessageBox.Show("Прогресс полностью сброшен!", "Готово");
        }

        void OpenDevCheats()
        {
            Form df = new Form { Text = "Dev Console", Size = new Size(360, 355), BackColor = Color.FromArgb(20, 24, 30), ForeColor = Color.White, StartPosition = FormStartPosition.CenterParent };
            Label l1 = new Label { Text = "Пароль разработчика:", Bounds = new Rectangle(15, 12, 310, 18) };
            TextBox tbPass = new TextBox { Bounds = new Rectangle(15, 32, 310, 24), PasswordChar = '*' };

            Label l2 = new Label { Text = "Сумма начисления / награда промокода (₽):", Bounds = new Rectangle(15, 64, 310, 18) };
            TextBox tbSum = new TextBox { Bounds = new Rectangle(15, 84, 310, 24), Text = "50000" };

            Button bOk = new Button { Text = "💰 Начислить деньги себе", Bounds = new Rectangle(15, 116, 310, 32), BackColor = Color.SeaGreen, FlatStyle = FlatStyle.Flat };
            bOk.Click += (s, e) => {
                if (!CheckDevPass(tbPass.Text)) return;
                int add;
                if (int.TryParse(tbSum.Text, out add)) {
                    money += add;
                    lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money);
                    SaveGame();
                    Log(string.Format("[DEV] Выдано {0:N0} ₽", add));
                    df.Close();
                } else MessageBox.Show("Введи число цифрами!");
            };

            Label l3 = new Label { Text = "Новый промокод для игроков:", Bounds = new Rectangle(15, 158, 310, 18) };
            TextBox tbNewPromo = new TextBox { Bounds = new Rectangle(15, 178, 310, 24), Text = "RTX_GIFT" };

            Label l4 = new Label { Text = "Подарочная деталь в промокод (необязательно):", Bounds = new Rectangle(15, 208, 310, 18) };
            ComboBox cbGift = new ComboBox { Bounds = new Rectangle(15, 228, 310, 24), DropDownStyle = ComboBoxStyle.DropDownList };
            cbGift.Items.Add("Без детали");
            foreach (var c in catalog) cbGift.Items.Add(c.Name);
            cbGift.SelectedIndex = 0;

            Button bGen = new Button { Text = "🔑 Скопировать строку для promos.txt", Bounds = new Rectangle(15, 264, 310, 34), BackColor = Color.DarkOrchid, FlatStyle = FlatStyle.Flat };
            bGen.Click += (s, e) => {
                if (!CheckDevPass(tbPass.Text)) return;
                string pCode = tbNewPromo.Text.Trim().ToUpper();
                if (string.IsNullOrEmpty(pCode)) return;
                string gift = cbGift.SelectedIndex > 0 ? cbGift.SelectedItem.ToString() : "";
                using (var sha = System.Security.Cryptography.SHA256.Create())
                {
                    string pHash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(pCode))).Replace("-", "");
                    string line = string.Format("{0}={1}|{2}", pHash, tbSum.Text.Trim(), gift);
                    Clipboard.SetText(line);
                    MessageBox.Show("Скопировано в буфер обмена:\n\n" + line + "\n\nВставь (Ctrl+V) в promos.txt на GitHub!", "Хеш промокода готов");
                }
            };

            df.Controls.AddRange(new Control[] { l1, tbPass, l2, tbSum, bOk, l3, tbNewPromo, l4, cbGift, bGen });
            df.ShowDialog(this);
        }

        bool CheckDevPass(string input)
        {
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(input))).Replace("-", "");
                if (hash != "110C0FEF5C163D5E2BCC29251B2C3D699FC38BDE068C60E5C4C895FC67BFDD5C")
                {
                    MessageBox.Show("Неверный пароль!", "Доступ запрещён");
                    return false;
                }
                return true;
            }
        }

        void BuildMenu()
        {
            pnlMenu.Dock = DockStyle.Fill;
            pnlMenu.BackColor = Color.FromArgb(14, 17, 22);
            Label title = new Label { Text = "PC OVERCLOCK & SMASH SIMULATOR", Bounds = new Rectangle(120, 50, 800, 55), Font = new Font("Segoe UI", 26f, FontStyle.Bold), ForeColor = Color.FromArgb(118, 185, 0), TextAlign = ContentAlignment.MiddleCenter };
            Label sub = new Label { Text = "ВЕРСИЯ 0.0.2.4  |  ПРОМОКОДЫ И АВТОСОХРАНЕНИЕ", Bounds = new Rectangle(120, 108, 800, 28), Font = new Font("Consolas", 11f), ForeColor = Color.Silver, TextAlign = ContentAlignment.MiddleCenter };
            pnlMenu.Controls.AddRange(new Control[] { title, sub });

            AddMenuBtn("▶  ИГРАТЬ", 380, 160, Color.SeaGreen, () => { pnlMenu.Visible = false; pnlGame.Visible = true; if (soundOn) SystemSounds.Asterisk.Play(); });
            Button bSnd = AddMenuBtn("🔊  ЗВУК: ВКЛ", 380, 214, Color.FromArgb(40, 48, 60), null);
            bSnd.Click += (s, e) => { soundOn = !soundOn; bSnd.Text = soundOn ? "🔊  ЗВУК: ВКЛ" : "🔇  ЗВУК: ВЫКЛ"; };
            AddMenuBtn("🎁  ПРОМОКОД", 380, 268, Color.DarkOrchid, () => OpenPromo());
            AddMenuBtn("⭐  ОТЗЫВЫ ИГРОКОВ", 380, 322, Color.RoyalBlue, () => OpenReviews());
            AddMenuBtn("🔄  СБРОС ПРОГРЕССА", 380, 376, Color.DarkGoldenrod, () => ResetSave());
            AddMenuBtn("ℹ  ОБ ИГРЕ", 380, 430, Color.DarkSlateBlue, () => MessageBox.Show("PC Overclock & Smash Simulator v0.0.2.3\n\n• Прогресс автоматически сохраняется и переносится между версиями\n• Система одноразовых промокодов\n• Магазин комплектующих, разгон и разрушения", "Об игре"));
            AddMenuBtn("✖  ВЫХОД", 380, 484, Color.Firebrick, () => { SaveGame(); Close(); });
        }

        Button AddMenuBtn(string txt, int x, int y, Color c, Action act)
        {
            Button b = new Button { Text = txt, Bounds = new Rectangle(x, y, 260, 46), BackColor = c, ForeColor = Color.White, Font = new Font("Segoe UI", 11.5f, FontStyle.Bold), FlatStyle = FlatStyle.Flat };
            if (act != null) b.Click += (s, e) => act();
            pnlMenu.Controls.Add(b);
            return b;
        }

        void OpenPromo()
        {
            Form pf = new Form { Text = "Активация промокода", Size = new Size(340, 165), BackColor = Color.FromArgb(20, 24, 30), ForeColor = Color.White, StartPosition = FormStartPosition.CenterParent };
            Label l1 = new Label { Text = "Введите промокод из тг канала / новостей:", Bounds = new Rectangle(15, 15, 295, 20) };
            TextBox tbCode = new TextBox { Bounds = new Rectangle(15, 40, 295, 24) };
            Button bAct = new Button { Text = "Активировать", Bounds = new Rectangle(15, 76, 295, 32), BackColor = Color.DarkOrchid, FlatStyle = FlatStyle.Flat };
            bAct.Click += (s, e) => {
                string code = tbCode.Text.Trim().ToUpper();
                if (string.IsNullOrEmpty(code)) return;
                if (usedPromos.Contains(code)) { MessageBox.Show("Этот промокод уже активирован!"); return; }

                int bonus = 0;
                string giftPartName = "";
                bool found = false;

                try
                {
                    System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072;
                    using (var sha = System.Security.Cryptography.SHA256.Create())
                    using (var wc = new System.Net.WebClient { Encoding = Encoding.UTF8 })
                    {
                        string codeHash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(code))).Replace("-", "");
                        string data = wc.DownloadString("https://raw.githubusercontent.com/lbvf06560-spec/pc-overclock-smash-simulator/main/promos.txt");
                        foreach (string line in data.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string[] kv = line.Split('=');
                            if (kv.Length == 2 && kv[0].Trim().ToUpper() == codeHash)
                            {
                                found = true;
                                string[] rewards = kv[1].Split('|');
                                int.TryParse(rewards[0].Trim(), out bonus);
                                if (rewards.Length > 1) giftPartName = rewards[1].Trim();
                            }
                        }
                    }
                }
                catch { MessageBox.Show("Не удалось связаться с сервером промокодов. Проверьте интернет!"); return; }

                if (found)
                {
                    usedPromos.Add(code);
                    string msg = "Промокод активирован!\n";
                    if (bonus > 0)
                    {
                        money += bonus;
                        lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money);
                        msg += string.Format("• Начислено: +{0:N0} ₽\n", bonus);
                    }
                    if (!string.IsNullOrEmpty(giftPartName))
                    {
                        var item = catalog.FirstOrDefault(x => x.Name.Equals(giftPartName, StringComparison.OrdinalIgnoreCase));
                        if (item != null)
                        {
                            owned.Add(item);
                            msg += "• Добавлено на склад: " + item.Name + "\n";
                        }
                    }
                    SaveGame();
                    MessageBox.Show(msg, "Подарок получен!");
                    pf.Close();
                }
                else MessageBox.Show("Неверный промокод или он уже неактивен!");
            };
            pf.Controls.AddRange(new Control[] { l1, tbCode, bAct });
            pf.ShowDialog(this);
        }

        void OpenReviews()
        {
            Form rf = new Form { Text = "Отзывы игроков — PC Overclock Simulator", Size = new Size(520, 460), BackColor = Color.FromArgb(20, 24, 30), ForeColor = Color.White, StartPosition = FormStartPosition.CenterParent };
            Label l1 = new Label { Text = "Оценка:", Bounds = new Rectangle(20, 18, 80, 22) };
            ComboBox cbRate = new ComboBox { Bounds = new Rectangle(100, 15, 210, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cbRate.Items.AddRange(new object[] { "★★★★★ (5/5 — Топ!)", "★★★★☆ (4/5 — Круто)", "★★★☆☆ (3/5 — Норм)", "★★☆☆☆ (2/5 — Сыро)", "★☆☆☆☆ (1/5 — Сгорел ПК)" });
            cbRate.SelectedIndex = 0;
            TextBox tbName = new TextBox { Bounds = new Rectangle(20, 50, 460, 24), Text = "Игрок" };
            TextBox tbText = new TextBox { Bounds = new Rectangle(20, 82, 460, 80), Multiline = true, Text = "Намайнил на RTX 5090 и сжёг её на 1.80V!" };
            ListBox lbRev = new ListBox { Bounds = new Rectangle(20, 215, 460, 185), BackColor = Color.FromArgb(12, 15, 20), ForeColor = Color.LightGreen };
            string revFile = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "reviews.txt");
            if (File.Exists(revFile)) lbRev.Items.AddRange(File.ReadAllLines(revFile, Encoding.UTF8));
            Button btnSend = new Button { Text = "Оставить отзыв", Bounds = new Rectangle(20, 172, 460, 32), BackColor = Color.SeaGreen, FlatStyle = FlatStyle.Flat };
            btnSend.Click += (s, e) => {
                string line = string.Format("[{0:dd.MM HH:mm}] {1} ({2}): {3}", DateTime.Now, tbName.Text, cbRate.Text.Substring(0, 5), tbText.Text.Replace("\r\n", " "));
                File.AppendAllLines(revFile, new string[] { line }, Encoding.UTF8);
                lbRev.Items.Add(line); tbText.Clear();
                MessageBox.Show("Спасибо! Ваш отзыв сохранён.", "Отзыв принят");
            };
            rf.Controls.AddRange(new Control[] { l1, cbRate, tbName, tbText, btnSend, lbRev });
            rf.ShowDialog(this);
        }

        void BuildGame()
        {
            pnlGame.Dock = DockStyle.Fill;
            InitCatalog();
            InitParts();
            AddBtn("⬅ В меню", 12, 5, 95, Color.FromArgb(55, 65, 80), () => { SaveGame(); pnlGame.Visible = false; pnlMenu.Visible = true; });
            AddBtn("⭐ Отзывы", 115, 5, 95, Color.DarkGoldenrod, () => OpenReviews());
            lblMoney = new Label { Text = "Баланс: 15 000 ₽", Bounds = new Rectangle(520, 8, 185, 24), ForeColor = Color.LightGreen, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
            AddBtn("Магазин", 710, 5, 95, Color.RoyalBlue, () => OpenShop());
            AddBtn("Комплектующие", 810, 5, 120, Color.DarkSlateBlue, () => OpenInv());
            AddBtn("Игры", 935, 5, 75, Color.SeaGreen, () => OpenGames());
            pnlGame.Controls.Add(lblMoney);
            pb = new PictureBox { Bounds = new Rectangle(12, 38, 670, 465), BackColor = Color.FromArgb(18, 20, 25) };
            pb.Paint += DrawPC; pb.MouseClick += ClickPC; pnlGame.Controls.Add(pb);
            lblStats = new Label { Bounds = new Rectangle(695, 40, 315, 45), ForeColor = Color.LightSkyBlue, Font = new Font("Consolas", 9.5f, FontStyle.Bold) };
            lblVolt = new Label { Text = "Напряжение: 1.15 V", Bounds = new Rectangle(695, 86, 280, 18) };
            tbVolt = new TrackBar { Bounds = new Rectangle(695, 104, 310, 42), Minimum = 80, Maximum = 180, Value = 115, TickStyle = TickStyle.None };
            lblLoad = new Label { Text = "Нагрузка: 20%", Bounds = new Rectangle(695, 146, 280, 18) };
            tbLoad = new TrackBar { Bounds = new Rectangle(695, 164, 310, 42), Minimum = 0, Maximum = 100, Value = 20, TickStyle = TickStyle.None };
            lblFan = new Label { Text = "Кулеры: 50%", Bounds = new Rectangle(695, 206, 280, 18) };
            tbFan = new TrackBar { Bounds = new Rectangle(695, 224, 310, 42), Minimum = 0, Maximum = 100, Value = 50, TickStyle = TickStyle.None };
            pnlGame.Controls.AddRange(new Control[] { lblStats, lblVolt, tbVolt, lblLoad, tbLoad, lblFan, tbFan });
            lblLoad.BringToFront(); lblFan.BringToFront();
            AddBtn("Старт / Стоп", 695, 260, 150, Color.SeaGreen, () => Toggle());
            AddBtn("Сброс частот", 855, 260, 150, Color.DimGray, () => { tbVolt.Value = 115; tbLoad.Value = 20; tbFan.Value = 50; Log("Частоты сброшены"); });
            AddBtn("Осмотр", 695, 300, 98, Color.SteelBlue, () => tool = "ins");
            AddBtn("Снять", 800, 300, 98, Color.SlateBlue, () => tool = "uns");
            AddBtn("Молоток", 905, 300, 100, Color.DarkOrange, () => tool = "ham");
            AddBtn("Лом", 695, 338, 98, Color.Firebrick, () => tool = "crw");
            AddBtn("Разнести", 800, 338, 98, Color.Crimson, () => SmashAll());
            AddBtn("Починить всё", 905, 338, 100, Color.Teal, () => RepairAll());
            AddBtn("Стекло +/-", 695, 382, 98, Color.FromArgb(55, 65, 80), () => TogglePart("glass"));
            AddBtn("GPU +/-", 800, 382, 98, Color.FromArgb(55, 65, 80), () => TogglePart("gpu"));
            AddBtn("БП +/-", 905, 382, 100, Color.FromArgb(55, 65, 80), () => TogglePart("psu"));
            AddBtn("CPU +/-", 695, 420, 98, Color.FromArgb(55, 65, 80), () => TogglePart("cpu"));
            AddBtn("SSD +/-", 800, 420, 98, Color.FromArgb(55, 65, 80), () => TogglePart("ssd"));
            AddBtn("ОЗУ +/-", 905, 420, 100, Color.FromArgb(55, 65, 80), () => TogglePart("ram"));
            lbLog = new ListBox { Bounds = new Rectangle(12, 512, 995, 125), BackColor = Color.FromArgb(15, 17, 22), ForeColor = Color.LightGray };
            pnlGame.Controls.Add(lbLog);
            Log("v0.0.2.1 готова! Все покупки и деньги сохраняются автоматически.");
            Timer t = new Timer { Interval = 50 }; t.Tick += SimTick; t.Start();
        }
        void AddBtn(string txt, int x, int y, int w, Color c, Action act) { Button b = new Button { Text = txt, Bounds = new Rectangle(x, y, w, 30), BackColor = c, FlatStyle = FlatStyle.Flat }; b.Click += (s, e) => act(); pnlGame.Controls.Add(b); }
        void Log(string s) { lbLog.Items.Add(s); lbLog.TopIndex = lbLog.Items.Count - 1; }
        void InitParts() {
            parts.Add(new Part("mobo", "Мат. плата H510M", new Rectangle(45, 50, 250, 260), Color.FromArgb(45, 52, 62), 25, 85, 1.35, 10));
            parts.Add(new Part("cpu", "Процессор Celeron + Кулер", new Rectangle(125, 85, 90, 90), Color.FromArgb(70, 80, 95), 58, 85, 1.38, 15));
            parts.Add(new Part("ram", "ОЗУ DDR4 8GB", new Rectangle(235, 75, 24, 120), Color.FromArgb(40, 110, 80), 8, 75, 1.40, 12));
            parts.Add(new Part("ssd", "NVMe SSD 256GB", new Rectangle(120, 195, 95, 26), Color.FromArgb(50, 90, 130), 6, 72, 1.50, 10));
            parts.Add(new Part("gpu", "Видеокарта GT 1030 2GB", new Rectangle(55, 235, 225, 52), Color.FromArgb(55, 65, 80), 30, 85, 1.38, 12));
            parts.Add(new Part("psu", "Блок питания 400W", new Rectangle(45, 330, 140, 85), Color.FromArgb(40, 44, 52), 400, 75, 1.40, 10));
            parts.Add(new Part("glass", "Боковое стекло", new Rectangle(30, 35, 330, 395), Color.FromArgb(65, 130, 180, 220), 0, 100, 2.0, 0));
        }
        void InitCatalog() {
            catalog.Add(new ShopItem("gpu", "GT 710 2GB", 3900, 6, 19, 80, 1.30)); catalog.Add(new ShopItem("gpu", "GT 1030 2GB", 7500, 12, 30, 85, 1.38));
            catalog.Add(new ShopItem("gpu", "GTX 1060 6GB", 14500, 35, 120, 86, 1.42)); catalog.Add(new ShopItem("gpu", "GTX 1080 Ti 11GB", 22000, 58, 250, 88, 1.45));
            catalog.Add(new ShopItem("gpu", "RTX 2080 Ti 11GB", 34000, 88, 250, 88, 1.48)); catalog.Add(new ShopItem("gpu", "RTX 3060 12GB", 31500, 76, 170, 86, 1.50));
            catalog.Add(new ShopItem("gpu", "RTX 3090 24GB", 89000, 155, 350, 88, 1.52)); catalog.Add(new ShopItem("gpu", "RTX 4070 Super 12GB", 68000, 140, 220, 86, 1.55));
            catalog.Add(new ShopItem("gpu", "RTX 4090 24GB", 195000, 230, 450, 85, 1.60)); catalog.Add(new ShopItem("gpu", "RTX 5080 16GB", 145000, 245, 360, 85, 1.62));
            catalog.Add(new ShopItem("gpu", "RTX 5090 32GB", 265000, 320, 575, 85, 1.65)); catalog.Add(new ShopItem("gpu", "RX 7900 XTX 24GB", 108000, 190, 355, 88, 1.58));
            catalog.Add(new ShopItem("cpu", "Core i3-12100F + Кулер", 8200, 38, 60, 92, 1.45)); catalog.Add(new ShopItem("cpu", "Ryzen 5 5600 + Башня", 11500, 55, 65, 95, 1.50));
            catalog.Add(new ShopItem("cpu", "Ryzen 7 7800X3D + СЖО", 42000, 125, 120, 89, 1.55)); catalog.Add(new ShopItem("cpu", "Core i9-14900K + СЖО 360", 54000, 150, 253, 100, 1.62));
            catalog.Add(new ShopItem("cpu", "Ryzen 9 9950X + СЖО 360", 69000, 165, 170, 95, 1.65));
            catalog.Add(new ShopItem("mobo", "Мат. плата B550M Pro", 9800, 35, 35, 92, 1.55)); catalog.Add(new ShopItem("mobo", "Мат. плата Z790 Extreme", 31000, 70, 50, 100, 1.75));
            catalog.Add(new ShopItem("mobo", "Мат. плата X870E Godlike", 68000, 95, 65, 105, 1.85));
            catalog.Add(new ShopItem("ram", "DDR4 16GB 3200MHz", 3800, 30, 10, 80, 1.50)); catalog.Add(new ShopItem("ram", "DDR5 32GB 6000MHz", 11200, 65, 16, 85, 1.60));
            catalog.Add(new ShopItem("ram", "DDR5 128GB 7200MHz RGB", 48000, 120, 30, 88, 1.72));
            catalog.Add(new ShopItem("psu", "DeepCool 600W", 5400, 25, 600, 82, 1.50)); catalog.Add(new ShopItem("psu", "Titan Gold 850W", 12800, 45, 850, 88, 1.65));
            catalog.Add(new ShopItem("psu", "Dark Power 1200W", 29500, 70, 1200, 92, 1.80)); catalog.Add(new ShopItem("psu", "ROG Thor 1600W", 64000, 95, 1600, 96, 1.95));
            catalog.Add(new ShopItem("ssd", "NVMe SSD 500GB", 4200, 18, 6, 78, 1.55)); catalog.Add(new ShopItem("ssd", "NVMe SSD Samsung 990 2TB", 17500, 45, 9, 84, 1.70));
        }
        void TogglePart(string id) { if (run) { Log("Сначала останови ПК!"); return; } var p = parts.First(x => x.Id == id); p.Ins = !p.Ins; SaveGame(); Log((p.Ins ? "Установлено: " : "Снято: ") + p.Name); pb.Invalidate(); }
        void Toggle() { if (!run) { if (parts.Any(p => p.Id != "glass" && (!p.Ins || p.Hp <= 0))) { Log("Нельзя запустить: не хватает детали!"); return; } run = true; Log("Тест запущен!"); } else { run = false; Log("Пауза"); } }
        void SmashAll() { run = false; foreach (var p in parts) if (p.Ins) { p.Hp = 0; Spawn(p.R.X + p.R.Width / 2, p.R.Y + p.R.Height / 2, Color.OrangeRed, 15); } if (soundOn) SystemSounds.Hand.Play(); SaveGame(); Log("ПК разнесён!"); pb.Invalidate(); }
        void RepairAll() { if (money < 1500) { Log("Нужно 1 500 ₽!"); return; } money -= 1500; lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money); foreach (var p in parts) { p.Hp = 100; p.Temp = 35; } SaveGame(); Log("Починено за 1 500 ₽!"); pb.Invalidate(); }
        void SimTick(object sender, EventArgs e) {
            if (!pnlGame.Visible) return; double v = tbVolt.Value / 100.0; lblVolt.Text = string.Format("Напряжение: {0:F2} V", v); lblLoad.Text = string.Format("Нагрузка: {0}%", tbLoad.Value); lblFan.Text = string.Format("Кулеры: {0}%", tbFan.Value);
            var psu = parts.First(x => x.Id == "psu"); int totScore = parts.Where(x => x.Id != "glass" && x.Ins && x.Hp > 0).Sum(x => x.Pwr);
            if (!run) { fps = 0; watts = 0; foreach (var p in parts) if (p.Temp > 30) p.Temp -= 0.8; } else {
                fanAng += 0.1 + tbFan.Value * 0.008; double loadF = 0.25 + (tbLoad.Value / 100.0) * 0.95, voltF = Math.Pow(v / 1.15, 2.0), coolF = 0.35 + (tbFan.Value / 100.0) * 0.85; int draw = 0;
                foreach (var p in parts) { if (p.Id == "glass" || p.Id == "psu") continue; int pW = (int)(p.Watts * loadF * voltF); draw += pW; p.Temp += ((32 + (pW * 0.65) / coolF) - p.Temp) * 0.12; if (v > p.MaxV && rnd.Next(0, 100) < 12) { p.Hp = 0; run = false; if (soundOn) SystemSounds.Hand.Play(); SaveGame(); Spawn(p.R.X + 30, p.R.Y + 20, Color.Yellow, 20); Log("ПРОБОЙ: " + p.Name); } if (p.Temp >= p.MaxT) { p.Hp = 0; run = false; if (soundOn) SystemSounds.Hand.Play(); SaveGame(); Spawn(p.R.X + 30, p.R.Y + 20, Color.Red, 25); Log("ПЕРЕГРЕВ: " + p.Name); } }
                watts = draw; psu.Temp += ((30 + (draw / (double)psu.Watts) * 42) - psu.Temp) * 0.12;
                if (draw > psu.Watts) { psu.Hp -= 5; if (psu.Hp <= 0) { psu.Hp = 0; run = false; if (soundOn) SystemSounds.Hand.Play(); SaveGame(); Spawn(psu.R.X + 60, psu.R.Y + 40, Color.Orange, 30); Log("ВЗОРВАЛСЯ " + psu.Name); } }
                fps = (int)(totScore * (0.4 + tbLoad.Value / 80.0) * (v / 1.15));
            }
            lblStats.Text = string.Format("FPS: {0} | Ватт: {1}/{2}W | GPU: {3:F0}°C\nCPU: {4:F0}°C | VRM: {5:F0}°C | БП: {6:F0}°C", fps, watts, psu.Watts, parts.First(x => x.Id == "gpu").Temp, parts.First(x => x.Id == "cpu").Temp, parts.First(x => x.Id == "mobo").Temp, psu.Temp);
            for (int i = pts.Count - 1; i >= 0; i--) { pts[i].X += pts[i].Vx; pts[i].Y += pts[i].Vy; pts[i].Life--; if (pts[i].Life <= 0) pts.RemoveAt(i); } pb.Invalidate();
        }
        void Spawn(int x, int y, Color c, int n) { for (int i = 0; i < n; i++) pts.Add(new Pt { X = x, Y = y, Vx = (rnd.NextDouble() - 0.5) * 8, Vy = (rnd.NextDouble() - 0.5) * 8, Sz = rnd.Next(3, 7), Life = rnd.Next(12, 25), C = c }); }
        void ClickPC(object sender, MouseEventArgs e) {
            var glass = parts.First(x => x.Id == "glass");
            for (int i = parts.Count - 1; i >= 0; i--) { var p = parts[i]; if (!p.Ins || !p.R.Contains(e.Location)) continue; if (p.Id != "glass" && glass.Ins && glass.Hp > 0 && (tool == "ham" || tool == "crw" || tool == "uns")) { Log("Сначала сними стекло!"); return; } if (tool == "ins") Log(string.Format("{0}: HP {1}% | T: {2:F1}°C", p.Name, p.Hp, p.Temp)); else if (tool == "uns") { if (run) { Log("Выключи ПК!"); return; } p.Ins = false; SaveGame(); Log("Снято: " + p.Name); } else if (tool == "ham") { p.Hp = Math.Max(0, p.Hp - 40); Spawn(e.X, e.Y, Color.Orange, 12); if (p.Hp == 0) run = false; SaveGame(); Log("Молоток: " + p.Name); } else if (tool == "crw") { p.Hp = 0; run = false; Spawn(e.X, e.Y, Color.Red, 20); SaveGame(); Log("Лом: " + p.Name); } pb.Invalidate(); return; }
            foreach (var p in parts) if (!p.Ins && p.R.Contains(e.Location)) { p.Ins = true; SaveGame(); Log("Поставлено: " + p.Name); pb.Invalidate(); return; }
        }
        void DrawFan(Graphics g, int x, int y, int sz, Pen p) { g.FillEllipse(Brushes.Black, x, y, sz, sz); g.DrawEllipse(p, x, y, sz, sz); int cx = x + sz / 2, cy = y + sz / 2, r = sz / 2 - 3; for (int k = 0; k < 4; k++) { double a = fanAng + k * (Math.PI / 2); g.DrawLine(p, cx, cy, cx + (int)(Math.Cos(a) * r), cy + (int)(Math.Sin(a) * r)); } g.FillEllipse(Brushes.DimGray, cx - 4, cy - 4, 8, 8); }
        void DrawPC(object sender, PaintEventArgs e) {
            Graphics g = e.Graphics; g.DrawRectangle(Pens.DimGray, 30, 35, 330, 395); DrawFan(g, 315, 65, 38, Pens.DeepSkyBlue); DrawFan(g, 315, 115, 38, Pens.DeepSkyBlue); DrawFan(g, 315, 165, 38, Pens.DeepSkyBlue); DrawFan(g, 34, 70, 34, Pens.DeepSkyBlue);
            foreach (var p in parts) { if (!p.Ins) continue; using (SolidBrush br = new SolidBrush(p.Hp <= 0 ? Color.FromArgb(40, 20, 20) : p.C)) g.FillRectangle(br, p.R); g.DrawRectangle(p.Temp > p.MaxT - 10 ? Pens.OrangeRed : Pens.Gray, p.R); if (p.Id != "glass") g.DrawString(string.Format("{0}\n{1:F0}°C | HP:{2}%", p.Name, p.Temp, p.Hp), Font, Brushes.White, p.R.X + 4, p.R.Y + 4); }
            var cpu = parts.First(x => x.Id == "cpu"); if (cpu.Ins) DrawFan(g, 148, 126, 42, cpu.Hp > 0 ? Pens.LimeGreen : Pens.Red);
            g.FillRectangle(Brushes.Black, 385, 65, 265, 180); g.DrawRectangle(Pens.Silver, 385, 65, 265, 180); g.FillRectangle(Brushes.DimGray, 495, 245, 45, 40);
            if (run) g.DrawString(string.Format("BENCHMARK OK\nFPS: {0}\nPOWER: {1}W", fps, watts), new Font("Consolas", 11f, FontStyle.Bold), Brushes.LimeGreen, 405, 95); else g.DrawString("NO SIGNAL", new Font("Consolas", 13f, FontStyle.Bold), Brushes.Salmon, 455, 140);
            foreach (var pt in pts) using (SolidBrush b = new SolidBrush(pt.C)) g.FillEllipse(b, (int)pt.X, (int)pt.Y, pt.Sz, pt.Sz);
        }
        void OpenShop() { Form f = new Form { Text = "Магазин", Size = new Size(470, 410), StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(26, 28, 35), ForeColor = Color.White }; ListBox lb = new ListBox { Bounds = new Rectangle(12, 12, 430, 300), BackColor = Color.FromArgb(35, 38, 46), ForeColor = Color.White }; foreach (var c in catalog) lb.Items.Add(string.Format("{0} — {1:N0} ₽ ({2}W, {3}°C)", c.Name, c.Price, c.Watts, c.MaxT)); Button b = new Button { Text = "Купить", Bounds = new Rectangle(12, 322, 430, 38), BackColor = Color.RoyalBlue, FlatStyle = FlatStyle.Flat }; b.Click += (s, e) => { if (lb.SelectedIndex < 0) return; var item = catalog[lb.SelectedIndex]; if (money < item.Price) { MessageBox.Show("Мало денег!"); return; } money -= item.Price; lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money); owned.Add(item); SaveGame(); Log("Куплено: " + item.Name); }; f.Controls.AddRange(new Control[] { lb, b }); f.ShowDialog(this); }
        void OpenInv() { Form f = new Form { Text = "Склад", Size = new Size(430, 340), StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(26, 28, 35), ForeColor = Color.White }; ListBox lb = new ListBox { Bounds = new Rectangle(12, 12, 390, 230), BackColor = Color.FromArgb(35, 38, 46), ForeColor = Color.White }; foreach (var o in owned) lb.Items.Add(o.Name); Button b = new Button { Text = "Установить", Bounds = new Rectangle(12, 252, 390, 38), BackColor = Color.DarkSlateBlue, FlatStyle = FlatStyle.Flat }; b.Click += (s, e) => { if (lb.SelectedIndex < 0) return; if (run) { MessageBox.Show("Останови ПК!"); return; } var item = owned[lb.SelectedIndex]; owned.RemoveAt(lb.SelectedIndex); var slot = parts.First(x => x.Id == item.Id); slot.Name = item.Name; slot.Pwr = item.Pwr; slot.Watts = item.Watts; slot.MaxT = item.MaxT; slot.MaxV = item.MaxV; slot.Hp = 100; slot.Temp = 35; slot.Ins = true; SaveGame(); pb.Invalidate(); Log("Установлено: " + item.Name); f.Close(); }; f.Controls.AddRange(new Control[] { lb, b }); f.ShowDialog(this); }
        void OpenGames() { if (!run) { MessageBox.Show("Включи ПК!"); return; } int pwr = parts.Where(x => x.Id != "glass" && x.Ins && x.Hp > 0).Sum(x => x.Pwr); int reward = Math.Max(80, pwr * 4); Form f = new Form { Text = "Игры", Size = new Size(380, 250), StartPosition = FormStartPosition.CenterParent, BackColor = Color.FromArgb(20, 26, 30), ForeColor = Color.White }; Label l = new Label { Text = string.Format("Доход: +{0:N0} ₽", reward), Bounds = new Rectangle(15, 15, 335, 30), ForeColor = Color.LightGreen }; Button b1 = new Button { Text = string.Format("Майнинг (+{0:N0} ₽)", reward), Bounds = new Rectangle(15, 55, 335, 55), BackColor = Color.SeaGreen, FlatStyle = FlatStyle.Flat }; b1.Click += (s, e) => { if (!run) { f.Close(); return; } money += reward; parts.First(x => x.Id == "gpu").Temp += 2.0; lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money); SaveGame(); }; Button b2 = new Button { Text = string.Format("Киберспорт (50% на +{0:N0} ₽)", reward * 4), Bounds = new Rectangle(15, 125, 335, 55), BackColor = Color.SlateBlue, FlatStyle = FlatStyle.Flat }; b2.Click += (s, e) => { if (!run) { f.Close(); return; } parts.First(x => x.Id == "cpu").Temp += 3.0; if (rnd.Next(0, 2) == 0) { money += reward * 4; lblMoney.Text = string.Format("Баланс: {0:N0} ₽", money); SaveGame(); MessageBox.Show("Победа! +" + (reward * 4) + " ₽"); } else MessageBox.Show("Поражение!"); }; f.Controls.AddRange(new Control[] { l, b1, b2 }); f.ShowDialog(this); }
        [STAThread] public static void Main() { Application.EnableVisualStyles(); Application.Run(new PCSim()); }
    }
}
