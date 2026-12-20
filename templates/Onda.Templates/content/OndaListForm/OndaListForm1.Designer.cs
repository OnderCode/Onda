namespace OndaNamespace;

partial class OndaListForm1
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
        this.lblBaslik = new Onda.OndaLabel();
        this.btnYeni = new Onda.OndaButton();
        this.btnYenile = new Onda.OndaButton();
        this.grid = new Onda.OndaGrid();
        this.SuspendLayout();
        //
        // lblBaslik
        //
        this.lblBaslik.AutoSize = false;
        this.lblBaslik.Location = new System.Drawing.Point(20, 54);
        this.lblBaslik.Name = "lblBaslik";
        this.lblBaslik.Size = new System.Drawing.Size(400, 40);
        this.lblBaslik.Style = Onda.OndaLabelStyle.Header;
        this.lblBaslik.TabIndex = 0;
        this.lblBaslik.Text = "Kayıtlar";
        //
        // btnYeni
        //
        this.btnYeni.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.btnYeni.Icon = "";
        this.btnYeni.Location = new System.Drawing.Point(744, 54);
        this.btnYeni.Name = "btnYeni";
        this.btnYeni.Size = new System.Drawing.Size(136, 40);
        this.btnYeni.TabIndex = 2;
        this.btnYeni.Text = "Yeni kayıt";
        //
        // btnYenile
        //
        this.btnYenile.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
        this.btnYenile.Icon = "";
        this.btnYenile.Kind = Onda.OndaButtonKind.Secondary;
        this.btnYenile.Location = new System.Drawing.Point(598, 54);
        this.btnYenile.Name = "btnYenile";
        this.btnYenile.Size = new System.Drawing.Size(136, 40);
        this.btnYenile.TabIndex = 1;
        this.btnYenile.Text = "Yenile";
        this.btnYenile.Click += new System.EventHandler(this.btnYenile_Click);
        //
        // grid
        //
        this.grid.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom) | System.Windows.Forms.AnchorStyles.Left) | System.Windows.Forms.AnchorStyles.Right)));
        this.grid.Location = new System.Drawing.Point(20, 106);
        this.grid.Name = "grid";
        this.grid.Size = new System.Drawing.Size(860, 476);
        this.grid.TabIndex = 3;
        //
        // OndaListForm1
        //
        this.ClientSize = new System.Drawing.Size(900, 602);
        this.Controls.Add(this.grid);
        this.Controls.Add(this.btnYenile);
        this.Controls.Add(this.btnYeni);
        this.Controls.Add(this.lblBaslik);
        this.Name = "OndaListForm1";
        this.Text = "Kayıtlar";
        this.ResumeLayout(false);
    }

    #endregion

    private Onda.OndaLabel lblBaslik;
    private Onda.OndaButton btnYeni;
    private Onda.OndaButton btnYenile;
    private Onda.OndaGrid grid;
}
