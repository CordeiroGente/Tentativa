using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Collections.ObjectModel;

namespace Tentativa
{
    // DEFINIÇÃO DA CLASSE USER (dentro do namespace)
    public class User
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public partial class UserManagementControl : UserControl
    {
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";
        private MainWindow parentWindow = null!;
        public ObservableCollection<User> UsersList { get; set; } = new ObservableCollection<User>();

        // NOVO: Variável para rastrear o usuário em modo de edição
        private User? _selectedUserForEdit = null;

        public UserManagementControl(MainWindow parent)
        {
            InitializeComponent();
            this.parentWindow = parent;
            lvUsers.ItemsSource = UsersList;
        }

        // Carrega os usuários quando o controle fica visível
        private void UserControl_Loaded(object sender, RoutedEventArgs e)
        {
            LoadUsers();
        }

        private async void LoadUsers()
        {
            UsersList.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    // ATUALIZAÇÃO: Não seleciona a senha. A senha NUNCA deve ser lida do DB.
                    string query = "SELECT UserId, FullName, Username, Role FROM Users ORDER BY FullName";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                UsersList.Add(new User
                                {
                                    UserId = reader.GetInt32(0),
                                    FullName = reader.GetString(1),
                                    Username = reader.GetString(2),
                                    Role = reader.GetString(3)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar lista de usuários: " + ex.Message, "Erro");
            }
        }

        // Lógica para cadastrar OU ATUALIZAR um usuário
        private async void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            // Verifica se está em modo de EDIÇÃO ou CADASTRO
            if (_selectedUserForEdit != null)
            {
                // Estamos em modo de EDIÇÃO (UPDATE)
                await UpdateUser();
            }
            else
            {
                // Estamos em modo de CADASTRO (INSERT)
                await InsertUser();
            }
        }

        // NOVO: Lógica de INSERÇÃO (movida de BtnRegister_Click)
        private async Task InsertUser()
        {
            string fullName = txtFullName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim();
            string role = (cmbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbRole.Text;

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(role))
            {
                MessageBox.Show("Por favor, preencha todos os campos (incluindo a senha).", "Erro de Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // 1. Verificar se o usuário já existe
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username";
                    object? result = null;
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", username);
                        result = await checkCmd.ExecuteScalarAsync();
                    }

                    int userCount = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;

                    if (userCount > 0)
                    {
                        MessageBox.Show("Este nome de usuário já está em uso.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // 2. Inserir o novo usuário
                    string insertQuery = "INSERT INTO Users (FullName, Username, Password, Role) VALUES (@FullName, @Username, @Password, @Role)";
                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@FullName", fullName);
                        insertCmd.Parameters.AddWithValue("@Username", username);
                        insertCmd.Parameters.AddWithValue("@Password", password); // Plano B
                        insertCmd.Parameters.AddWithValue("@Role", role);
                        await insertCmd.ExecuteNonQueryAsync();
                    }
                }

                MessageBox.Show("Usuário cadastrado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);

                ResetForm(); // Limpa o formulário
                LoadUsers(); // Recarrega a lista
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao cadastrar usuário: " + ex.Message, "Erro");
            }
        }

        // NOVO: Lógica de ATUALIZAÇÃO
        private async Task UpdateUser()
        {
            if (_selectedUserForEdit == null) return;

            string fullName = txtFullName.Text.Trim();
            string username = txtUsername.Text.Trim();
            string password = txtPassword.Text.Trim(); // Senha é opcional na atualização
            string role = (cmbRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbRole.Text;

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(role))
            {
                MessageBox.Show("Por favor, preencha Nome, Usuário e Papel.", "Erro de Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // 1. Verificar se o usuário já existe (E NÃO É ELE MESMO)
                    string checkQuery = "SELECT COUNT(*) FROM Users WHERE Username = @Username AND UserId != @UserId";
                    object? result = null;
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Username", username);
                        checkCmd.Parameters.AddWithValue("@UserId", _selectedUserForEdit.UserId);
                        result = await checkCmd.ExecuteScalarAsync();
                    }

                    int userCount = (result != null && result != DBNull.Value) ? Convert.ToInt32(result) : 0;

                    if (userCount > 0)
                    {
                        MessageBox.Show("Este nome de usuário já está em uso por outra conta.", "Erro", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }

                    // 2. Montar a query de UPDATE
                    // Se a senha for fornecida, atualiza. Se não, mantém a antiga.
                    string updateQuery;

                    if (!string.IsNullOrWhiteSpace(password))
                    {
                        // Atualiza com a senha
                        updateQuery = "UPDATE Users SET FullName = @FullName, Username = @Username, Role = @Role, Password = @Password WHERE UserId = @UserId";
                    }
                    else
                    {
                        // Atualiza sem a senha
                        updateQuery = "UPDATE Users SET FullName = @FullName, Username = @Username, Role = @Role WHERE UserId = @UserId";
                    }

                    using (SqlCommand updateCmd = new SqlCommand(updateQuery, conn))
                    {
                        updateCmd.Parameters.AddWithValue("@FullName", fullName);
                        updateCmd.Parameters.AddWithValue("@Username", username);
                        updateCmd.Parameters.AddWithValue("@Role", role);
                        updateCmd.Parameters.AddWithValue("@UserId", _selectedUserForEdit.UserId);

                        // Adiciona o parâmetro de senha apenas se ele for usado
                        if (!string.IsNullOrWhiteSpace(password))
                        {
                            updateCmd.Parameters.AddWithValue("@Password", password);
                        }

                        await updateCmd.ExecuteNonQueryAsync();
                    }
                }

                MessageBox.Show("Usuário atualizado com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);

                ResetForm(); // Limpa o formulário e sai do modo de edição
                LoadUsers(); // Recarrega a lista
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao atualizar usuário: " + ex.Message, "Erro");
            }
        }


        // NOVO: Evento de clique do botão "Editar" na lista
        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            // Pega o usuário da linha clicada
            if ((sender as FrameworkElement)?.DataContext is User userToEdit)
            {
                _selectedUserForEdit = userToEdit;

                // Preenche o formulário
                txtFullName.Text = userToEdit.FullName;
                txtUsername.Text = userToEdit.Username;
                cmbRole.Text = userToEdit.Role; // Define o valor do ComboBox

                // Limpa a senha e avisa o usuário
                txtPassword.Clear();
                txtPassword.ToolTip = "Deixe em branco para manter a senha atual.";

                // Altera o botão principal
                btnRegister.Content = "Salvar Alterações";
            }
        }

        // NOVO: Evento de clique do botão "Excluir" na lista
        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            // Pega o usuário da linha clicada
            if ((sender as FrameworkElement)?.DataContext is User userToDelete)
            {
                // VERIFICAÇÃO DE SEGURANÇA: Não deixar o Admin se auto-excluir
                if (userToDelete.UserId == parentWindow.currentUserId)
                {
                    MessageBox.Show("Você não pode excluir sua própria conta enquanto estiver logado.", "Ação Inválida", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Confirmação
                MessageBoxResult result = MessageBox.Show(
                    $"Tem certeza que deseja excluir o usuário '{userToDelete.FullName}' (ID: {userToDelete.UserId})?\n\nEsta ação é permanente.",
                    "Confirmar Exclusão",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    try
                    {
                        using (SqlConnection conn = new SqlConnection(connectionString))
                        {
                            await conn.OpenAsync();
                            // CUIDADO: O ideal é ter 'ON DELETE SET NULL' ou 'CASCADE' no DB
                            // para tabelas de Chamados. Assumindo que isso não travará.
                            string query = "DELETE FROM Users WHERE UserId = @UserId";
                            using (SqlCommand cmd = new SqlCommand(query, conn))
                            {
                                cmd.Parameters.AddWithValue("@UserId", userToDelete.UserId);
                                await cmd.ExecuteNonQueryAsync();
                            }
                        }

                        MessageBox.Show("Usuário excluído com sucesso.", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);

                        // Se o usuário excluído era o que estava em edição, limpa o form
                        if (_selectedUserForEdit?.UserId == userToDelete.UserId)
                        {
                            ResetForm();
                        }

                        LoadUsers(); // Recarrega a lista
                    }
                    catch (SqlException ex)
                    {
                        // Erro comum: O usuário tem chamados (Foreign Key)
                        if (ex.Number == 547) // Conflito de Foreign Key
                        {
                            MessageBox.Show("Erro: Não é possível excluir este usuário pois ele é autor ou técnico de um ou mais chamados existentes.", "Erro de Integridade", MessageBoxButton.OK, MessageBoxImage.Stop);
                        }
                        else
                        {
                            MessageBox.Show("Erro de banco de dados ao excluir usuário: " + ex.Message, "Erro SQL");
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Erro ao excluir usuário: " + ex.Message, "Erro");
                    }
                }
            }
        }

        // NOVO: Evento de clique do botão "Limpar"
        private void BtnClearForm_Click(object sender, RoutedEventArgs e)
        {
            ResetForm();
        }

        // NOVO: Método centralizado para limpar o formulário
        private void ResetForm()
        {
            txtFullName.Clear();
            txtUsername.Clear();
            txtPassword.Clear();
            cmbRole.SelectedIndex = -1;

            _selectedUserForEdit = null; // Sai do modo de edição

            btnRegister.Content = "Cadastrar Usuário"; // Restaura o botão
            txtPassword.ToolTip = null; // Remove o aviso
        }
    }
}