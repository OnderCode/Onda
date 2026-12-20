#nullable disable
namespace Onda.Stok
{
    partial class AnaForm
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
            this.menu = new Onda.OndaSideMenu();
            this.pnlIcerik = new Onda.OndaPanel();
            this.SuspendLayout();
            //
            // menu
            //
            this.menu.Dock = System.Windows.Forms.DockStyle.Left;
            this.menu.Location = new System.Drawing.Point(0, 42);
            this.menu.Name = "menu";
            this.menu.Size = new System.Drawing.Size(256, 738);
            this.menu.Subtitle = "Depo yönetimi";
            this.menu.TabIndex = 1;
            this.menu.Title = "Onda Stok";
            this.menu.UserName = "Elif Yılmaz";
            this.menu.UserRole = "Depo sorumlusu";
            //
            // pnlIcerik
            //
            this.pnlIcerik.Dock = System.Windows.Forms.DockStyle.Fill;
            this.pnlIcerik.Location = new System.Drawing.Point(256, 42);
            this.pnlIcerik.Name = "pnlIcerik";
            this.pnlIcerik.Size = new System.Drawing.Size(984, 738);
            this.pnlIcerik.TabIndex = 0;
            //
            // AnaForm
            //
            this.ClientSize = new System.Drawing.Size(1240, 780);
            this.Controls.Add(this.pnlIcerik);
            this.Controls.Add(this.menu);
            this.MinimumSize = new System.Drawing.Size(1000, 640);
            this.Name = "AnaForm";
            this.Text = "Onda Stok";
            this.ResumeLayout(false);
        }

        #endregion

        private Onda.OndaSideMenu menu;
        private Onda.OndaPanel pnlIcerik;
    }
}
