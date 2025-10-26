using System;
using System.Drawing;
using System.Windows.Forms;

namespace PCCuaTao
{
 internal class MiniSplashForm : Form
 {
 private ProgressBar progressBar;
 private Label loadingLabel;
 public MiniSplashForm()
 {
 this.FormBorderStyle = FormBorderStyle.None;
 this.StartPosition = FormStartPosition.CenterScreen;
 this.ClientSize = new Size(120,44);
 this.BackColor = Color.FromArgb(30,30,30);
 this.TopMost = true;
 this.ShowInTaskbar = false;
 this.DoubleBuffered = true;

 loadingLabel = new Label
 {
 Text = "Loading",
 Dock = DockStyle.Top,
 Height =18,
 TextAlign = ContentAlignment.MiddleCenter,
 Font = new Font("Segoe UI",10F, FontStyle.Regular, GraphicsUnit.Pixel),
 ForeColor = Color.White,
 BackColor = Color.Transparent
 };
 this.Controls.Add(loadingLabel);

 progressBar = new ProgressBar
 {
 Style = ProgressBarStyle.Continuous,
 Dock = DockStyle.Bottom,
 Height =18,
 Minimum =0,
 Maximum =100,
 Value =0
 };
 this.Controls.Add(progressBar);
 }

 public void SetProgress(int percent)
 {
 if (percent <0) percent =0;
 if (percent >100) percent =100;
 if (this.InvokeRequired)
 {
 this.Invoke(new Action(() => SetProgress(percent)));
 return;
 }
 progressBar.Value = percent;
 progressBar.Refresh();
 }
 }
}
