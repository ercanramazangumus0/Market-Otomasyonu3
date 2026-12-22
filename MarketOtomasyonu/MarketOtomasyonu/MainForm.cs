using System.Data;
using Microsoft.Data.SqlClient;
using static MarketOtomasyonu.Db;

namespace MarketOtomasyonu
{
    public class MainForm : Form
    {
        static class Tema
        {
            public static readonly Color ArkaPlan  = Color.FromArgb(15, 23, 42);
            public static readonly Color Yuzey     = Color.FromArgb(30, 41, 59);
            public static readonly Color YuzeyKoyu = Color.FromArgb(23, 32, 51);
            public static readonly Color Girdi     = Color.FromArgb(11, 18, 32);
            public static readonly Color Cizgi     = Color.FromArgb(51, 65, 85);
            public static readonly Color Yazi      = Color.FromArgb(226, 232, 240);
            public static readonly Color SolukYazi = Color.FromArgb(148, 163, 184);
            public static readonly Color Vurgu     = Color.FromArgb(56, 189, 248);
            public static readonly Color Secim     = Color.FromArgb(37, 99, 235);

            public static readonly Color Ekle      = Color.FromArgb(16, 185, 129);
            public static readonly Color Guncelle  = Color.FromArgb(59, 130, 246);
            public static readonly Color Sil       = Color.FromArgb(239, 68, 68);
            public static readonly Color Temizle   = Color.FromArgb(100, 116, 139);
            public static readonly Color Satis     = Color.FromArgb(20, 184, 166);
            public static readonly Color Rapor     = Color.FromArgb(139, 92, 246);
        }

        DataGridView dgvKategori;
        TextBox txtKategoriAdi;
        int seciliKategoriID = 0;

        DataGridView dgvUrun;
        TextBox txtUrunAdi;
        ComboBox cmbUrunKategori;
        NumericUpDown nudFiyat, nudStok;
        int seciliUrunID = 0;

        DataGridView dgvMusteri;
        TextBox txtAd, txtSoyad, txtTelefon, txtSehir;
        int seciliMusteriID = 0;

        DataGridView dgvSatis;
        ComboBox cmbSatisMusteri, cmbSatisUrun;
        NumericUpDown nudAdet;
        int seciliSatisID = 0;

        DataGridView dgvRapor;
        Label lblRaporBaslik;

        public MainForm()
        {
            Text = "Market Otomasyonu";
            Width = 1100;
            Height = 650;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 10);
            BackColor = Tema.ArkaPlan;
            ForeColor = Tema.Yazi;

            var tabs = new TabControl
            {
                Dock = DockStyle.Fill,
                BackColor = Tema.ArkaPlan,
                DrawMode = TabDrawMode.OwnerDrawFixed,
                SizeMode = TabSizeMode.Fixed,
                ItemSize = new Size(150, 40),
                Font = new Font("Segoe UI", 10)
            };
            tabs.DrawItem += (s, e) => SekmeCiz(tabs, e);

            tabs.TabPages.Add(KategoriSekmesi());
            tabs.TabPages.Add(UrunSekmesi());
            tabs.TabPages.Add(MusteriSekmesi());
            tabs.TabPages.Add(SatisSekmesi());
            tabs.TabPages.Add(RaporSekmesi());
            Controls.Add(tabs);

            Load += (s, e) => HepsiniYenile();
        }

        static void SekmeCiz(TabControl tabs, DrawItemEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int baslikYuksekligi = tabs.DisplayRectangle.Top;

            using (var serit = new SolidBrush(Tema.ArkaPlan))
                g.FillRectangle(serit, 0, 0, tabs.Width, baslikYuksekligi);
            using (var cizgi = new Pen(Tema.Cizgi, 1))
                g.DrawLine(cizgi, 0, baslikYuksekligi - 1, tabs.Width, baslikYuksekligi - 1);

            using var yaziFirca = new SolidBrush(Tema.Yazi);
            using var solukFirca = new SolidBrush(Tema.SolukYazi);
            using var seciliFont = new Font("Segoe UI Semibold", 10);
            using var normalFont = new Font("Segoe UI", 10);
            using var sf = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            for (int i = 0; i < tabs.TabPages.Count; i++)
            {
                var rect = tabs.GetTabRect(i);
                bool secili = i == tabs.SelectedIndex;
                var alan = new Rectangle(rect.X + 4, rect.Y + 6, rect.Width - 8, rect.Height - 6);

                if (secili)
                {
                    using var yol = UstKoseYolu(alan, 10);
                    using var firca = new SolidBrush(Tema.Yuzey);
                    g.FillPath(firca, yol);
                    using var vurgu = new SolidBrush(Tema.Vurgu);
                    g.FillRectangle(vurgu, alan.X + 18, alan.Bottom - 3, alan.Width - 36, 3);
                }

                g.DrawString(tabs.TabPages[i].Text, secili ? seciliFont : normalFont,
                    secili ? yaziFirca : solukFirca, alan, sf);
            }
        }

