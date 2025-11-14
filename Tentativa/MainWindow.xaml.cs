using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media; // Importar para usar Brushes

namespace Tentativa
{
    // DEFINIÇÃO DA CLASSE CHAMADO
    public class Chamado
    {
        public int ChamadoId { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime DataAbertura { get; set; }
        public string AutorNome { get; set; } = string.Empty;
    }

    public partial class MainWindow : Window
    {
        public int currentUserId { get; private set; }
        public string currentUserRole { get; private set; } = string.Empty;
        public string currentUserFullName { get; private set; } = string.Empty;

        // Corrigindo avisos de nulo (CS8600) inicializando com 'null!'
        private DashboardControl dashboardPage = null!;
        private UserManagementControl userManagementPage = null!;

        // ATUALIZAÇÃO: Define as cores para os botões "camuflados"
        private Brush activeBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#3E3E3E"));
        private Brush inactiveBrush = Brushes.Transparent;


        public MainWindow(int userId, string userFullName, string userRole)
        {
            InitializeComponent();

            this.currentUserId = userId;
            this.currentUserFullName = userFullName;
            this.currentUserRole = userRole;

            lblWelcome.Text = $"Bem-vindo, {userFullName}!";
            lblUserRole.Text = userRole;
            btnAccount.Content = userFullName;

            dashboardPage = new DashboardControl(this);
            userManagementPage = new UserManagementControl(this);

            MainContentFrame.Content = dashboardPage;

            // ATUALIZAÇÃO: Define o estado inicial dos botões
            btnDashboard.Background = activeBrush;
            btnManageUsers.Background = inactiveBrush;

            if (userRole != "Admin")
            {
                btnManageUsers.Visibility = Visibility.Collapsed;
            }
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e)
        {
            MainContentFrame.Content = dashboardPage;
            // ATUALIZAÇÃO: Lógica para "camuflar" botões
            btnDashboard.Background = activeBrush;
            btnManageUsers.Background = inactiveBrush;
        }

        private void BtnManageUsers_Click(object sender, RoutedEventArgs e)
        {
            MainContentFrame.Content = userManagementPage;
            // ATUALIZAÇÃO: Lógica para "camuflar" botões
            btnDashboard.Background = inactiveBrush;
            btnManageUsers.Background = activeBrush;
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }

        private void BtnAccount_Click(object sender, RoutedEventArgs e)
        {
            AccountDetailsWindow detailsWindow = new AccountDetailsWindow(
                this.currentUserId,
                this.currentUserFullName,
                this.currentUserRole
            );
            detailsWindow.Owner = this;
            detailsWindow.ShowDialog();
        }

        // --- Lógica da Barra de Título Customizada ---
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }
        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }
        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            if (WindowState == WindowState.Maximized)
                WindowState = WindowState.Normal;
            else
                WindowState = WindowState.Maximized;
        }
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }
    }
}