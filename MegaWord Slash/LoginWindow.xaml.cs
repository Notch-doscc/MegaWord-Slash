using MegaWord_Slash.Server;
using MegaWord_Slash_Model;
using MegaWord_Slash_Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Services;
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
    /// LoginWindow.xaml 的交互逻辑
    /// </summary>
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            _userConfigService = new UserConfigService();
        }
        private readonly MegaWordService _webService = new MegaWordService();
        private readonly UserConfigService _userConfigService;

        private void btnRegister_Click(object sender, RoutedEventArgs e)
        {
            RegisterWindow registerWindow = new RegisterWindow();


            registerWindow.ShowDialog();
        }
    
    private async void btnLogin_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            btn.IsEnabled = false;

            // 从控件获取用户名和密码
            string username = txt.Text.Trim();
            string password = txtPassword.Password.Trim();

            try
            {
                LoginResult result = await _webService.Login(username, password);
                if (result.Success && result.User != null) {
                    MessageBox.Show(result.Success ? "登录成功" : result.Message);
                    int userId = result.User.UserID;
                    await _userConfigService.CreatNew(userId, password);
                    this.DialogResult = true;
                    this.Close();
                }
                else { MessageBox.Show($"登录失败: {result.Message}"); }
                    
            }
            catch (Exception ex)
            {
                MessageBox.Show($"登录失败: {ex.Message}");
            }
            finally
            {
                btn.IsEnabled = true;
            }
        }
    }
}
