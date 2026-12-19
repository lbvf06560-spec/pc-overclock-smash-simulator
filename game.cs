using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

public class PCSim : Form {
    class Gpu { public string N; public int Tdp, Pwr; public double MaxV; public Gpu(string n, int t, int p, double v){ N=n; Tdp=t; Pwr=p; MaxV=v; } }
    class Part { public string Id, N; public double Hp=100; public bool Ins=true; public Rectangle R; public Color C; public Part(string i, string n, int x, int y, int w, int h, Color c){ Id=i; N=n; R=new Rectangle(x,y,w,h); C=c; } }
    class Pt { public float X, Y, Vx, Vy, Sz; public int Life; public Color C; }

    List<Gpu> gpus = new List<Gpu> {
        new Gpu("1995 NVIDIA NV1 (2MB)",10,1,1.35), new Gpu("1997 RIVA 128",15,3,1.35), new Gpu("1998 RIVA TNT",20,5,1.38),
        new Gpu("1999 RIVA TNT2",25,8,1.40), new Gpu("1999 GeForce 256",30,12,1.40), new Gpu("2000 GeForce2 Ultra",35,18,1.42),
        new Gpu("2001 GeForce3 Ti500",40,25,1.42), new Gpu("2002 GeForce4 Ti4600",50,35,1.45), new Gpu("2003 FX 5800 Ultra",75,45,1.45),
        new Gpu("2004 GeForce 6800",85,65,1.45), new Gpu("2005 GeForce 7800",95,90,1.48), new Gpu("2006 8800 GTX",155,140,1.48),
        new Gpu("2008 GTX 280",236,220,1.45), new Gpu("2010 GTX 480 (Печка)",250,290,1.38), new Gpu("2012 GTX 680",195,430,1.42),
        new Gpu("2014 GTX 980 Ti",250,760,1.42), new Gpu("2016 GTX 1060 6GB",120,720,1.40), new Gpu("2017 GTX 1080 Ti",250,1150,1.40),
        new Gpu("2018 RTX 2080 Ti",260,1450,1.38), new Gpu("2020 RTX 3060 12GB",170,1250,1.36), new Gpu("2020 RTX 3080",320,1950,1.35),
        new Gpu("2022 RTX 4080",320,2850,1.34), new Gpu("2022 RTX 4090",450,3750,1.34), new Gpu("2025 RTX 5080",360,3650,1.32),
        new Gpu("2025 RTX 5090 (32GB)",575,5200,1.32)
    };
    List<Part> parts = new List<Part>();
    List<Pt> pts = new List<Pt>();
    Random rnd = new Random();
    ComboBox cbGpu = new ComboBox(), cbPsu = new ComboBox();
    TrackBar tbVolt = new TrackBar(), tbLoad = new TrackBar(), tbFan = new TrackBar();
    Label lblStats = new Label(), lblVolt = new Label(), lblLoad = new Label(), lblFan = new Label();
    ListBox lbLog = new ListBox();
    PictureBox pb = new PictureBox();
    string tool = "ins"; bool run = true; double temp = 36; int watts = 60, fps = 0, psuW = 650; float fanAng = 0;

