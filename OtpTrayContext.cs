using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using OtpNet;

namespace OtpTrayApp
{
    public class OtpTrayContext : ApplicationContext
    {
        private NotifyIcon trayIcon;
        private OtpInputForm? currentForm;

        public OtpTrayContext()
        {
            // Создаем иконку для трея
            trayIcon = new NotifyIcon()
            {
                Icon = CreateIcon(),
                ContextMenuStrip = CreateContextMenu(),
                Visible = true,
                Text = "OTP Generator"
            };

            // Обработчик клика по иконке
            trayIcon.MouseClick += TrayIcon_Click;
        }

        private void TrayIcon_Click(object? sender, MouseEventArgs e)
        {
            // Показываем форму только по левому клику
            if (e.Button == MouseButtons.Left)
            {
                ShowInputDialog();
            }
        }

        private ContextMenuStrip CreateContextMenu()
        {
            var menu = new ContextMenuStrip();
            var generateItem = new ToolStripMenuItem("Генерировать OTP");
            var exitItem = new ToolStripMenuItem("Выход");

            generateItem.Click += (s, e) => ShowInputDialog();
            exitItem.Click += Exit_Click;

            menu.Items.Add(generateItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(exitItem);

            return menu;
        }

        private void ShowInputDialog()
        {
            if (currentForm != null && !currentForm.IsDisposed)
            {
                currentForm.Activate();
                return;
            }

            currentForm = new OtpInputForm();
            PositionFormNearTray(currentForm);
    
            var result = currentForm.ShowDialog();
            string keyString = currentForm.OtpKey; // Получаем ключ ДО того как форма закроется
    
            currentForm = null;
    
            if (result == DialogResult.OK)
            {
                try
                {
                    string code = GenerateOtp(keyString);
                    Clipboard.SetText(code);
                    trayIcon.ShowBalloonTip(2000, "OTP код скопирован", 
                        $"Код {code} скопирован в буфер обмена", 
                        ToolTipIcon.Info);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка генерации OTP: {ex.Message}", 
                        "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void PositionFormNearTray(Form form)
        {
            // Получаем позицию курсора (где находится иконка в трее)
            var cursorPosition = Cursor.Position;
            
            // Получаем размеры экрана
            var screen = Screen.FromPoint(cursorPosition);
            var workingArea = screen.WorkingArea;
            
            // Рассчитываем позицию формы
            int x = cursorPosition.X - form.Width / 2;
            int y = workingArea.Bottom - form.Height - 10;
            
            // Корректируем если форма выходит за границы экрана
            if (x + form.Width > workingArea.Right)
                x = workingArea.Right - form.Width;
            if (x < workingArea.Left)
                x = workingArea.Left;
                
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(x, y);
        }

        public static string GenerateOtp(string keyString, int waitIfTimeLess = 5)
        {
            if (string.IsNullOrEmpty(keyString))
                throw new Exception($"invalid input:[{keyString}]");

            var key = Base32Encoding.ToBytes(keyString.Trim());
            var otp = new Totp(key);
            string code = otp.ComputeTotp();
            int remainingSeconds = otp.RemainingSeconds();
            
            if (remainingSeconds <= waitIfTimeLess)
            {
                Thread.Sleep(remainingSeconds * 1000 + 1);
                code = otp.ComputeTotp();
            }
            
            return code;
        }

        private void Exit_Click(object? sender, EventArgs e)
        {
            trayIcon.Visible = false;
            Application.Exit();
        }

        private Icon CreateIcon()
        {
            try
            {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream("icon.ico"))
                {
                    if (stream != null)
                    {
                        return new Icon(stream);
                    }
                }
            }
            catch { }

            // Fallback - создаем простую иконку
            Bitmap bitmap = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bitmap))
            {
                g.Clear(Color.Black);
                g.FillEllipse(Brushes.White, 2, 2, 12, 12);
                g.DrawString("Z", new Font("Arial", 8, FontStyle.Bold), 
                    Brushes.Red, new PointF(3, 1));
            }
            return Icon.FromHandle(bitmap.GetHicon());
        }
    }
}
