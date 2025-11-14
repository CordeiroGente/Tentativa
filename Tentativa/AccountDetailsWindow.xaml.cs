using System.Windows;

namespace Tentativa
{
    /// <summary>
    /// Lógica interna para AccountDetailsWindow.xaml
    /// </summary>
    public partial class AccountDetailsWindow : Window
    {
        // O construtor agora recebe os dados do usuário
        public AccountDetailsWindow(int userId, string fullName, string role)
        {
            InitializeComponent();

            // Preenche os campos da tela
            lblUserId.Text = userId.ToString();
            lblFullName.Text = fullName;
            lblRole.Text = role;
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}