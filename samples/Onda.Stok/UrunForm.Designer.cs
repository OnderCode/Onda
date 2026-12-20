#nullable disable
namespace Onda.Stok
{
    partial class UrunForm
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

        #region Windows Form Designer generated code

        /// <summary>Tasarımcı desteği için gerekli metot; bu metodun içeriğini kod düzenleyicisiyle değiştirmeyin.</summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.urunKaynak = new System.Windows.Forms.BindingSource(this.components);
            this.card = new Onda.OndaCard();
            this.formLayout = new Onda.OndaFormLayout();
            this.txtKod = new Onda.OndaTextBox();
            this.cmbKategori = new Onda.OndaComboBox();
            this.txtAd = new Onda.OndaTextBox();
            this.numFiyat = new Onda.OndaNumericUpDown();
            this.dtSonGiris = new Onda.OndaDatePicker();
            this.numStok = new Onda.OndaNumericUpDown();
            this.numKritik = new Onda.OndaNumericUpDown();
            this.swAktif = new Onda.OndaSwitch();
            this.btnKaydet = new Onda.OndaButton();
            this.btnVazgec = new Onda.OndaButton();
            ((System.ComponentModel.ISupportInitialize)(this.urunKaynak)).BeginInit();
            this.card.SuspendLayout();
            this.formLayout.SuspendLayout();
            this.SuspendLayout();
            //
            // urunKaynak
            //
            this.urunKaynak.DataSource = typeof(Onda.Stok.Urun);
            //
            // card
            //
            this.card.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
            this.card.Controls.Add(this.formLayout);
            this.card.Icon = "";
            this.card.Location = new System.Drawing.Point(16, 58);
            this.card.Name = "card";
            this.card.Size = new System.Drawing.Size(588, 480);
            this.card.TabIndex = 0;
            this.card.Title = "Ürün bilgileri";
            //
            // formLayout
            //
            this.formLayout.Columns = 2;
            this.formLayout.Controls.Add(this.txtKod);
            this.formLayout.Controls.Add(this.cmbKategori);
            this.formLayout.Controls.Add(this.txtAd);
            this.formLayout.Controls.Add(this.numFiyat);
            this.formLayout.Controls.Add(this.dtSonGiris);
            this.formLayout.Controls.Add(this.numStok);
            this.formLayout.Controls.Add(this.numKritik);
            this.formLayout.Controls.Add(this.swAktif);
            this.formLayout.Dock = System.Windows.Forms.DockStyle.Fill;
            this.formLayout.LabelPosition = Onda.OndaLabelPosition.Top;
            this.formLayout.Location = new System.Drawing.Point(16, 68);
            this.formLayout.MinColumnWidth = 200;
            this.formLayout.Name = "formLayout";
            this.formLayout.Size = new System.Drawing.Size(556, 396);
            this.formLayout.TabIndex = 0;
            //
            // txtKod
            //
            this.txtKod.DataBindings.Add(new System.Windows.Forms.Binding("Text", this.urunKaynak, "Kod", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutLabel(this.txtKod, "Stok kodu");
            this.formLayout.SetLayoutOrder(this.txtKod, 1);
            this.formLayout.SetLayoutRequired(this.txtKod, true);
            this.txtKod.Location = new System.Drawing.Point(0, 0);
            this.txtKod.Name = "txtKod";
            this.txtKod.Size = new System.Drawing.Size(260, 36);
            this.txtKod.TabIndex = 0;
            //
            // cmbKategori
            //
            this.cmbKategori.DataBindings.Add(new System.Windows.Forms.Binding("SelectedItem", this.urunKaynak, "Kategori", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutLabel(this.cmbKategori, "Kategori");
            this.formLayout.SetLayoutOrder(this.cmbKategori, 2);
            this.formLayout.SetLayoutRequired(this.cmbKategori, true);
            this.cmbKategori.Location = new System.Drawing.Point(0, 0);
            this.cmbKategori.Name = "cmbKategori";
            this.cmbKategori.Size = new System.Drawing.Size(260, 36);
            this.cmbKategori.TabIndex = 1;
            //
            // txtAd
            //
            this.txtAd.DataBindings.Add(new System.Windows.Forms.Binding("Text", this.urunKaynak, "Ad", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutHint(this.txtAd, "Fatura ve sevk irsaliyesinde görünen ad");
            this.formLayout.SetLayoutLabel(this.txtAd, "Ürün adı");
            this.formLayout.SetLayoutOrder(this.txtAd, 3);
            this.formLayout.SetLayoutRequired(this.txtAd, true);
            this.formLayout.SetLayoutSpan(this.txtAd, 2);
            this.txtAd.Location = new System.Drawing.Point(0, 0);
            this.txtAd.Name = "txtAd";
            this.txtAd.Size = new System.Drawing.Size(520, 36);
            this.txtAd.TabIndex = 2;
            //
            // numFiyat
            //
            this.numFiyat.DataBindings.Add(new System.Windows.Forms.Binding("Value", this.urunKaynak, "BirimFiyat", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.numFiyat.DecimalPlaces = 2;
            this.numFiyat.Increment = new decimal(new int[] { 5, 0, 0, 0 });
            this.formLayout.SetLayoutLabel(this.numFiyat, "Birim fiyat");
            this.formLayout.SetLayoutOrder(this.numFiyat, 4);
            this.numFiyat.Location = new System.Drawing.Point(0, 0);
            this.numFiyat.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.numFiyat.Name = "numFiyat";
            this.numFiyat.Size = new System.Drawing.Size(260, 36);
            this.numFiyat.Suffix = " ₺";
            this.numFiyat.TabIndex = 3;
            this.numFiyat.ThousandsSeparator = true;
            //
            // dtSonGiris
            //
            this.dtSonGiris.DataBindings.Add(new System.Windows.Forms.Binding("Value", this.urunKaynak, "SonGiris", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutLabel(this.dtSonGiris, "Son mal girişi");
            this.formLayout.SetLayoutOrder(this.dtSonGiris, 5);
            this.dtSonGiris.Location = new System.Drawing.Point(0, 0);
            this.dtSonGiris.Name = "dtSonGiris";
            this.dtSonGiris.Size = new System.Drawing.Size(260, 36);
            this.dtSonGiris.TabIndex = 4;
            //
            // numStok
            //
            this.numStok.DataBindings.Add(new System.Windows.Forms.Binding("Value", this.urunKaynak, "Stok", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutLabel(this.numStok, "Eldeki stok");
            this.formLayout.SetLayoutOrder(this.numStok, 6);
            this.numStok.Location = new System.Drawing.Point(0, 0);
            this.numStok.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.numStok.Name = "numStok";
            this.numStok.Size = new System.Drawing.Size(260, 36);
            this.numStok.Suffix = " adet";
            this.numStok.TabIndex = 5;
            //
            // numKritik
            //
            this.numKritik.DataBindings.Add(new System.Windows.Forms.Binding("Value", this.urunKaynak, "KritikStok", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutLabel(this.numKritik, "Kritik stok");
            this.formLayout.SetLayoutOrder(this.numKritik, 7);
            this.numKritik.Location = new System.Drawing.Point(0, 0);
            this.numKritik.Maximum = new decimal(new int[] { 1000000, 0, 0, 0 });
            this.numKritik.Name = "numKritik";
            this.numKritik.Size = new System.Drawing.Size(260, 36);
            this.numKritik.Suffix = " adet";
            this.numKritik.TabIndex = 6;
            //
            // swAktif
            //
            this.swAktif.DataBindings.Add(new System.Windows.Forms.Binding("Checked", this.urunKaynak, "Aktif", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
            this.formLayout.SetLayoutLabel(this.swAktif, "Durum");
            this.formLayout.SetLayoutOrder(this.swAktif, 8);
            this.swAktif.Location = new System.Drawing.Point(0, 0);
            this.swAktif.Name = "swAktif";
            this.swAktif.Size = new System.Drawing.Size(260, 28);
            this.swAktif.TabIndex = 7;
            this.swAktif.Text = "Satışta (aktif)";
            //
            // btnKaydet
            //
            this.btnKaydet.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnKaydet.Icon = "";
            this.btnKaydet.Location = new System.Drawing.Point(468, 556);
            this.btnKaydet.Name = "btnKaydet";
            this.btnKaydet.Size = new System.Drawing.Size(136, 36);
            this.btnKaydet.TabIndex = 2;
            this.btnKaydet.Text = "Kaydet";
            this.btnKaydet.Click += new System.EventHandler(this.btnKaydet_Click);
            //
            // btnVazgec
            //
            this.btnVazgec.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
            this.btnVazgec.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.btnVazgec.Kind = Onda.OndaButtonKind.Secondary;
            this.btnVazgec.Location = new System.Drawing.Point(322, 556);
            this.btnVazgec.Name = "btnVazgec";
            this.btnVazgec.Size = new System.Drawing.Size(136, 36);
            this.btnVazgec.TabIndex = 1;
            this.btnVazgec.Text = "Vazgeç";
            //
            // UrunForm
            //
            this.AcceptButton = this.btnKaydet;
            this.CancelButton = this.btnVazgec;
            this.ClientSize = new System.Drawing.Size(620, 612);
            this.Controls.Add(this.btnVazgec);
            this.Controls.Add(this.btnKaydet);
            this.Controls.Add(this.card);
            this.Name = "UrunForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Ürün";
            ((System.ComponentModel.ISupportInitialize)(this.urunKaynak)).EndInit();
            this.card.ResumeLayout(false);
            this.formLayout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.BindingSource urunKaynak;
        private Onda.OndaCard card;
        private Onda.OndaFormLayout formLayout;
        private Onda.OndaTextBox txtKod;
        private Onda.OndaComboBox cmbKategori;
        private Onda.OndaTextBox txtAd;
        private Onda.OndaNumericUpDown numFiyat;
        private Onda.OndaDatePicker dtSonGiris;
        private Onda.OndaNumericUpDown numStok;
        private Onda.OndaNumericUpDown numKritik;
        private Onda.OndaSwitch swAktif;
        private Onda.OndaButton btnKaydet;
        private Onda.OndaButton btnVazgec;
    }
}
