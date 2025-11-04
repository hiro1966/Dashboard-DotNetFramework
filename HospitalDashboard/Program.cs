using System;
using System.Windows.Forms;
using HospitalDashboard.Forms;

namespace HospitalDashboard
{
    /// <summary>
    /// アプリケーションエントリーポイント
    /// </summary>
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Application.Run(new MainDashboardForm());
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"アプリケーションエラーが発生しました。\n\n{ex.Message}\n\n{ex.StackTrace}",
                    "致命的エラー",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
    }
}
