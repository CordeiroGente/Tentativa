using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace Tentativa
{
    public partial class LoginWindow : Window
    {
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";

        public LoginWindow()
        {
            InitializeComponent();
        }

        private async void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            lblStatus.Text = "Verificando... por favor, aguarde.";
            btnLogin.IsEnabled = false;

            // Usamos .Trim() para remover espaços acidentais
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Password.Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                lblStatus.Text = "Por favor, preencha o usuário e a senha.";
                btnLogin.IsEnabled = true;
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // Query do "Plano B": Compara senha em texto puro
                    // E pega o UserId, Role e FullName
                    string query = "SELECT UserId, Role, FullName FROM Users WHERE Username = @Username AND Password = @Password";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@Password", password); // Compara texto puro

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                // Login bem-sucedido!
                                int userId = reader.GetInt32(0);
                                string role = reader.GetString(1);
                                string fullName = reader.GetString(2);

                                lblStatus.Text = "Login bem-sucedido! Bem-vindo.";

                                // Passamos os 3 argumentos para a MainWindow
                                MainWindow mainWindow = new MainWindow(userId, fullName, role);
                                mainWindow.Show();
                                this.Close(); // Fecha a tela de login
                            }
                            else
                            {
                                // Login falhou
                                lblStatus.Text = "Usuário ou senha inválidos.";
                                MessageBox.Show("O usuário ou a senha informados estão incorretos.",
                                                "Login Falhou",
                                                MessageBoxButton.OK,
                                                MessageBoxImage.Warning);
                            }
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                lblStatus.Text = "Erro ao conectar ao banco de dados.";
                MessageBox.Show("Não foi possível conectar ao banco de dados. Verifique sua conexão ou as configurações do servidor.\n\nErro: " + ex.Message, "Erro de Conexão");
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Ocorreu um erro inesperado.";
                MessageBox.Show("Erro: " + ex.Message, "Erro");
            }
            finally
            {
                btnLogin.IsEnabled = true;
            }
        }

        // --- ATUALIZAÇÃO: Adicionado método para o botão de fechar customizado ---
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            // Fecha a aplicação inteira
            Application.Current.Shutdown();
        }
    }
}