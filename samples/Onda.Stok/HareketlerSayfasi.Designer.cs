#nullable disable
namespace Onda.Stok
{
    partial class HareketlerSayfasi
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
            Onda.OndaGridColumn colTarih = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colBelge = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colUrunKodu = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colUrunAdi = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colTur = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colMiktar = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colTutar = new Onda.OndaGridColumn();
            Onda.OndaGridColumn colCari = new Onda.OndaGridColumn();
            this.hareketKaynak = new System.Windows.Forms.BindingSource(this.components);
            this.lblBaslik = new Onda.OndaLabel();
            this.lblAlt = new Onda.OndaLabel();
            this.txtAra = new Onda.OndaTextBox();
            this.kartGiris = new Onda.OndaCard();
            this.lblGirisBaslik = new Onda.OndaLabel();
            this.lblGirisDeger = new Onda.OndaLabel();
            this.kartCikis = new Onda.OndaCard();
            this.lblCikisBaslik = new Onda.OndaLabel();
            this.lblCikisDeger = new Onda.OndaLabel();
            this.kartNet = new Onda.OndaCard();
            this.lblNetBaslik = new Onda.OndaLabel();
            this.lblNetDeger = new Onda.OndaLabel();
            this.kartAdet = new Onda.OndaCard();
            this.lblAdetBaslik = new Onda.OndaLabel();
            this.lblAdetDeger = new Onda.OndaLabel();
            this.grid = new Onda.OndaGrid();
            ((System.ComponentModel.ISupportInitialize)(this.hareketKaynak)).BeginInit();
            this.kartGiris.SuspendLayout();
            this.kartCikis.SuspendLayout();
            this.kartNet.SuspendLayout();
            this.kartAdet.SuspendLayout();
            this.SuspendLayout();
            //
            // colTarih
            //
            colTarih.Caption = "Tarih";
            colTarih.Field = "Tarih";
            colTarih.Format = "dd.MM.yyyy HH:mm";
            colTarih.Kind = Onda.OndaColumnKind.Date;
            colTarih.Width = 130;
            //
            // colBelge
            //
            colBelge.Caption = "Belge no";
            colBelge.Field = "Belge";
            colBelge.Width = 95;
            //
            // colUrunKodu
            //
            colUrunKodu.Caption = "Ürün kodu";
            colUrunKodu.Field = "UrunKodu";
            colUrunKodu.Width = 95;
            //
            // colUrunAdi
            //
            colUrunAdi.Caption = "Ürün";
            colUrunAdi.Field = "UrunAdi";
            colUrunAdi.Fill = true;
            colUrunAdi.Width = 150;
            //
            // colTur
            //
            colTur.Caption = "Tür";
            colTur.Field = "Tur";
            colTur.Kind = Onda.OndaColumnKind.Badge;
            colTur.Width = 85;
            //
            // colMiktar
            //
            colMiktar.Caption = "Miktar";
            colMiktar.Field = "Miktar";
            colMiktar.Format = "+#,0;-#,0;0";
            colMiktar.Kind = Onda.OndaColumnKind.Number;
            colMiktar.ShowTotal = true;
            colMiktar.Width = 80;
            //
            // colTutar
            //
            colTutar.Caption = "Tutar";
            colTutar.Field = "Tutar";
            colTutar.Kind = Onda.OndaColumnKind.Money;
            colTutar.ShowTotal = true;
            colTutar.Width = 120;
            //
            // colCari
            //
            colCari.Caption = "Cari";
            colCari.Field = "Cari";
            colCari.Width = 150;
            //
            // hareketKaynak
            //
            this.hareketKaynak.DataSource = typeof(Onda.Stok.Hareket);
            //
            // lblBaslik
            //
            this.lblBaslik.AutoSize = false;
            this.lblBaslik.Location = new System.Drawing.Point(24, 18);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Size = new System.Drawing.Size(400, 40);
            this.lblBaslik.Style = Onda.OndaLabelStyle.Header;
            this.lblBaslik.TabIndex = 0;
            this.lblBaslik.Text = "Stok hareketleri";
            //
            // lblAlt
            //
            this.lblAlt.AutoSize = false;
            this.lblAlt.Location = new System.Drawing.Point(26, 60);
            this.lblAlt.Name = "lblAlt";
            this.lblAlt.Size = new System.Drawing.Size(560, 22);
            this.lblAlt.Style = Onda.OndaLabelStyle.Muted;
            this.lblAlt.TabIndex = 1;
            this.lblAlt.Text = "Son 45 günün giriş ve çıkışları";
            //
            // txtAra
            //
            this.txtAra.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.txtAra.Icon = "";
            this.txtAra.Location = new System.Drawing.Point(680, 24);
            this.txtAra.Name = "txtAra";
            this.txtAra.Placeholder = "Belge, ürün ya da cari ara…";
            this.txtAra.ShowClearButton = true;
            this.txtAra.Size = new System.Drawing.Size(280, 36);
            this.txtAra.TabIndex = 2;
            //
            // kartGiris
            //
            this.kartGiris.Controls.Add(this.lblGirisDeger);
            this.kartGiris.Controls.Add(this.lblGirisBaslik);
            this.kartGiris.Location = new System.Drawing.Point(24, 100);
            this.kartGiris.Name = "kartGiris";
            this.kartGiris.Size = new System.Drawing.Size(222, 88);
            this.kartGiris.TabIndex = 3;
            //
            // lblGirisBaslik
            //
            this.lblGirisBaslik.AutoSize = false;
            this.lblGirisBaslik.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblGirisBaslik.Location = new System.Drawing.Point(16, 12);
            this.lblGirisBaslik.Name = "lblGirisBaslik";
            this.lblGirisBaslik.Size = new System.Drawing.Size(190, 20);
            this.lblGirisBaslik.Style = Onda.OndaLabelStyle.Muted;
            this.lblGirisBaslik.TabIndex = 0;
            this.lblGirisBaslik.Text = "Toplam giriş";
            //
            // lblGirisDeger
            //
            this.lblGirisDeger.AutoSize = false;
            this.lblGirisDeger.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblGirisDeger.Location = new System.Drawing.Point(16, 38);
            this.lblGirisDeger.Name = "lblGirisDeger";
            this.lblGirisDeger.Size = new System.Drawing.Size(190, 36);
            this.lblGirisDeger.Style = Onda.OndaLabelStyle.Header;
            this.lblGirisDeger.TabIndex = 1;
            this.lblGirisDeger.Text = "0";
            //
            // kartCikis
            //
            this.kartCikis.Controls.Add(this.lblCikisDeger);
            this.kartCikis.Controls.Add(this.lblCikisBaslik);
            this.kartCikis.Location = new System.Drawing.Point(262, 100);
            this.kartCikis.Name = "kartCikis";
            this.kartCikis.Size = new System.Drawing.Size(222, 88);
            this.kartCikis.TabIndex = 4;
            //
            // lblCikisBaslik
            //
            this.lblCikisBaslik.AutoSize = false;
            this.lblCikisBaslik.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblCikisBaslik.Location = new System.Drawing.Point(16, 12);
            this.lblCikisBaslik.Name = "lblCikisBaslik";
            this.lblCikisBaslik.Size = new System.Drawing.Size(190, 20);
            this.lblCikisBaslik.Style = Onda.OndaLabelStyle.Muted;
            this.lblCikisBaslik.TabIndex = 0;
            this.lblCikisBaslik.Text = "Toplam çıkış";
            //
            // lblCikisDeger
            //
            this.lblCikisDeger.AutoSize = false;
            this.lblCikisDeger.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblCikisDeger.Location = new System.Drawing.Point(16, 38);
            this.lblCikisDeger.Name = "lblCikisDeger";
            this.lblCikisDeger.Size = new System.Drawing.Size(190, 36);
            this.lblCikisDeger.Style = Onda.OndaLabelStyle.Header;
            this.lblCikisDeger.TabIndex = 1;
            this.lblCikisDeger.Text = "0";
            //
            // kartNet
            //
            this.kartNet.Controls.Add(this.lblNetDeger);
            this.kartNet.Controls.Add(this.lblNetBaslik);
            this.kartNet.Location = new System.Drawing.Point(500, 100);
            this.kartNet.Name = "kartNet";
            this.kartNet.Size = new System.Drawing.Size(222, 88);
            this.kartNet.TabIndex = 5;
            //
            // lblNetBaslik
            //
            this.lblNetBaslik.AutoSize = false;
            this.lblNetBaslik.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblNetBaslik.Location = new System.Drawing.Point(16, 12);
            this.lblNetBaslik.Name = "lblNetBaslik";
            this.lblNetBaslik.Size = new System.Drawing.Size(190, 20);
            this.lblNetBaslik.Style = Onda.OndaLabelStyle.Muted;
            this.lblNetBaslik.TabIndex = 0;
            this.lblNetBaslik.Text = "Net stok değişimi";
            //
            // lblNetDeger
            //
            this.lblNetDeger.AutoSize = false;
            this.lblNetDeger.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblNetDeger.Location = new System.Drawing.Point(16, 38);
            this.lblNetDeger.Name = "lblNetDeger";
            this.lblNetDeger.Size = new System.Drawing.Size(190, 36);
            this.lblNetDeger.Style = Onda.OndaLabelStyle.Header;
            this.lblNetDeger.TabIndex = 1;
            this.lblNetDeger.Text = "0";
            //
            // kartAdet
            //
            this.kartAdet.Controls.Add(this.lblAdetDeger);
            this.kartAdet.Controls.Add(this.lblAdetBaslik);
            this.kartAdet.Location = new System.Drawing.Point(738, 100);
            this.kartAdet.Name = "kartAdet";
            this.kartAdet.Size = new System.Drawing.Size(222, 88);
            this.kartAdet.TabIndex = 6;
            //
            // lblAdetBaslik
            //
            this.lblAdetBaslik.AutoSize = false;
            this.lblAdetBaslik.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblAdetBaslik.Location = new System.Drawing.Point(16, 12);
            this.lblAdetBaslik.Name = "lblAdetBaslik";
            this.lblAdetBaslik.Size = new System.Drawing.Size(190, 20);
            this.lblAdetBaslik.Style = Onda.OndaLabelStyle.Muted;
            this.lblAdetBaslik.TabIndex = 0;
            this.lblAdetBaslik.Text = "Hareket sayısı";
            //
            // lblAdetDeger
            //
            this.lblAdetDeger.AutoSize = false;
            this.lblAdetDeger.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.lblAdetDeger.Location = new System.Drawing.Point(16, 38);
            this.lblAdetDeger.Name = "lblAdetDeger";
            this.lblAdetDeger.Size = new System.Drawing.Size(190, 36);
            this.lblAdetDeger.Style = Onda.OndaLabelStyle.Header;
            this.lblAdetDeger.TabIndex = 1;
            this.lblAdetDeger.Text = "0";
            //
            // grid
            //
            this.grid.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.grid.Columns.AddRange(new Onda.OndaGridColumn[] {
            colTarih,
            colBelge,
            colUrunKodu,
            colUrunAdi,
            colTur,
            colMiktar,
            colTutar,
            colCari});
            this.grid.DataSource = this.hareketKaynak;
            this.grid.Location = new System.Drawing.Point(24, 204);
            this.grid.Name = "grid";
            this.grid.Size = new System.Drawing.Size(936, 510);
            this.grid.TabIndex = 7;
            //
            // HareketlerSayfasi
            //
            this.Controls.Add(this.grid);
            this.Controls.Add(this.kartAdet);
            this.Controls.Add(this.kartNet);
            this.Controls.Add(this.kartCikis);
            this.Controls.Add(this.kartGiris);
            this.Controls.Add(this.txtAra);
            this.Controls.Add(this.lblAlt);
            this.Controls.Add(this.lblBaslik);
            this.Name = "HareketlerSayfasi";
            this.Size = new System.Drawing.Size(984, 738);
            ((System.ComponentModel.ISupportInitialize)(this.hareketKaynak)).EndInit();
            this.kartGiris.ResumeLayout(false);
            this.kartCikis.ResumeLayout(false);
            this.kartNet.ResumeLayout(false);
            this.kartAdet.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.BindingSource hareketKaynak;
        private Onda.OndaLabel lblBaslik;
        private Onda.OndaLabel lblAlt;
        private Onda.OndaTextBox txtAra;
        private Onda.OndaCard kartGiris;
        private Onda.OndaLabel lblGirisBaslik;
        private Onda.OndaLabel lblGirisDeger;
        private Onda.OndaCard kartCikis;
        private Onda.OndaLabel lblCikisBaslik;
        private Onda.OndaLabel lblCikisDeger;
        private Onda.OndaCard kartNet;
        private Onda.OndaLabel lblNetBaslik;
        private Onda.OndaLabel lblNetDeger;
        private Onda.OndaCard kartAdet;
        private Onda.OndaLabel lblAdetBaslik;
        private Onda.OndaLabel lblAdetDeger;
        private Onda.OndaGrid grid;
    }
}
