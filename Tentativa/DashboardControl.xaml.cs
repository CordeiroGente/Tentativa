using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Collections.ObjectModel;
using System.Windows.Input;
using System.Windows.Controls;

namespace Tentativa
{
    public partial class DashboardControl : UserControl
    {
        // Corrigindo aviso de nulo (CS8600)
        public ObservableCollection<Chamado> ChamadosList { get; set; } = new ObservableCollection<Chamado>();
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";

        // Corrigindo aviso de nulo (CS8601)
        private MainWindow parentWindow = null!;

        public DashboardControl(MainWindow parent)
        {
            InitializeComponent();
            this.parentWindow = parent;
            lvChamados.ItemsSource = ChamadosList;
        }

        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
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
                        cmd.Parameters.AddWithValue("@CurrentUserId", parentWindow.currentUserId);
                        cmd.Parameters.AddWithValue("@CurrentUserRole", parentWindow.currentUserRole);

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

        private void BtnNovoChamado_Click(object sender, RoutedEventArgs e)
        {
            NewChamadoWindow newChamadoWindow = new NewChamadoWindow(parentWindow.currentUserId);
            newChamadoWindow.Owner = parentWindow;
            newChamadoWindow.ShowDialog();

            LoadChamados();
        }

        private void LvChamados_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (lvChamados.SelectedItem is Chamado selectedChamado)
            {
                // ATUALIZAÇÃO: Passamos a permissão (Role) do usuário para a janela de detalhes
                ChamadoDetalhesWindow detalhesWindow = new ChamadoDetalhesWindow(
                    selectedChamado.ChamadoId,
                    parentWindow.currentUserRole // <-- Passando a permissão
                );

                detalhesWindow.Owner = parentWindow;
                detalhesWindow.ShowDialog();

                LoadChamados();
            }
        }
    }
}