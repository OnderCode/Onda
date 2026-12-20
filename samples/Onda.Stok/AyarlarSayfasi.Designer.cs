#nullable disable
namespace Onda.Stok
{
    partial class AyarlarSayfasi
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
            this.lblBaslik = new Onda.OndaLabel();
            this.lblAlt = new Onda.OndaLabel();
            this.kartGorunum = new Onda.OndaCard();
            this.lblTema = new Onda.OndaLabel();
            this.lblTemaAcik = new Onda.OndaLabel();
            this.segTema = new Onda.OndaSegmented();
            this.lblYon = new Onda.OndaLabel();
            this.lblYonAcik = new Onda.OndaLabel();
            this.swRtl = new Onda.OndaSwitch();
            this.lblDil = new Onda.OndaLabel();
            this.lblDilAcik = new Onda.OndaLabel();
            this.segDil = new Onda.OndaSegmented();
            this.kartDuzen = new Onda.OndaCard();
            this.lblDuzenAcik = new Onda.OndaLabel();
            this.btnSifirla = new Onda.OndaButton();
            this.kartGorunum.SuspendLayout();
            this.kartDuzen.SuspendLayout();
            this.SuspendLayout();
            //
            // lblBaslik
            //
            this.lblBaslik.AutoSize = false;
            this.lblBaslik.Location = new System.Drawing.Point(24, 18);
            this.lblBaslik.Name = "lblBaslik";
            this.lblBaslik.Size = new System.Drawing.Size(400, 40);
            this.lblBaslik.Style = Onda.OndaLabelStyle.Header;
            this.lblBaslik.TabIndex = 0;
            this.lblBaslik.Text = "Ayarlar";
            //
            // lblAlt
            //
            this.lblAlt.AutoSize = false;
            this.lblAlt.Location = new System.Drawing.Point(26, 60);
            this.lblAlt.Name = "lblAlt";
            this.lblAlt.Size = new System.Drawing.Size(600, 22);
            this.lblAlt.Style = Onda.OndaLabelStyle.Muted;
            this.lblAlt.TabIndex = 1;
            this.lblAlt.Text = "Görünüm tercihleri anında uygulanır ve bir sonraki açılışta hatırlanır.";
            //
            // kartGorunum
            //
            this.kartGorunum.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.kartGorunum.Controls.Add(this.lblTema);
            this.kartGorunum.Controls.Add(this.lblTemaAcik);
            this.kartGorunum.Controls.Add(this.segTema);
            this.kartGorunum.Controls.Add(this.lblYon);
            this.kartGorunum.Controls.Add(this.lblYonAcik);
            this.kartGorunum.Controls.Add(this.swRtl);
            this.kartGorunum.Controls.Add(this.lblDil);
            this.kartGorunum.Controls.Add(this.lblDilAcik);
            this.kartGorunum.Controls.Add(this.segDil);
            this.kartGorunum.Icon = "";
            this.kartGorunum.Location = new System.Drawing.Point(24, 100);
            this.kartGorunum.Name = "kartGorunum";
            this.kartGorunum.Size = new System.Drawing.Size(936, 280);
            this.kartGorunum.TabIndex = 2;
            this.kartGorunum.Title = "Görünüm ve dil";
            //
            // lblTema
            //
            this.lblTema.AutoSize = false;
            this.lblTema.Location = new System.Drawing.Point(24, 72);
            this.lblTema.Name = "lblTema";
            this.lblTema.Size = new System.Drawing.Size(300, 22);
            this.lblTema.Style = Onda.OndaLabelStyle.Strong;
            this.lblTema.TabIndex = 0;
            this.lblTema.Text = "Tema";
            //
            // lblTemaAcik
            //
            this.lblTemaAcik.AutoSize = false;
            this.lblTemaAcik.Location = new System.Drawing.Point(24, 96);
            this.lblTemaAcik.Name = "lblTemaAcik";
            this.lblTemaAcik.Size = new System.Drawing.Size(420, 20);
            this.lblTemaAcik.Style = Onda.OndaLabelStyle.Muted;
            this.lblTemaAcik.TabIndex = 1;
            this.lblTemaAcik.Text = "Açık ya da koyu; bütün ekranlar anında değişir.";
            //
            // segTema
            //
            this.segTema.Items = new string[] {
            "Açık",
            "Koyu"};
            this.segTema.Location = new System.Drawing.Point(560, 68);
            this.segTema.Name = "segTema";
            this.segTema.Size = new System.Drawing.Size(240, 40);
            this.segTema.TabIndex = 2;
            //
            // lblYon
            //
            this.lblYon.AutoSize = false;
            this.lblYon.Location = new System.Drawing.Point(24, 136);
            this.lblYon.Name = "lblYon";
            this.lblYon.Size = new System.Drawing.Size(300, 22);
            this.lblYon.Style = Onda.OndaLabelStyle.Strong;
            this.lblYon.TabIndex = 3;
            this.lblYon.Text = "Sağdan sola yerleşim";
            //
            // lblYonAcik
            //
            this.lblYonAcik.AutoSize = false;
            this.lblYonAcik.Location = new System.Drawing.Point(24, 160);
            this.lblYonAcik.Name = "lblYonAcik";
            this.lblYonAcik.Size = new System.Drawing.Size(480, 20);
            this.lblYonAcik.Style = Onda.OndaLabelStyle.Muted;
            this.lblYonAcik.TabIndex = 4;
            this.lblYonAcik.Text = "Arapça, İbranice, Farsça gibi diller için pencere yönünü çevirir (RTL).";
            //
            // swRtl
            //
            this.swRtl.Location = new System.Drawing.Point(560, 138);
            this.swRtl.Name = "swRtl";
            this.swRtl.Size = new System.Drawing.Size(240, 28);
            this.swRtl.TabIndex = 5;
            this.swRtl.Text = "Sağdan sola";
            //
            // lblDil
            //
            this.lblDil.AutoSize = false;
            this.lblDil.Location = new System.Drawing.Point(24, 200);
            this.lblDil.Name = "lblDil";
            this.lblDil.Size = new System.Drawing.Size(300, 22);
            this.lblDil.Style = Onda.OndaLabelStyle.Strong;
            this.lblDil.TabIndex = 6;
            this.lblDil.Text = "Bileşen dili";
            //
            // lblDilAcik
            //
            this.lblDilAcik.AutoSize = false;
            this.lblDilAcik.Location = new System.Drawing.Point(24, 224);
            this.lblDilAcik.Name = "lblDilAcik";
            this.lblDilAcik.Size = new System.Drawing.Size(480, 20);
            this.lblDilAcik.Style = Onda.OndaLabelStyle.Muted;
            this.lblDilAcik.TabIndex = 7;
            this.lblDilAcik.Text = "İletişim kutuları, tablo menüsü, içe aktarma penceresi (OndaStrings).";
            //
            // segDil
            //
            this.segDil.Items = new string[] {
            "Türkçe",
            "English"};
            this.segDil.Location = new System.Drawing.Point(560, 196);
            this.segDil.Name = "segDil";
            this.segDil.Size = new System.Drawing.Size(240, 40);
            this.segDil.TabIndex = 8;
            //
            // kartDuzen
            //
            this.kartDuzen.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.kartDuzen.Controls.Add(this.lblDuzenAcik);
            this.kartDuzen.Controls.Add(this.btnSifirla);
            this.kartDuzen.Icon = "";
            this.kartDuzen.Location = new System.Drawing.Point(24, 396);
            this.kartDuzen.Name = "kartDuzen";
            this.kartDuzen.Size = new System.Drawing.Size(936, 156);
            this.kartDuzen.TabIndex = 3;
            this.kartDuzen.Title = "Pencere ve tablo düzeni";
            //
            // lblDuzenAcik
            //
            this.lblDuzenAcik.AutoSize = false;
            this.lblDuzenAcik.Location = new System.Drawing.Point(24, 72);
            this.lblDuzenAcik.Name = "lblDuzenAcik";
            this.lblDuzenAcik.Size = new System.Drawing.Size(500, 52);
            this.lblDuzenAcik.Style = Onda.OndaLabelStyle.Muted;
            this.lblDuzenAcik.TabIndex = 0;
            this.lblDuzenAcik.Text = "Pencerenin konumu ve boyutu, tablolardaki kolon sırası ve genişlikleri OndaPersist ile saklanır.";
            //
            // btnSifirla
            //
            this.btnSifirla.Icon = "";
            this.btnSifirla.Kind = Onda.OndaButtonKind.Secondary;
            this.btnSifirla.Location = new System.Drawing.Point(560, 70);
            this.btnSifirla.Name = "btnSifirla";
            this.btnSifirla.Size = new System.Drawing.Size(240, 36);
            this.btnSifirla.TabIndex = 1;
            this.btnSifirla.Text = "Düzenleri sıfırla";
            this.btnSifirla.Click += new System.EventHandler(this.btnSifirla_Click);
            //
            // AyarlarSayfasi
            //
            this.Controls.Add(this.kartDuzen);
            this.Controls.Add(this.kartGorunum);
            this.Controls.Add(this.lblAlt);
            this.Controls.Add(this.lblBaslik);
            this.Name = "AyarlarSayfasi";
            this.Size = new System.Drawing.Size(984, 738);
            this.kartGorunum.ResumeLayout(false);
            this.kartDuzen.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private Onda.OndaLabel lblBaslik;
        private Onda.OndaLabel lblAlt;
        private Onda.OndaCard kartGorunum;
        private Onda.OndaLabel lblTema;
        private Onda.OndaLabel lblTemaAcik;
        private Onda.OndaSegmented segTema;
        private Onda.OndaLabel lblYon;
        private Onda.OndaLabel lblYonAcik;
        private Onda.OndaSwitch swRtl;
        private Onda.OndaLabel lblDil;
        private Onda.OndaLabel lblDilAcik;
        private Onda.OndaSegmented segDil;
        private Onda.OndaCard kartDuzen;
        private Onda.OndaLabel lblDuzenAcik;
        private Onda.OndaButton btnSifirla;
    }
}
