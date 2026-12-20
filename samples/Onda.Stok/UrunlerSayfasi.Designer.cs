#nullable disable
namespace Onda.Stok
{
    partial class UrunlerSayfasi
    {
        /// <summary>Gerekli tasarımcı değişkeni.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Kullanılan tüm kaynakları temizleyin.</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary>Tasarımcı desteği için gerekli metot; bu metodun içeriğini kod düzenleyicisiyle değiştirmeyin.</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            Onda.OndaGridColumn colKod = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colAd = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colKategori = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colBirimFiyat = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colStok = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colKritikStok = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colSonGiris = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colAktif = new Onda.OndaGridColumn();
            this.urunKaynak = new System.Windows.Forms.BindingSource(this.components);
            this.lblBaslik = new Onda.OndaLabel();
            this.lblOzet = new Onda.OndaLabel();
            this.btnYeni = new Onda.OndaButton();
            this.btnDuzenle = new Onda.OndaButton();
            this.btnSil = new Onda.OndaButton();
            this.btnIceAktar = new Onda.OndaButton();
            this.btnYenile = new Onda.OndaButton();
            this.grid = new Onda.OndaGrid();
            ((System.ComponentModel.ISupportInitialize)(this.urunKaynak)).BeginInit();
            this.SuspendLayout();
            //
            // colKod
            //
            colKod.Caption = "Kod";
            colKod.Field = "Kod";
            colKod.Width = 90;
            //
            // colAd
            //
            colAd.Caption = "Ürün adı";
            colAd.Field = "Ad";
            colAd.Fill = true;
            colAd.Width = 170;
            //
            // colKategori
            //
            colKategori.Caption = "Kategori";
            colKategori.Field = "Kategori";
            colKategori.Width = 150;
            //
            // colBirimFiyat
            //
            colBirimFiyat.Caption = "Birim fiyat";
            colBirimFiyat.Field = "BirimFiyat";
            colBirimFiyat.Kind = Onda.OndaColumnKind.Money;
            colBirimFiyat.Width = 110;
            //
            // colStok
            //
            colStok.Caption = "Stok";
            colStok.Field = "Stok";
            colStok.Kind = Onda.OndaColumnKind.Number;
            colStok.ShowTotal = true;
            colStok.Width = 80;
            //
            // colKritikStok
            //
            colKritikStok.Caption = "Kritik";
            colKritikStok.Field = "KritikStok";
            colKritikStok.Kind = Onda.OndaColumnKind.Number;
            colKritikStok.Width = 80;
            //
            // colSonGiris
            //
            colSonGiris.Caption = "Son giriş";
            colSonGiris.Field = "SonGiris";
            colSonGiris.Kind = Onda.OndaColumnKind.Date;
            colSonGiris.Width = 105;
            //
            // colAktif
            //
            colAktif.Caption = "Aktif";
            colAktif.Field = "Aktif";
            colAktif.Kind = Onda.OndaColumnKind.Check;
            colAktif.Width = 60;
            //
            // urunKaynak
            //
            this.urunKaynak.DataSource = typeof(Onda.Stok.Urun);
            //
            // lblBaslik
            //
            this.lblBaslik.AutoSize = false;
            this.lblBaslik.Location = new System.Drawing.Point(24, 18);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Size = new System.Drawing.Size(400, 40);
            this.lblBaslik.Style = Onda.OndaLabelStyle.Header;
            this.lblBaslik.TabIndex = 0;
            this.lblBaslik.Text = "Ürünler";
            //
            // lblOzet
            //
            this.lblOzet.AutoSize = false;
            this.lblOzet.Location = new System.Drawing.Point(26, 60);
            this.lblOzet.Name = "lblOzet";
            this.lblOzet.Size = new System.Drawing.Size(700, 22);
            this.lblOzet.Style = Onda.OndaLabelStyle.Muted;
            this.lblOzet.TabIndex = 1;
            this.lblOzet.Text = "Ürünler yükleniyor…";
            //
            // btnYeni
            //
            this.btnYeni.Icon = "";
            this.btnYeni.Location = new System.Drawing.Point(24, 96);
            this.btnYeni.Name = "btnYeni";
            this.btnYeni.Size = new System.Drawing.Size(110, 36);
            this.btnYeni.TabIndex = 2;
            this.btnYeni.Text = "Yeni";
            this.btnYeni.Click += new System.EventHandler(this.btnYeni_Click);
            //
            // btnDuzenle
            //
            this.btnDuzenle.Icon = "";
            this.btnDuzenle.Kind = Onda.OndaButtonKind.Secondary;
            this.btnDuzenle.Location = new System.Drawing.Point(142, 96);
            this.btnDuzenle.Name = "btnDuzenle";
            this.btnDuzenle.Size = new System.Drawing.Size(120, 36);
            this.btnDuzenle.TabIndex = 3;
            this.btnDuzenle.Text = "Düzenle";
            this.btnDuzenle.Click += new System.EventHandler(this.btnDuzenle_Click);
            //
            // btnSil
            //
            this.btnSil.Icon = "";
            this.btnSil.Kind = Onda.OndaButtonKind.Secondary;
            this.btnSil.Location = new System.Drawing.Point(270, 96);
            this.btnSil.Name = "btnSil";
            this.btnSil.Size = new System.Drawing.Size(100, 36);
            this.btnSil.TabIndex = 4;
            this.btnSil.Text = "Sil";
            this.btnSil.Click += new System.EventHandler(this.btnSil_Click);
            //
            // btnIceAktar
            //
            this.btnIceAktar.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnIceAktar.Icon = "";
            this.btnIceAktar.Kind = Onda.OndaButtonKind.Outline;
            this.btnIceAktar.Location = new System.Drawing.Point(678, 96);
            this.btnIceAktar.Name = "btnIceAktar";
            this.btnIceAktar.Size = new System.Drawing.Size(160, 36);
            this.btnIceAktar.TabIndex = 5;
            this.btnIceAktar.Text = "İçe aktar (CSV/Excel)";
            this.btnIceAktar.Click += new System.EventHandler(this.btnIceAktar_Click);
            //
            // btnYenile
            //
            this.btnYenile.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnYenile.Icon = "";
            this.btnYenile.Kind = Onda.OndaButtonKind.Secondary;
            this.btnYenile.Location = new System.Drawing.Point(846, 96);
            this.btnYenile.Name = "btnYenile";
            this.btnYenile.Size = new System.Drawing.Size(114, 36);
            this.btnYenile.TabIndex = 6;
            this.btnYenile.Text = "Yenile";
            this.btnYenile.Click += new System.EventHandler(this.btnYenile_Click);
            //
            // grid
            //
            this.grid.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.grid.Columns.AddRange(new Onda.OndaGridColumn[] {
            colKod,
            colAd,
            colKategori,
            colBirimFiyat,
            colStok,
            colKritikStok,
            colSonGiris,
            colAktif});
            this.grid.DataSource = this.urunKaynak;
            this.grid.Location = new System.Drawing.Point(24, 148);
            this.grid.Name = "grid";
            this.grid.Size = new System.Drawing.Size(936, 566);
            this.grid.TabIndex = 7;
            //
            // UrunlerSayfasi
            //
            this.Controls.Add(this.grid);
            this.Controls.Add(this.btnYenile);
            this.Controls.Add(this.btnIceAktar);
            this.Controls.Add(this.btnSil);
            this.Controls.Add(this.btnDuzenle);
            this.Controls.Add(this.btnYeni);
            this.Controls.Add(this.lblOzet);
            this.Controls.Add(this.lblBaslik);
            this.Name = "UrunlerSayfasi";
            this.Size = new System.Drawing.Size(984, 738);
            ((System.ComponentModel.ISupportInitialize)(this.urunKaynak)).EndInit();
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.BindingSource urunKaynak;
        private Onda.OndaLabel lblBaslik;
        private Onda.OndaLabel lblOzet;
        private Onda.OndaButton btnYeni;
        private Onda.OndaButton btnDuzenle;
        private Onda.OndaButton btnSil;
        private Onda.OndaButton btnIceAktar;
        private Onda.OndaButton btnYenile;
        private Onda.OndaGrid grid;
    }
}
