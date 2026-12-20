namespace OndaNamespace;

partial class OndaForm1
{
    private System.ComponentModel.IContainer components = null;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null)) components.Dispose();
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private void InitializeComponent()
    {
        this.card = new Onda.OndaCard();
        this.formLayout = new Onda.OndaFormLayout();
        this.btnKaydet = new Onda.OndaButton();
        this.btnVazgec = new Onda.OndaButton();
        this.card.SuspendLayout();
        this.SuspendLayout();
        //
        // card
        //
        this.card.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
        this.card.Controls.Add(this.formLayout);
        this.card.Location = new System.Drawing.Point(16, 58);
        this.card.Name = "card";
        this.card.Size = new System.Drawing.Size(568, 408);
        this.card.TabIndex = 0;
        this.card.Title = "Kayıt";
        //
        // formLayout
        //
        this.formLayout.Dock = System.Windows.Forms.DockStyle.Fill;
        this.formLayout.Name = "formLayout";
        this.formLayout.TabIndex = 0;
        //
        // btnKaydet
        //
        this.btnKaydet.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.btnKaydet.Icon = "";
        this.btnKaydet.Location = new System.Drawing.Point(444, 482);
        this.btnKaydet.Name = "btnKaydet";
        this.btnKaydet.Size = new System.Drawing.Size(140, 40);
        this.btnKaydet.TabIndex = 2;
        this.btnKaydet.Text = "Kaydet";
        this.btnKaydet.Click += new System.EventHandler(this.btnKaydet_Click);
        //
        // btnVazgec
        //
        this.btnVazgec.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Right)));
        this.btnVazgec.DialogResult = System.Windows.Forms.DialogResult.Cancel;
        this.btnVazgec.Kind = Onda.OndaButtonKind.Secondary;
        this.btnVazgec.Location = new System.Drawing.Point(294, 482);
        this.btnVazgec.Name = "btnVazgec";
        this.btnVazgec.Size = new System.Drawing.Size(140, 40);
        this.btnVazgec.TabIndex = 1;
        this.btnVazgec.Text = "Vazgeç";
        //
        // OndaForm1
        //
        this.AcceptButton = this.btnKaydet;
        this.CancelButton = this.btnVazgec;
        this.ClientSize = new System.Drawing.Size(600, 538);
        this.Controls.Add(this.btnVazgec);
        this.Controls.Add(this.btnKaydet);
        this.Controls.Add(this.card);
        this.Name = "OndaForm1";
        this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
        this.Text = "Kayıt";
        this.card.ResumeLayout(false);
        this.ResumeLayout(false);
    }

    #endregion

    private Onda.OndaCard card;
    private Onda.OndaFormLayout formLayout;
    private Onda.OndaButton btnKaydet;
    private Onda.OndaButton btnVazgec;
}
