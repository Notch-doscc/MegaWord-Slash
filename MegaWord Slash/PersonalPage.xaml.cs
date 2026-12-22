using MegaWord_Slash.Server;
using MegaWord_Slash_Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;



namespace MegaWord_Slash
{
    public partial class PersonalPage : Window, INotifyPropertyChanged
    {
      

        public PersonalPage()
        {

            InitializeComponent();
            DataContext = this;
      


        }
        private readonly MegaWordService _webService = new MegaWordService();
        private User _currentUser;

        public User CurrentUser
        {
            get => _currentUser;
            set
            {
                _currentUser = value;
                OnPropertyChanged(nameof(CurrentUser));
            }
        }


        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            try
            {
                // 1. 从 Userconfig.json 文件读取 UserID
                string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string appFolder = Path.Combine(appDataPath, "MegaWordSlash");
                string jsonPath = Path.Combine(appFolder, "userconfig.json");

                if (!File.Exists(jsonPath))
                {
                    MessageBox.Show("出错");
                    return;
                }

                string jsonContent = File.ReadAllText(jsonPath);

                // 最简单的方法：使用配置类反序列化
                var config = JsonSerializer.Deserialize<UserConfig>(jsonContent);

                if (config == null)
                {
                    MessageBox.Show("出错");
                    return;
                }

                int userId = config.UserID;

                Console.WriteLine($"UserID: {userId}");

                // 2. 调用 Web 方法获取用户名
                var result = await _webService.GetUserById(userId);

                if (result.Success && result.User != null)
                {
                    // 更新界面显示用户名
                    UserNameText.Text = result.User.Username;
                    UserNameValue.Text = result.User.Username;
                    CurrentUser = result.User;
                }
                else
                {
                    MessageBox.Show($"获取用户信息失败: {result.Message}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"加载数据时出错: {ex.Message}");
            }
        }

        // 添加这个简单的配置类
        public class UserConfig
        {
            public int UserID { get; set; }
            public string PasswordHash { get; set; }
            public bool RememberMe { get; set; }
        }
        private async void EditUserNameButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new InputDialog("编辑用户名", "用户名：", CurrentUser.Username);
            if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.Result))
            {
                string newUsername = dialog.Result.Trim();

                // 验证新用户名是否与当前相同
                if (newUsername == CurrentUser.Username)
                {
                    ShowMessage("新用户名与当前用户名相同！");
                    return;
                }

                // 弹出密码验证对话框
                var passwordDialog = new PasswordVerificationDialog();

                if (passwordDialog.ShowDialog() == true)  // 只需要调用一次 ShowDialog()
                {
                    try
                    {
                        // 1. 从配置文件获取UserID
                        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                        string appFolder = Path.Combine(appDataPath, "MegaWordSlash");
                        string jsonPath = Path.Combine(appFolder, "Userconfig.json");

                        if (!File.Exists(jsonPath))
                        {
                            MessageBox.Show("配置文件不存在");
                            return;
                        }

                        string jsonContent = File.ReadAllText(jsonPath);
                        var config = JsonSerializer.Deserialize<UserConfig>(jsonContent);

                        if (config == null)
                        {
                            MessageBox.Show("配置文件解析失败");
                            return;
                        }

                        int userId = config.UserID;

                        // 2. 验证密码哈希
                        var userResult = await _webService.GetUserById(userId);

                        if (!userResult.Success || userResult.User == null)
                        {
                            MessageBox.Show("获取用户信息失败");
                            return;
                        }

                        // 验证密码哈希
                        string inputHash = ComputeHash(passwordDialog.OldPassword);
                        if (inputHash != config.PasswordHash)
                        {
                            MessageBox.Show("密码验证失败，用户名修改取消");
                            Console.WriteLine($"{inputHash} ##################{config.PasswordHash}");
                            return;
                        }

                        // 3. 调用Web方法更新用户名
                        var result = await _webService.ChangeUsername(userId, newUsername);

                        if (result.Success)
                        {
                            // 更新本地数据
                            CurrentUser.Username = newUsername;
                            SaveUserData();

                            // 更新界面显示
                            UserNameText.Text = newUsername;
                            UserNameValue.Text = newUsername;

                            ShowMessage("用户名修改成功！");
                        }
                        else
                        {
                            MessageBox.Show($"用户名修改失败: {result.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"修改用户名时出错: {ex.Message}");
                    }
                }
            }
        }

        private async void ChangePasswordButton_Click(object sender, RoutedEventArgs e)
        {
            var passwordDialog = new ChangePasswordDialog();
            if (passwordDialog.ShowDialog() == true)
            {
                try
                {
                    // 1. 从配置文件获取UserID
                    string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    string appFolder = Path.Combine(appDataPath, "MegaWordSlash");
                    string jsonPath = Path.Combine(appFolder, "userconfig.json");

                    if (!File.Exists(jsonPath))
                    {
                        MessageBox.Show("配置文件不存在");
                        return;
                    }

                    string jsonContent = File.ReadAllText(jsonPath);
                    var config = JsonSerializer.Deserialize<UserConfig>(jsonContent);

                    if (config == null)
                    {
                        MessageBox.Show("配置文件解析失败");
                        return;
                    }

                    int userId = config.UserID;

                    // 2. 验证旧密码是否正确
                    // 计算输入旧密码的哈希
                    string inputOldHash = ComputeHash(passwordDialog.OldPassword);
                    var result1 = await _webService.GetUserById(userId);

                    if (result1.Success && result1.User != null)
                    {
                        // 更新界面显示用户名
                      
                        if (inputOldHash != result1.User.PasswordHash)
                        {
                            MessageBox.Show("当前密码不正确！", "错误");
                            return;
                        }
                    }
                   
                    

                    // 3. 验证新密码是否符合要求
                    if (string.IsNullOrWhiteSpace(passwordDialog.NewPassword))
                    {
                        MessageBox.Show("新密码不能为空！", "错误");
                        return;
                    }

                    if (passwordDialog.NewPassword.Length < 6)
                    {
                        MessageBox.Show("密码长度至少6位！", "错误");
                        return;
                    }

                    if (passwordDialog.NewPassword != passwordDialog.ConfirmPassword)
                    {
                        MessageBox.Show("两次输入的新密码不一致！", "错误");
                        return;
                    }

                    // 可选：验证新密码是否与旧密码相同
                    if (passwordDialog.OldPassword == passwordDialog.NewPassword)
                    {
                        MessageBox.Show("新密码不能与旧密码相同！", "错误");
                        return;
                    }

                    // 4. 调用Web方法更新密码
                    // 计算新密码的哈希
                    string newPasswordHash = ComputeHash(passwordDialog.NewPassword);

                    // 这里需要调用Web API更新密码
                    // 假设有 ChangePasswordAsync 方法
                    var result = await _webService.ChangePassword(userId, passwordDialog.NewPassword);
                    // 暂时模拟成功
                    //var result = new OperationResult { Success = true, Message = "密码修改成功" };

                    if (result.Success)
                    {
                        try
                        {
                            // 5. 更新配置文件中的密码哈希
                            config.PasswordHash = newPasswordHash;

                            // 保持原有格式序列化
                           

                            //如果需要精确控制格式，可以手动构建JSON
                            
                            string updatedJson = $@"{{
                      ""UserID"": {config.UserID},
                      ""PasswordHash"": ""{config.PasswordHash}"",
                      ""RememberMe"": {config.RememberMe.ToString().ToLower()}
                    }}";
                            

                            File.WriteAllText(jsonPath, updatedJson, Encoding.UTF8);
                            Console.WriteLine("配置文件已更新：" + updatedJson);

                            // 6. 更新内存中的CurrentUser（如果存在）
                            if (CurrentUser != null)
                            {
                                CurrentUser.PasswordHash = newPasswordHash;
                            }

                            MessageBox.Show("密码修改成功！", "成功");
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"保存配置文件时出错: {ex.Message}", "错误");
                        }
                    }
                    else
                    {
                        MessageBox.Show($"密码修改失败: {result.Message}", "错误");
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"修改密码时出错: {ex.Message}", "错误");
                }
            }
        }

        

       

       


        public string ComputeHash(string password)
        {
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                foreach (byte b in bytes)
                {
                    builder.Append(b.ToString("x2"));
                }
                return builder.ToString();
            }
        }


        private string LoadPasswordHash()
        {
            try
            {
                string appDataPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MegaWord_Slash");

                string passwordFile = Path.Combine(appDataPath, "password.hash");
                if (File.Exists(passwordFile))
                {
                    return File.ReadAllText(passwordFile, Encoding.UTF8);
                }
            }
            catch
            {
                // 忽略错误，返回空字符串
            }
            return string.Empty;
        }

        private void SavePasswordHash(string passwordHash)
        {
            try
            {
                string appDataPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MegaWordSlash");

                if (!Directory.Exists(appDataPath))
                    Directory.CreateDirectory(appDataPath);

                string passwordFile = Path.Combine(appDataPath, "password.hash");
                File.WriteAllText(passwordFile, passwordHash, Encoding.UTF8);
            }
            catch (System.Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"保存密码哈希失败：{ex.Message}");
            }
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("确定要退出登录吗？", "确认退出",
                MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    // 1. 获取应用程序数据路径
                    string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                    string appFolder = Path.Combine(appDataPath, "MegaWordSlash");
                    string jsonPath = Path.Combine(appFolder, "userconfig.json");

                    // 2. 检查文件是否存在
                    if (File.Exists(jsonPath))
                    {
                        // 3. 删除文件
                        File.Delete(jsonPath);
                        MessageBox.Show("退出成功", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("失败", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"出错: {ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                // 退出登录逻辑
                Application.Current.MainWindow?.Show();

                this.DialogResult = true;
                this.Close();
            }
        }

        private void SaveUserData()
        {
            // 这里实现保存到数据库或配置文件的逻辑
            try
            {
                string appDataPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MegaWordSlash");

                if (!Directory.Exists(appDataPath))
                    Directory.CreateDirectory(appDataPath);

                string userDataFile = Path.Combine(appDataPath, "usersdata.json");
                string jsonData = System.Text.Json.JsonSerializer.Serialize(CurrentUser, new System.Text.Json.JsonSerializerOptions
                {
                    WriteIndented = true
                });

                File.WriteAllText(userDataFile, jsonData, Encoding.UTF8);
            }
            catch (System.Exception ex)
            {
                MessageBox.Show($"保存用户数据时出错：{ex.Message}", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowMessage(string message, string title = "提示")
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    // 修改密码对话框
    public class PasswordVerificationDialog : Window
    {
        public string OldPassword { get; private set; } = "";

        public PasswordVerificationDialog()
        {
            InitializeDialog();
        }

        private void InitializeDialog()
        {
            this.Title = "验证密码";
            this.Width = 300;
            this.Height = 200;  // 增加高度以容纳按钮
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.ResizeMode = ResizeMode.NoResize;

            var grid = new Grid();
            grid.Margin = new Thickness(20);

            // 定义4行：提示文本、密码框、空白间隔、按钮
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });  // 提示文本
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });  // 密码框
            grid.RowDefinitions.Add(new RowDefinition() { Height = new GridLength(1, GridUnitType.Star) });  // 空白间隔
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });  // 按钮

            // 提示文本
            var promptText = new TextBlock()
            {
                Text = "请输入密码验证：",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(promptText, 0);
            grid.Children.Add(promptText);

            // 密码输入框
            var passwordBox = new PasswordBox()
            {
                FontSize = 14,
                Height = 30,
                Margin = new Thickness(0, 0, 0, 20)
            };
            passwordBox.PasswordChanged += (s, e) => OldPassword = passwordBox.Password;
            Grid.SetRow(passwordBox, 1);
            grid.Children.Add(passwordBox);

            // 按钮区域
            var buttonPanel = new StackPanel()
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 20, 0, 0)
            };
            Grid.SetRow(buttonPanel, 3);

            var okButton = new Button()
            {
                Content = "确定",
                Width = 80,
                Height = 30,
                IsDefault = true
            };
            okButton.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(OldPassword))
                {
                    MessageBox.Show("请输入密码！", "提示", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                this.DialogResult = true;
            };

            var cancelButton = new Button()
            {
                Content = "取消",
                Width = 80,
                Height = 30,
                Margin = new Thickness(10, 0, 0, 0),
                IsCancel = true
            };
            cancelButton.Click += (s, e) =>
            {
                this.DialogResult = false;
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);
            grid.Children.Add(buttonPanel);

            this.Content = grid;

            // 设置焦点
            passwordBox.Focus();
        }
    }
    public class ChangePasswordDialog : Window
    {
        public string OldPassword { get; private set; } = "";
        public string NewPassword { get; private set; } = "";
        public string ConfirmPassword { get; private set; } = "";

        public ChangePasswordDialog()
        {
            InitializeDialog();
        }

        private void InitializeDialog()
        {
            this.Title = "修改密码";
            this.Width = 400;
            this.Height = 400;
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.ResizeMode = ResizeMode.NoResize;
            var grid = new System.Windows.Controls.Grid();
            grid.Margin = new Thickness(20);
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = System.Windows.GridLength.Auto });
            grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition() { Height = new System.Windows.GridLength(1, System.Windows.GridUnitType.Star) });

            // 旧密码
            var oldPasswordLabel = new System.Windows.Controls.TextBlock()
            {
                Text = "旧密码：",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 5)
            };
            System.Windows.Controls.Grid.SetRow(oldPasswordLabel, 0);
            grid.Children.Add(oldPasswordLabel);

            var oldPasswordBox = new System.Windows.Controls.PasswordBox()
            {
                FontSize = 14,
                Height = 30,
                Margin = new Thickness(0, 0, 0, 15)
            };
            System.Windows.Controls.Grid.SetRow(oldPasswordBox, 1);
            grid.Children.Add(oldPasswordBox);

            // 新密码
            var newPasswordLabel = new System.Windows.Controls.TextBlock()
            {
                Text = "新密码：",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 5)
            };
            System.Windows.Controls.Grid.SetRow(newPasswordLabel, 2);
            grid.Children.Add(newPasswordLabel);

            var newPasswordBox = new System.Windows.Controls.PasswordBox()
            {
                FontSize = 14,
                Height = 30,
                Margin = new Thickness(0, 0, 0, 15)
            };
            System.Windows.Controls.Grid.SetRow(newPasswordBox, 3);
            grid.Children.Add(newPasswordBox);

            // 确认密码
            var confirmPasswordLabel = new System.Windows.Controls.TextBlock()
            {
                Text = "确认密码：",
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 5)
            };
            System.Windows.Controls.Grid.SetRow(confirmPasswordLabel, 4);
            grid.Children.Add(confirmPasswordLabel);

            var confirmPasswordBox = new System.Windows.Controls.PasswordBox()
            {
                FontSize = 14,
                Height = 30,
                Margin = new Thickness(0, 0, 0, 20)
            };
            System.Windows.Controls.Grid.SetRow(confirmPasswordBox, 5);
            grid.Children.Add(confirmPasswordBox);

            // 在 oldPasswordBox 定义后添加：
            oldPasswordBox.PasswordChanged += (s, e) => OldPassword = oldPasswordBox.Password;

            // 在 newPasswordBox 定义后添加：
            newPasswordBox.PasswordChanged += (s, e) => NewPassword = newPasswordBox.Password;

            // 在 confirmPasswordBox 定义后添加：
            confirmPasswordBox.PasswordChanged += (s, e) => ConfirmPassword = confirmPasswordBox.Password;

            // 按钮区域
            var buttonPanel = new System.Windows.Controls.StackPanel()
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                Margin = new Thickness(0, 20, 0, 0)
            };
            System.Windows.Controls.Grid.SetRow(buttonPanel, 6);
            var okButton = new System.Windows.Controls.Button()
            {
                Content = "确定",
                Width = 80,
                Height = 30,
                IsDefault = true
            };
            okButton.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(OldPassword))
                {
                    MessageBox.Show("请输入当前密码！", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(NewPassword))
                {
                    MessageBox.Show("请输入新密码！", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (NewPassword.Length < 6)
                {
                    MessageBox.Show("新密码长度至少6位！", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (NewPassword != ConfirmPassword)
                {
                    MessageBox.Show("两次输入的新密码不一致！", "提示",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                this.DialogResult = true;
                this.Close();
            };

            var cancelButton = new System.Windows.Controls.Button()
            {
                Content = "取消",
                Width = 80,
                Height = 30,
                Margin = new Thickness(10, 0, 0, 0),
                IsCancel = true
            };
            cancelButton.Click += (s, e) =>
            {
                this.DialogResult = false;
                this.Close();
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);
            grid.Children.Add(buttonPanel);

            this.Content = grid;

            // 设置焦点
            oldPasswordBox.Focus();
        }
    }
    public class InputDialog : Window
    {
        public string Result { get; private set; }

        public InputDialog(string title, string prompt, string defaultValue = "")
        {
            InitializeDialog(title, prompt, defaultValue);
        }

        private void InitializeDialog(string title, string prompt, string defaultValue)
        {
            this.Title = title;
            this.Width = 400;
            this.Height = 200;
            this.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            this.ResizeMode = ResizeMode.NoResize;

            var grid = new Grid();
            grid.Margin = new Thickness(20);
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });

            // 提示文本
            var promptText = new TextBlock()
            {
                Text = prompt,
                FontSize = 14,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid.SetRow(promptText, 0);
            grid.Children.Add(promptText);

            // 输入框
            var textBox = new TextBox()
            {
                Text = defaultValue,
                FontSize = 14,
                Height = 30,
                Margin = new Thickness(0, 0, 0, 20)
            };
            Grid.SetRow(textBox, 1);
            grid.Children.Add(textBox);

            // 按钮区域
            var buttonPanel = new StackPanel()
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetRow(buttonPanel, 2);

            var okButton = new Button()
            {
                Content = "确定",
                Width = 80,
                Height = 30,
                IsDefault = true
            };
            okButton.Click += (s, e) =>
            {
                Result = textBox.Text;
                this.DialogResult = true;
            };

            var cancelButton = new Button()
            {
                Content = "取消",
                Width = 80,
                Height = 30,
                Margin = new Thickness(10, 0, 0, 0),
                IsCancel = true
            };
            cancelButton.Click += (s, e) =>
            {
                this.DialogResult = false;
            };

            buttonPanel.Children.Add(okButton);
            buttonPanel.Children.Add(cancelButton);
            grid.Children.Add(buttonPanel);

            this.Content = grid;

            // 设置焦点并全选文本
            textBox.Focus();
            textBox.SelectAll();
        }
    }

}