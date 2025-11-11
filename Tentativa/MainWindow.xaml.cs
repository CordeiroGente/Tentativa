using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Tentativa
{
    public class Chamado
    {
        public int ChamadoId { get; set; }
        // --- CORREÇÃO AQUI ---
        // Inicializamos as strings para evitar o erro CS8618
        public string Titulo { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public DateTime DataAbertura { get; set; }
        public string AutorNome { get; set; } = string.Empty;
    }

    public partial class MainWindow : Window
    {
        public ObservableCollection<Chamado> ChamadosList { get; set; }
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";

        private int currentUserId;
        private string currentUserRole;
        private string currentUserFullName;

        public MainWindow(int userId, string userFullName, string userRole)
        {
            InitializeComponent();

            this.currentUserId = userId;
            this.currentUserFullName = userFullName;
            this.currentUserRole = userRole;

            lblWelcome.Text = $"Bem-vindo, {userFullName}!";

            if (userRole == "Admin")
            {
                btnManageUsers.Visibility = Visibility.Visible;
            }

            ChamadosList = new ObservableCollection<Chamado>();
            lvChamados.ItemsSource = ChamadosList;

            LoadChamados();
        }

        private async void LoadChamados()
        {
            ChamadosList.Clear();

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"
                        SELECT 
                            c.ChamadoId, c.Titulo, c.Status, c.DataAbertura, u.FullName AS AutorNome 
                        FROM Chamados c
                        JOIN Users u ON c.AutorId = u.UserId
                        WHERE 
                            c.AutorId = @CurrentUserId OR @CurrentUserRole = 'Admin' OR @CurrentUserRole = 'Tecnico'
                        ORDER BY c.DataAbertura DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@CurrentUserId", currentUserId);
                        cmd.Parameters.AddWithValue("@CurrentUserRole", currentUserRole);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                ChamadosList.Add(new Chamado
                                {
                                    ChamadoId = reader.GetInt32(0),
                                    Titulo = reader.GetString(1),
                                    Status = reader.GetString(2),
                                    DataAbertura = reader.GetDateTime(3),
                                    AutorNome = reader.GetString(4)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar os chamados do banco de dados.\n" + ex.Message, "Erro");
            }
        }


        private void BtnManageUsers_Click(object sender, RoutedEventArgs e)
        {
            UserManagementWindow userManagementWindow = new UserManagementWindow();
            userManagementWindow.ShowDialog();
        }

        private void BtnNovoChamado_Click(object sender, RoutedEventArgs e)
        {
            NewChamadoWindow newChamadoWindow = new NewChamadoWindow(currentUserId);
            newChamadoWindow.ShowDialog();
            LoadChamados();
        }

        private void LvChamados_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lvChamados.SelectedItem is Chamado selectedChamado)
            {
                ChamadoDetalhesWindow detalhesWindow = new ChamadoDetalhesWindow(selectedChamado.ChamadoId);
                detalhesWindow.ShowDialog();
                LoadChamados();
            }
        }
    }
}