    public PCSim() {
        Text = "PC Overclock Simulator"; Size = new Size(1220, 680); BackColor = Color.FromArgb(13,17,23); ForeColor = Color.White; StartPosition = FormStartPosition.CenterScreen;
        parts.Add(new Part("glass","Боковое стекло",30,20,440,380,Color.FromArgb(40,120,200,255)));
        parts.Add(new Part("mobo","Мат. плата Z790",55,40,270,240,Color.FromArgb(27,38,49)));
        parts.Add(new Part("cpu","Процессор + Кулер",140,70,85,80,Color.FromArgb(46,64,83)));
        parts.Add(new Part("ram","ОЗУ 32 ГБ",245,65,36,95,Color.FromArgb(31,97,141)));
        parts.Add(new Part("gpu","Видеокарта",70,190,240,55,Color.FromArgb(118,185,0)));
        parts.Add(new Part("psu","Блок питания",55,300,150,70,Color.FromArgb(33,47,60)));
        parts.Add(new Part("ssd","NVMe SSD",225,310,105,45,Color.FromArgb(17,120,100)));
        lblStats.SetBounds(15,10,1170,28); lblStats.Font = new Font("Segoe UI",11,FontStyle.Bold); lblStats.ForeColor = Color.FromArgb(118,185,0); Controls.Add(lblStats);
        cbGpu.SetBounds(15,50,270,28); cbGpu.DropDownStyle = ComboBoxStyle.DropDownList;
        foreach(var g in gpus) cbGpu.Items.Add(g.N);
        cbGpu.SelectedIndex = gpus.Count - 1;
        cbGpu.SelectedIndexChanged += (s,e) => { parts[4].N = gpus[cbGpu.SelectedIndex].N; parts[4].Hp = 100; parts[4].Ins = true; temp = 38; Log("Установлена " + parts[4].N); };
        Controls.Add(cbGpu);
        lblVolt.SetBounds(15,90,270,20); Controls.Add(lblVolt);
        tbVolt.SetBounds(15,110,270,35); tbVolt.Minimum=70; tbVolt.Maximum=220; tbVolt.Value=100; tbVolt.TickStyle=TickStyle.None; Controls.Add(tbVolt);
        lblLoad.SetBounds(15,150,270,20); Controls.Add(lblLoad);
        tbLoad.SetBounds(15,170,270,35); tbLoad.Minimum=0; tbLoad.Maximum=100; tbLoad.Value=20; tbLoad.TickStyle=TickStyle.None; Controls.Add(tbLoad);
        lblFan.SetBounds(15,210,270,20); Controls.Add(lblFan);
        tbFan.SetBounds(15,230,270,35); tbFan.Minimum=0; tbFan.Maximum=100; tbFan.Value=50; tbFan.TickStyle=TickStyle.None; Controls.Add(tbFan);
        cbPsu.SetBounds(15,275,270,28); cbPsu.DropDownStyle = ComboBoxStyle.DropDownList;
        cbPsu.Items.AddRange(new object[]{"БП 300W (Офисный)","БП 650W (Bronze)","БП 1000W (Gold)","БП 1600W (Titanium)"});
        cbPsu.SelectedIndex = 1;
        cbPsu.SelectedIndexChanged += (s,e) => { int[] w={300,650,1000,1600}; psuW=w[cbPsu.SelectedIndex]; parts[5].Hp=100; parts[5].Ins=true; Log("БП: "+psuW+"W"); };
        Controls.Add(cbPsu);
        AddBtn("Старт / Стоп",15,315,130,() => { run=!run; Log(run?"Тест запущен":"Пауза"); });
        AddBtn("Сброс частот",155,315,130,() => { tbVolt.Value=100; tbLoad.Value=20; tbFan.Value=50; Log("Сброс"); });
        lbLog.SetBounds(15,355,270,260); lbLog.BackColor=Color.FromArgb(9,12,16); lbLog.ForeColor=Color.LightGray; Controls.Add(lbLog);
        pb.SetBounds(300,50,720,430); pb.BackColor=Color.FromArgb(9,12,16); pb.Paint += DrawPC; pb.MouseClick += ClickPC; Controls.Add(pb);
        AddBtn("Осмотр",300,490,105,() => tool="ins"); AddBtn("Снять",415,490,115,() => tool="uns");
        AddBtn("Молоток",540,490,105,() => tool="ham"); AddBtn("Лом",655,490,95,() => tool="crw");
        AddBtn("Разнести ПК",760,490,125,() => { foreach(var p in parts) if(p.Ins && p.Hp>0) Dmg(p,100,"разнос"); });
        AddBtn("Починить всё",895,490,125,() => { foreach(var p in parts){ p.Hp=100; p.Ins=true; } temp=35; Log("Починено!"); });
        AddBtn("Стекло +/-",1035,50,155,() => Toggle(0)); AddBtn("GPU +/-",1035,90,155,() => Toggle(4));
        AddBtn("ОЗУ +/-",1035,130,155,() => Toggle(3)); AddBtn("CPU +/-",1035,170,155,() => Toggle(2));
        AddBtn("SSD +/-",1035,210,155,() => Toggle(6)); AddBtn("БП +/-",1035,250,155,() => Toggle(5));
        parts[4].N = gpus[cbGpu.SelectedIndex].N;
        Timer t1 = new Timer { Interval = 250 }; t1.Tick += SimTick; t1.Start();
        Timer t2 = new Timer { Interval = 30 }; t2.Tick += (s,e) => pb.Invalidate(); t2.Start();
        Log("Готово! Крути ползунки или бери молоток.");
    }
    void AddBtn(string t, int x, int y, int w, Action a) { Button b = new Button { Text=t, BackColor=Color.FromArgb(33,38,45), FlatStyle=FlatStyle.Flat }; b.SetBounds(x,y,w,32); b.Click += (s,e) => a(); Controls.Add(b); }
    void Toggle(int i) { parts[i].Ins = !parts[i].Ins; Log((parts[i].Ins?"Поставлено: ":"Снято: ") + parts[i].N); }
    void Log(string m) { lbLog.Items.Add("> " + m); lbLog.TopIndex = lbLog.Items.Count - 1; }
    bool Alive() { int[] r={1,2,3,4,5}; foreach(int i in r) if(!parts[i].Ins || parts[i].Hp<=0) return false; return true; }
    void Spawn(int x, int y, Color c, int n) { for(int i=0;i<n;i++) pts.Add(new Pt{ X=x, Y=y, Vx=(float)(rnd.NextDouble()-0.5)*10, Vy=(float)(rnd.NextDouble()-0.5)*10-2, Sz=rnd.Next(3,7), Life=30, C=c }); }
    void Dmg(Part p, double d, string r) { if(!p.Ins || p.Hp<=0) return; p.Hp = Math.Max(0, p.Hp - d); Spawn(p.R.X+p.R.Width/2, p.R.Y+p.R.Height/2, Color.Orange, 12); if(p.Hp==0){ Spawn(p.R.X+p.R.Width/2, p.R.Y+p.R.Height/2, Color.Red, 28); Log("СЛОМАНО: " + p.N + " (" + r + ")"); } }
    void ClickPC(object s, MouseEventArgs e) { int[] ord = {0,4,3,2,6,5,1}; foreach(int i in ord) { Part p = parts[i]; if(p.Ins && p.R.Contains(e.Location)) { if(tool=="ins") Log(p.N + ": " + Math.Round(p.Hp) + "%"); else if(tool=="uns") { if(i!=0 && parts[0].Ins){ Log("Сначала сними стекло!"); return; } p.Ins=false; Log("Снято: "+p.N); } else if(tool=="ham") Dmg(p, 45, "молоток"); else if(tool=="crw") Dmg(p, 80, "лом"); return; } } }
    void SimTick(object s, EventArgs e) {
        double v = tbVolt.Value / 100.0; int l = tbLoad.Value, f = tbFan.Value; Gpu g = gpus[cbGpu.SelectedIndex];
        lblVolt.Text = "Напряжение: " + v.ToString("0.00") + " V (Макс " + g.MaxV.ToString("0.00") + "V)"; lblLoad.Text = "Нагрузка: " + l + "%"; lblFan.Text = "Кулеры: " + f + "%";
        bool al = Alive(); if(!al || !run) { temp = Math.Max(28, temp - 1.5); watts = al ? 35 : 0; fps = 0; lblStats.Text = "FPS: 0 | GPU: " + Math.Round(temp) + "°C | Ватт: " + watts + "W | " + (al?"ПРОСТОЙ":"СЛОМАН"); return; }
        watts = (int)Math.Round(65 + g.Tdp * Math.Pow(v, 2.3) * (0.25 + (l/100.0)*0.85)); temp += ((32 + watts * 0.22 * (1.35 - f/125.0)) - temp) * 0.18;
        fps = Math.Max(1, (int)Math.Round((g.Pwr * (l/40.0) * (1+(v-1)*0.55) * (temp>95?0.65:1)) / 4.0));
        if(v > g.MaxV) { double o = (v - g.MaxV) * 28; Dmg(parts[4], o, "вольтаж " + v.ToString("0.00") + "V"); Dmg(parts[1], o*0.4, "пробой VRM"); }
        if(temp > 105) { Dmg(parts[4], (temp-105)*0.6, "перегрев " + Math.Round(temp) + "°C"); Spawn(190, 215, Color.Gray, 3); }
        if(watts > psuW) { Dmg(parts[5], (watts-psuW)*0.08, "перегрузка БП " + watts + "W/" + psuW + "W"); if(rnd.NextDouble()>0.6) Spawn(130, 330, Color.Orange, 5); }
        lblStats.Text = "FPS: " + fps + " | GPU: " + Math.Round(temp) + "°C | Ватт: " + watts + "W | РАБОТАЕТ";
    }
    void DrawPC(object s, PaintEventArgs e) {
        Graphics g = e.Graphics; g.FillRectangle(new SolidBrush(Color.FromArgb(20,25,32)), 25, 15, 450, 390); g.DrawRectangle(new Pen(Color.FromArgb(48,54,61), 3), 25, 15, 450, 390);
        fanAng += (Alive() && run) ? (tbFan.Value / 15f + 2f) : 0;
        for(int i=0; i<3; i++) { int cx = 420, cy = 85 + i*115; g.FillEllipse(Brushes.Black, cx-35, cy-35, 70, 70); g.DrawEllipse(new Pen(Alive()?Color.FromArgb(118,185,0):Color.DimGray, 2), cx-35, cy-35, 70, 70); for(int b=0; b<5; b++) { double a = (fanAng + b*72) * Math.PI / 180; g.DrawLine(new Pen(Alive()?Color.LimeGreen:Color.Gray, 4), cx, cy, cx+(float)Math.Cos(a)*28, cy+(float)Math.Sin(a)*28); } }
        int[] ord = {1,2,3,6,5,4,0};
        foreach(int i in ord) { Part p = parts[i]; if(!p.Ins) continue; if(i == 0) { if(p.Hp > 0) { g.FillRectangle(new SolidBrush(p.C), p.R); g.DrawRectangle(new Pen(Color.DeepSkyBlue, 2), p.R); } if(p.Hp < 100) for(int c=0; c<(100-p.Hp)/12; c++) g.DrawLine(Pens.White, p.R.X+100+c*25, p.R.Y+50, p.R.X+150+c*20, p.R.Y+300); } else { g.FillRectangle(new SolidBrush(p.Hp>0 ? p.C : Color.FromArgb(50,15,15)), p.R); if(i==4 && p.Hp>0 && temp>75) g.FillRectangle(new SolidBrush(Color.FromArgb(Math.Min(180,(int)((temp-75)*4)), 255, 50, 0)), p.R); g.DrawRectangle(new Pen(p.Hp>0 ? Color.Gray : Color.Red, 2), p.R); g.DrawString(p.N, new Font("Segoe UI", 8, FontStyle.Bold), Brushes.White, p.R.X+6, p.R.Y+6); g.DrawString(p.Hp>0 ? "HP: "+Math.Round(p.Hp)+"%" : "СГОРЕЛО / РАЗБИТО", new Font("Consolas", 8), p.Hp>30?Brushes.LightSkyBlue:Brushes.Salmon, p.R.X+6, p.R.Y+24); } }
        g.FillRectangle(Brushes.Black, 495, 35, 205, 150); g.DrawRectangle(new Pen(Color.Gray, 2), 495, 35, 205, 150);
        if(Alive() && run) { g.FillRectangle(new SolidBrush(Color.FromArgb(15,35,15)), 500, 40, 195, 140); g.DrawString("BENCHMARK OK", new Font("Consolas", 11, FontStyle.Bold), Brushes.LimeGreen, 535, 75); g.DrawString("FPS: " + fps + " | " + Math.Round(temp) + "°C", new Font("Consolas", 10), Brushes.LimeGreen, 525, 105); } else g.DrawString("NO SIGNAL", new Font("Consolas", 13, FontStyle.Bold), Brushes.Red, 550, 100);
        for(int i=pts.Count-1; i>=0; i--) { Pt z=pts[i]; z.X+=z.Vx; z.Y+=z.Vy; z.Vy+=0.3f; z.Life--; g.FillEllipse(new SolidBrush(z.C), z.X, z.Y, z.Sz, z.Sz); if(z.Life<=0) pts.RemoveAt(i); }
    }
    [STAThread] static void Main() { Application.EnableVisualStyles(); Application.Run(new PCSim()); }
}
