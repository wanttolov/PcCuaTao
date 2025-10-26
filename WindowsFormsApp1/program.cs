using System;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;

namespace PCCuaTao
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Show minimal splash with progress
            using (var splash = new MiniSplashForm())
            {
                splash.Show();
                Application.DoEvents();
                for (int i = 0; i <= 100; i += 5)
                {
                    splash.SetProgress(i);
                    System.Threading.Thread.Sleep(12); // ~240ms total
                    Application.DoEvents();
                }
                System.Threading.Thread.Sleep(180); // Hold at 100% briefly
                splash.Close();
            }

            Application.Run(new Form1());
        }
    }
}
