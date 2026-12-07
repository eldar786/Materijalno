using System.Windows;
using Materijalno.Model.Services;

namespace Materijalno.UI
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e) => UserNameBox.Focus();

        private void SignIn_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UserNameBox.Text))
            {
                ErrorText.Text = "Unesite korisničko ime i šifru.";
                UserNameBox.Focus();
                return;
            }
            if (!UserSession.TrySignIn(UserNameBox.Text, PasswordInput.Password))
            {
                ErrorText.Text = "Korisničko ime ili šifra nisu ispravni.";
                PasswordInput.Clear();
                PasswordInput.Focus();
                return;
            }

            PasswordInput.Clear();
            DialogResult = true;
        }
    }
}
