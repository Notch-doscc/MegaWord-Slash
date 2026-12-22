using MegaWord_Slash.Server;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MegaWord_Slash
{
    /// <summary>
    /// RegisterWindow.xaml 的交互逻辑
    /// </summary>
    public partial class RegisterWindow : Window
    {
        public RegisterWindow()
        {
            InitializeComponent();
        }
        private readonly MegaWordService _webService = new MegaWordService();

        // 注册窗口的后台代码（.xaml.cs）
        private void UserAgreement_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Process.Start(new ProcessStartInfo("http://lyqcloud.xyz/%E7%94%A8%E6%88%B7%E5%8D%8F%E8%AE%AE/%E7%94%A8%E6%88%B7%E5%8D%8F%E8%AE%AE.txt") { UseShellExecute = true });
        }

        private void PrivacyPolicy_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            Process.Start(new ProcessStartInfo("http://lyqcloud.xyz/%E7%94%A8%E6%88%B7%E5%8D%8F%E8%AE%AE/%E9%9A%90%E7%A7%81%E6%94%BF%E7%AD%96.txt") { UseShellExecute = true });
        }

        private async void btnRegister_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            btn.IsEnabled = false;

            // 从控件获取用户名和密码
            string username = txtUsername.Text.Trim();
            string password = txtPwd.Password.Trim();
            string confirmpwd = txtConfirmPwd.Password.Trim();

            // 检查确认密码
            if (password != confirmpwd)
            {
                MessageBox.Show("两次输入的密码不一致");
                btn.IsEnabled = true;
                return;
            }
            if (cbAgree.IsChecked  != true)
            {
                MessageBox.Show("请阅读并同意同意用户协议");
                btn.IsEnabled = true;
                return;
            }

            try
            {
                RegistrationResult result = await _webService.Register(username, password);
                MessageBox.Show(result.Success ? "注册成功" : result.Message);
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"注册失败: {ex.Message}");
            }
            finally
            {
                btn.IsEnabled = true;
            }
        }
    }
    }