        static System.Drawing.Drawing2D.GraphicsPath UstKoseYolu(Rectangle r, int cap)
        {
            var yol = new System.Drawing.Drawing2D.GraphicsPath();
            int d = cap * 2;
            yol.AddArc(r.X, r.Y, d, d, 180, 90);
            yol.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            yol.AddLine(r.Right, r.Y + cap, r.Right, r.Bottom);
            yol.AddLine(r.Right, r.Bottom, r.X, r.Bottom);
            yol.AddLine(r.X, r.Bottom, r.X, r.Y + cap);
            yol.CloseFigure();
            return yol;
        }

        static Color Acik(Color c, float oran = 0.15f) => Color.FromArgb(
            Math.Min(255, (int)(c.R + (255 - c.R) * oran)),
            Math.Min(255, (int)(c.G + (255 - c.G) * oran)),
            Math.Min(255, (int)(c.B + (255 - c.B) * oran)));

        static DataGridView YeniGrid() => new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Tema.ArkaPlan,
            BorderStyle = BorderStyle.None,
            GridColor = Tema.Cizgi,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 40,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            RowTemplate = { Height = 34 },
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Tema.Yuzey,
                ForeColor = Tema.Yazi,
                SelectionBackColor = Tema.Secim,
                SelectionForeColor = Color.White
            },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Tema.YuzeyKoyu,
                ForeColor = Tema.Yazi,
                SelectionBackColor = Tema.Secim,
                SelectionForeColor = Color.White
            },
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Tema.YuzeyKoyu,
                ForeColor = Tema.Vurgu,
                SelectionBackColor = Tema.YuzeyKoyu,
                SelectionForeColor = Tema.Vurgu,
                Font = new Font("Segoe UI Semibold", 10)
            }
        };

        static FlowLayoutPanel YeniPanel() => new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 270,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            Padding = new Padding(10),
            BackColor = Tema.Yuzey
        };

        static T Alan<T>(FlowLayoutPanel panel, string etiket, T kontrol) where T : Control
        {
            panel.Controls.Add(new Label
            {
                Text = etiket,
                AutoSize = true,
                ForeColor = Tema.Yazi,
                Font = new Font("Segoe UI Semibold", 10),
                Margin = new Padding(0, 8, 0, 2)
            });

            switch (kontrol)
            {
                case TextBox tb:
                    tb.BorderStyle = BorderStyle.FixedSingle;
                    tb.BackColor = Tema.Girdi;
                    tb.ForeColor = Tema.Yazi;
                    break;
                case NumericUpDown nud:
                    nud.BorderStyle = BorderStyle.FixedSingle;
                    nud.BackColor = Tema.Girdi;
                    nud.ForeColor = Tema.Yazi;
                    break;
                case ComboBox cmb:
                    cmb.FlatStyle = FlatStyle.Flat;
                    cmb.BackColor = Tema.Girdi;
                    cmb.ForeColor = Tema.Yazi;
                    break;
            }

            kontrol.Width = 230;
            panel.Controls.Add(kontrol);
            return kontrol;
        }

        static Button Buton(FlowLayoutPanel panel, string yazi, Color renk, EventHandler tikla)
        {
            var b = new Button
            {
                Text = yazi, Width = 230, Height = 38, BackColor = renk, ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 10),
                Cursor = Cursors.Hand, Margin = new Padding(0, 8, 0, 0)
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Acik(renk);
            b.FlatAppearance.MouseDownBackColor = Acik(renk, 0.30f);
            b.Click += tikla;
            panel.Controls.Add(b);
            return b;
        }

        static TabPage Sekme(string baslik, FlowLayoutPanel panel, DataGridView grid)
        {
            var tp = new TabPage(baslik) { BackColor = Tema.ArkaPlan, ForeColor = Tema.Yazi };
            tp.Controls.Add(grid);
            tp.Controls.Add(panel);
            grid.BringToFront();
            return tp;
        }

        static void Gizle(DataGridView grid, params string[] kolonlar)
        {
            foreach (var k in kolonlar)
                if (grid.Columns.Contains(k)) grid.Columns[k].Visible = false;
        }

        static NumericUpDown Sayi(decimal max, int ondalik = 0) =>
            new NumericUpDown { Maximum = max, DecimalPlaces = ondalik, Minimum = 0 };

        static void ComboDoldur(ComboBox cmb, string spAdi, string gorunen, string deger)
        {
            cmb.DataSource = Tablo(spAdi);
            cmb.DisplayMember = gorunen;
            cmb.ValueMember = deger;
            cmb.SelectedIndex = -1;
        }

        void Islem(Action islem, string basariMesaji)
        {
            try
            {
                islem();
                HepsiniYenile();
                MessageBox.Show(basariMesaji, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(ex.Message, "Veritabanı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static bool Uyar(bool kosul, string mesaj)
        {
            if (kosul) MessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return kosul;
        }

        void HepsiniYenile()
        {
            try
            {
                dgvKategori.DataSource = Tablo("sp_KategoriListele");
                dgvUrun.DataSource = Tablo("sp_UrunListele");
                Gizle(dgvUrun, "KategoriID");
                dgvMusteri.DataSource = Tablo("sp_MusteriListele");
                Gizle(dgvMusteri, "AdSoyad");
                dgvSatis.DataSource = Tablo("sp_SatisListele");
                Gizle(dgvSatis, "MusteriID", "UrunID");

                ComboDoldur(cmbUrunKategori, "sp_KategoriListele", "KategoriAdi", "KategoriID");
                ComboDoldur(cmbSatisMusteri, "sp_MusteriListele", "AdSoyad", "MusteriID");
                ComboDoldur(cmbSatisUrun, "sp_UrunListele", "UrunAdi", "UrunID");
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Veritabanına bağlanılamadı.\nDb.cs içindeki bağlantı cümlesini kontrol edin.\n\n" + ex.Message,
                    "Bağlantı Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        TabPage KategoriSekmesi()
        {
            var p = YeniPanel();
            dgvKategori = YeniGrid();
            txtKategoriAdi = Alan(p, "Kategori Adı", new TextBox());

            Buton(p, "Ekle", Tema.Ekle, (s, e) =>
            {
                if (Uyar(txtKategoriAdi.Text.Trim() == "", "Kategori adı boş olamaz.")) return;
                Islem(() => Calistir("sp_KategoriEkle", P("@KategoriAdi", txtKategoriAdi.Text.Trim())), "Kategori eklendi.");
            });
            Buton(p, "Güncelle", Tema.Guncelle, (s, e) =>
            {
                if (Uyar(seciliKategoriID == 0, "Listeden bir kategori seçin.")) return;
                Islem(() => Calistir("sp_KategoriGuncelle", P("@KategoriID", seciliKategoriID),
                    P("@KategoriAdi", txtKategoriAdi.Text.Trim())), "Kategori güncellendi.");
            });
            Buton(p, "Sil", Tema.Sil, (s, e) =>
            {
                if (Uyar(seciliKategoriID == 0, "Listeden bir kategori seçin.")) return;
                Islem(() => Calistir("sp_KategoriSil", P("@KategoriID", seciliKategoriID)), "Kategori silindi.");
                seciliKategoriID = 0;
            });
            Buton(p, "Temizle", Tema.Temizle, (s, e) => { seciliKategoriID = 0; txtKategoriAdi.Clear(); });

            dgvKategori.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var r = dgvKategori.Rows[e.RowIndex];
                seciliKategoriID = Convert.ToInt32(r.Cells["KategoriID"].Value);
                txtKategoriAdi.Text = r.Cells["KategoriAdi"].Value.ToString();
            };
            return Sekme("Kategoriler", p, dgvKategori);
        }

        TabPage UrunSekmesi()
        {
            var p = YeniPanel();
            dgvUrun = YeniGrid();
            txtUrunAdi = Alan(p, "Ürün Adı", new TextBox());
            cmbUrunKategori = Alan(p, "Kategori", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
            nudFiyat = Alan(p, "Fiyat (₺)", Sayi(1000000, 2));
            nudStok = Alan(p, "Stok", Sayi(100000));

            SqlParameter[] Parametreler() => new[]
            {
                P("@UrunAdi", txtUrunAdi.Text.Trim()),
                P("@KategoriID", cmbUrunKategori.SelectedValue),
                P("@Fiyat", nudFiyat.Value),
                P("@Stok", (int)nudStok.Value)
            };
            bool Gecersiz() => Uyar(txtUrunAdi.Text.Trim() == "" || cmbUrunKategori.SelectedIndex < 0,
                                    "Ürün adı ve kategori zorunludur.");

            Buton(p, "Ekle", Tema.Ekle, (s, e) =>
            {
                if (Gecersiz()) return;
                Islem(() => Calistir("sp_UrunEkle", Parametreler()), "Ürün eklendi.");
            });
            Buton(p, "Güncelle", Tema.Guncelle, (s, e) =>
            {
                if (Uyar(seciliUrunID == 0, "Listeden bir ürün seçin.") || Gecersiz()) return;
                var prm = Parametreler().Prepend(P("@UrunID", seciliUrunID)).ToArray();
                Islem(() => Calistir("sp_UrunGuncelle", prm), "Ürün güncellendi.");
            });
            Buton(p, "Sil", Tema.Sil, (s, e) =>
            {
                if (Uyar(seciliUrunID == 0, "Listeden bir ürün seçin.")) return;
                Islem(() => Calistir("sp_UrunSil", P("@UrunID", seciliUrunID)), "Ürün silindi.");
                seciliUrunID = 0;
            });
            Buton(p, "Temizle", Tema.Temizle, (s, e) =>
            {
                seciliUrunID = 0; txtUrunAdi.Clear(); cmbUrunKategori.SelectedIndex = -1;
                nudFiyat.Value = 0; nudStok.Value = 0;
            });

            dgvUrun.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var r = dgvUrun.Rows[e.RowIndex];
                seciliUrunID = Convert.ToInt32(r.Cells["UrunID"].Value);
                txtUrunAdi.Text = r.Cells["UrunAdi"].Value.ToString();
                cmbUrunKategori.SelectedValue = r.Cells["KategoriID"].Value;
                nudFiyat.Value = Convert.ToDecimal(r.Cells["Fiyat"].Value);
                nudStok.Value = Math.Max(0, Convert.ToDecimal(r.Cells["Stok"].Value));
            };
            return Sekme("Ürünler", p, dgvUrun);
        }

        TabPage MusteriSekmesi()
        {
            var p = YeniPanel();
            dgvMusteri = YeniGrid();
            txtAd = Alan(p, "Ad", new TextBox());
            txtSoyad = Alan(p, "Soyad", new TextBox());
            txtTelefon = Alan(p, "Telefon", new TextBox());
            txtSehir = Alan(p, "Şehir", new TextBox());

            SqlParameter[] Parametreler() => new[]
            {
                P("@Ad", txtAd.Text.Trim()), P("@Soyad", txtSoyad.Text.Trim()),
                P("@Telefon", txtTelefon.Text.Trim()), P("@Sehir", txtSehir.Text.Trim())
            };
            bool Gecersiz() => Uyar(txtAd.Text.Trim() == "" || txtSoyad.Text.Trim() == "", "Ad ve soyad zorunludur.");

            Buton(p, "Ekle", Tema.Ekle, (s, e) =>
            {
                if (Gecersiz()) return;
                Islem(() => Calistir("sp_MusteriEkle", Parametreler()), "Müşteri eklendi.");
            });
            Buton(p, "Güncelle", Tema.Guncelle, (s, e) =>
            {
                if (Uyar(seciliMusteriID == 0, "Listeden bir müşteri seçin.") || Gecersiz()) return;
                var prm = Parametreler().Prepend(P("@MusteriID", seciliMusteriID)).ToArray();
                Islem(() => Calistir("sp_MusteriGuncelle", prm), "Müşteri güncellendi.");
            });
            Buton(p, "Sil", Tema.Sil, (s, e) =>
            {
                if (Uyar(seciliMusteriID == 0, "Listeden bir müşteri seçin.")) return;
                Islem(() => Calistir("sp_MusteriSil", P("@MusteriID", seciliMusteriID)), "Müşteri silindi.");
                seciliMusteriID = 0;
            });
            Buton(p, "Temizle", Tema.Temizle, (s, e) =>
            {
                seciliMusteriID = 0; txtAd.Clear(); txtSoyad.Clear(); txtTelefon.Clear(); txtSehir.Clear();
            });

            dgvMusteri.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var r = dgvMusteri.Rows[e.RowIndex];
                seciliMusteriID = Convert.ToInt32(r.Cells["MusteriID"].Value);
                txtAd.Text = r.Cells["Ad"].Value.ToString();
                txtSoyad.Text = r.Cells["Soyad"].Value.ToString();
                txtTelefon.Text = r.Cells["Telefon"].Value?.ToString();
                txtSehir.Text = r.Cells["Sehir"].Value?.ToString();
            };
            return Sekme("Müşteriler", p, dgvMusteri);
        }

        TabPage SatisSekmesi()
        {
            var p = YeniPanel();
            dgvSatis = YeniGrid();
            cmbSatisMusteri = Alan(p, "Müşteri", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
            cmbSatisUrun = Alan(p, "Ürün", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList });
            nudAdet = Alan(p, "Adet", Sayi(10000));
            nudAdet.Minimum = 1;
            p.Controls.Add(new Label
            {
                Text = "Not: Stok, trigger ile otomatik\ndüşer / geri eklenir.",
                AutoSize = true, ForeColor = Tema.SolukYazi, Margin = new Padding(0, 6, 0, 0)
            });

            bool Gecersiz() => Uyar(cmbSatisMusteri.SelectedIndex < 0 || cmbSatisUrun.SelectedIndex < 0,
                                    "Müşteri ve ürün seçin.");

            Buton(p, "Satış Yap", Tema.Satis, (s, e) =>
            {
                if (Gecersiz()) return;
                Islem(() => Calistir("sp_SatisEkle", P("@MusteriID", cmbSatisMusteri.SelectedValue),
                    P("@UrunID", cmbSatisUrun.SelectedValue), P("@Adet", (int)nudAdet.Value)), "Satış kaydedildi.");
            });
            Buton(p, "Güncelle", Tema.Guncelle, (s, e) =>
            {
                if (Uyar(seciliSatisID == 0, "Listeden bir satış seçin.") || Gecersiz()) return;
                Islem(() => Calistir("sp_SatisGuncelle", P("@SatisID", seciliSatisID),
                    P("@MusteriID", cmbSatisMusteri.SelectedValue), P("@UrunID", cmbSatisUrun.SelectedValue),
                    P("@Adet", (int)nudAdet.Value)), "Satış güncellendi.");
            });
            Buton(p, "Sil", Tema.Sil, (s, e) =>
            {
                if (Uyar(seciliSatisID == 0, "Listeden bir satış seçin.")) return;
                Islem(() => Calistir("sp_SatisSil", P("@SatisID", seciliSatisID)), "Satış silindi, stok geri eklendi.");
                seciliSatisID = 0;
            });
            Buton(p, "Temizle", Tema.Temizle, (s, e) =>
            {
                seciliSatisID = 0; cmbSatisMusteri.SelectedIndex = -1; cmbSatisUrun.SelectedIndex = -1; nudAdet.Value = 1;
            });

            dgvSatis.CellClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                var r = dgvSatis.Rows[e.RowIndex];
                seciliSatisID = Convert.ToInt32(r.Cells["SatisID"].Value);
                cmbSatisMusteri.SelectedValue = r.Cells["MusteriID"].Value;
                cmbSatisUrun.SelectedValue = r.Cells["UrunID"].Value;
                nudAdet.Value = Convert.ToDecimal(r.Cells["Adet"].Value);
            };
            return Sekme("Satışlar", p, dgvSatis);
        }

        TabPage RaporSekmesi()
        {
            var p = YeniPanel();
            dgvRapor = YeniGrid();
            lblRaporBaslik = new Label
            {
                Text = "Bir rapor seçin", AutoSize = true, ForeColor = Tema.Vurgu,
                Font = new Font("Segoe UI Semibold", 11, FontStyle.Bold), Margin = new Padding(0, 4, 0, 4)
            };
            p.Controls.Add(lblRaporBaslik);

            void Rapor(string baslik, string sp) =>
                Buton(p, baslik, Tema.Rapor, (s, e) =>
                {
                    try { dgvRapor.DataSource = Tablo(sp); lblRaporBaslik.Text = baslik; }
                    catch (SqlException ex) { MessageBox.Show(ex.Message, "Hata"); }
                });

            Rapor("En Pahalı Ürün", "sp_RaporEnPahaliUrun");
            Rapor("En Çok Ürün Alan Müşteri", "sp_RaporEnCokUrunAlanMusteri");
            Rapor("En Çok Satan Ürün", "sp_RaporEnCokSatanUrun");
            Rapor("Kategori Satış Özeti", "sp_RaporKategoriSatisOzeti");

            return Sekme("Raporlar", p, dgvRapor);
        }
    }
}
