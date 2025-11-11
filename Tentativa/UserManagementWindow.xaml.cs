using System;
using System.Windows;
using Microsoft.Data.SqlClient; // SQL Client
using System.Threading.Tasks; // Para Async
using System.Windows.Controls; // Para ComboBoxItem

namespace Tentativa
{
    /// <summary>
    /// Lógica interna para UserManagementWindow.xaml
    /// </summary>
    public partial class UserManagementWindow : Window
    {
        // Vamos usar a mesma string de conexão
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";

        public UserManagementWindow()
        {
            InitializeComponent();
        }

        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            // 1. Coletar os dados da tela (usando .Trim() para limpar)
            string fullName = txtFullName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim(); // Plano B: Senha em texto puro

            // Pega o item selecionado no ComboBox
            ComboBoxItem selectedRoleItem = (ComboBoxItem)cmbRole.SelectedItem;
            string role = selectedRoleItem?.Content.ToString(); // ?. evita erro se nada for selecionado

            // 2. Validação (Verificar se algo está vazio)
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(role))
            {
                MessageBox.Show("Por favor, preencha todos os campos.", "Erro de Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3. Conectar ao banco e inserir
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // 3.1 PRIMEIRO: Verificar se o 'Username' já existe
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                    int userCount = 0;

                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", username);
                        userCount = (int)await checkCmd.ExecuteScalarAsync();
                    }

                    if (userCount > 0)
                    {
                        // Se o usuário já existe, mostramos um erro
                        MessageBox.Show("Este nome de usuário já está em uso. Por favor, escolha outro.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // 3.2 SEGUNDO: Se não existe, inserir o novo usuário
                    string insertQuery = "INSERT INTO Users (FullName, Username, Password, Role) VALUES (@FullName, @Username, @Password, @Role)";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        // Usar parâmetros SEMPRE para evitar SQL Injection
                        insertCmd.Parameters.AddWithValue("@FullName", fullName);
                        insertCmd.Parameters.AddWithValue("@Username", username);
                        insertCmd.Parameters.AddWithValue("@Password", password); // Salvando em texto puro (Plano B)
                        insertCmd.Parameters.AddWithValue("@Role", role);

                        await insertCmd.ExecuteNonQueryAsync(); // Executa o comando INSERT
                    }
                }

                MessageBox.Show("Usuário cadastrado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close(); // Fecha a janela de cadastro após o sucesso
            }
            catch (SqlException ex)
            {
                MessageBox.Show("Erro ao conectar ou inserir no banco de dados.\n\nErro: " + ex.Message, "Erro de Banco de Dados");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ocorreu um erro inesperado.\n\nErro: " + ex.Message, "Erro");
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            // Simplesmente fecha esta janela
            this.Close();
        }
    }
}