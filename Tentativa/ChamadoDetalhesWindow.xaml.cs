using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Collections.ObjectModel;
using System.Windows.Controls;
using System.Windows.Input;

namespace Tentativa
{
    // DEFINIÇÃO DA CLASSE TECNICO (dentro do namespace)
    public class Tecnico
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
    }

    public partial class ChamadoDetalhesWindow : Window
    {
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";
        private int chamadoId;
        private string descricaoProblema = string.Empty;

        // NOVO: Armazena a permissão do usuário logado
        private string currentUserRole = string.Empty;

        private static readonly HttpClient httpClient = new HttpClient();
        public ObservableCollection<Tecnico> TecnicosList { get; set; }

        // ATUALIZAÇÃO: O construtor agora aceita o userRole
        public ChamadoDetalhesWindow(int chamadoId, string userRole)
        {
            InitializeComponent();
            this.chamadoId = chamadoId;
            this.currentUserRole = userRole; // Salva a permissão
            TecnicosList = new ObservableCollection<Tecnico>();
            cmbTecnicos.ItemsSource = TecnicosList;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // NOVO: Verifica a permissão e exibe o botão de exclusão
            if (this.currentUserRole == "Admin")
            {
                btnDeleteChamado.Visibility = Visibility.Visible;
            }

            await LoadChamadoDetails();
            await LoadTecnicos();
        }

        private async Task LoadChamadoDetails()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = @"
                        SELECT c.Titulo, c.Descricao, c.DataAbertura, c.Status, c.TecnicoId, u.FullName AS AutorNome
                        FROM Chamados c
                        JOIN Users u ON c.AutorId = u.UserId
                        WHERE c.ChamadoId = @ChamadoId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ChamadoId", this.chamadoId);

                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                lblTitulo.Text = reader["Titulo"]?.ToString() ?? "N/A";
                                txtDescricao.Text = reader["Descricao"]?.ToString() ?? "N/A";
                                lblAutor.Text = reader["AutorNome"]?.ToString() ?? "N/A";
                                lblDataAbertura.Text = ((DateTime)reader["DataAbertura"]).ToString("dd/MM/yyyy HH:mm");

                                this.descricaoProblema = reader["Descricao"]?.ToString() ?? string.Empty;

                                // Seleciona o item correto no ComboBox de Status
                                foreach (ComboBoxItem item in cmbStatus.Items)
                                {
                                    if (item.Content.ToString() == (reader["Status"]?.ToString() ?? "Aberto"))
                                    {
                                        cmbStatus.SelectedItem = item;
                                        break;
                                    }
                                }

                                // Espera o LoadTecnicos() terminar antes de tentar selecionar um
                                if (TecnicosList.Count == 0)
                                {
                                    await LoadTecnicos(); // Garante que a lista de técnicos esteja carregada
                                }

                                // Seleciona o técnico correto
                                if (reader["TecnicoId"] != DBNull.Value)
                                {
                                    cmbTecnicos.SelectedValue = (int)reader["TecnicoId"];
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar detalhes do chamado: " + ex.Message, "Erro");
            }
        }

        private async Task LoadTecnicos()
        {
            // Verifica se a lista já foi carregada
            if (TecnicosList.Count > 0) return;

            TecnicosList.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();
                    string query = "SELECT UserId, FullName FROM Users WHERE Role = 'Tecnico' OR Role = 'Admin' ORDER BY FullName";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        using (SqlDataReader reader = await cmd.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                TecnicosList.Add(new Tecnico
                                {
                                    UserId = reader.GetInt32(0),
                                    FullName = reader.GetString(1)
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao carregar lista de técnicos: " + ex.Message, "Erro");
            }
        }

        private async void BtnSalvar_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string novoStatus = (cmbStatus.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? cmbStatus.Text;

                object? tecnicoId = cmbTecnicos.SelectedValue;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = "UPDATE Chamados SET Status = @Status, TecnicoId = @TecnicoId WHERE ChamadoId = @ChamadoId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", novoStatus);
                        cmd.Parameters.AddWithValue("@TecnicoId", tecnicoId ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ChamadoId", this.chamadoId);

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                MessageBox.Show("Chamado atualizado com sucesso!", "Sucesso");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar alterações: " + ex.Message, "Erro");
            }
        }

        // NOVO: Lógica para excluir o chamado
        private async void BtnDeleteChamado_Click(object sender, RoutedEventArgs e)
        {
            // 1. Confirmação
            MessageBoxResult result = MessageBox.Show(
                $"Tem certeza que deseja excluir permanentemente o chamado ID {this.chamadoId}?\n\nEsta ação não pode ser desfeita.",
                "Confirmar Exclusão",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.No)
            {
                return; // Usuário cancelou
            }

            // 2. Tentar excluir do banco
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // (Opcional, mas recomendado) Excluir primeiro de tabelas filhas se houver
                    // Ex: "DELETE FROM RespostasChamados WHERE ChamadoId = @ChamadoId"

                    // Excluir da tabela principal
                    string query = "DELETE FROM Chamados WHERE ChamadoId = @ChamadoId";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@ChamadoId", this.chamadoId);
                        int rowsAffected = await cmd.ExecuteNonQueryAsync();

                        if (rowsAffected > 0)
                        {
                            MessageBox.Show("Chamado excluído com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                            this.Close();
                        }
                        else
                        {
                            MessageBox.Show("Nenhum chamado foi encontrado com este ID.", "Erro", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
            }
            catch (SqlException ex)
            {
                // Erro comum: Conflito de Chave Estrangeira (se houver tabelas filhas)
                if (ex.Number == 547)
                {
                    MessageBox.Show("Erro: Este chamado não pode ser excluído pois possui registros associados (como respostas ou logs).", "Erro de Integridade", MessageBoxButton.OK, MessageBoxImage.Stop);
                }
                else
                {
                    MessageBox.Show("Erro de banco de dados ao excluir o chamado: " + ex.Message, "Erro SQL");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao excluir o chamado: " + ex.Message, "Erro");
            }
        }


        private async void BtnPerguntarIA_Click(object sender, RoutedEventArgs e)
        {
            lblAiStatus.Text = "Pensando... A IA está analisando o problema...";
            txtSugestaoIA.Text = "";
            btnSugerirSolucao.IsEnabled = false;

            string prompt = $"Sou um técnico de suporte de TI. Um usuário relatou o seguinte problema: \"{this.descricaoProblema}\". Forneça uma solução técnica passo-a-passo para este problema. Se for um problema simples, apenas informe a solução.";

            try
            {
                string apiKey = "AIzaSyAGOQDyPDB_ANWUUmWcTODRwxHMRO6HHYM"; // <-- COLE SUA CHAVE AQUI

                if (apiKey == "COLE_SUA_API_KEY_AQUI")
                {
                    MessageBox.Show("Erro: A Chave de API (API Key) não foi definida.\n\nPor favor, gere uma chave no Google AI Studio e cole no arquivo 'ChamadoDetalhesWindow.xaml.cs'.", "Erro de Configuração", MessageBoxButton.OK, MessageBoxImage.Stop);
                    lblAiStatus.Text = "Erro: API Key não configurada.";
                    btnSugerirSolucao.IsEnabled = true;
                    return;
                }

                string apiUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-preview-09-2025:generateContent?key={apiKey}";

                var payload = new
                {
                    contents = new[]
                    {
                        new { parts = new[] { new { text = prompt } } }
                    }
                };

                string jsonPayload = JsonSerializer.Serialize(payload);
                HttpContent content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                HttpResponseMessage response = await httpClient.PostAsync(apiUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync();

                    using (JsonDocument doc = JsonDocument.Parse(jsonResponse))
                    {
                        string? iaText = doc.RootElement
                            .GetProperty("candidates")[0]
                            .GetProperty("content")
                            .GetProperty("parts")[0]
                            .GetProperty("text")
                            .GetString();

                        lblAiStatus.Text = "Sugestão da IA (gerada com sucesso):";
                        txtSugestaoIA.Text = iaText ?? "A IA não retornou um texto.";
                    }
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    lblAiStatus.Text = "A IA não conseguiu responder.";
                    txtSugestaoIA.Text = $"Erro da API: {response.StatusCode}\n{error}";
                }
            }
            catch (Exception ex)
            {
                lblAiStatus.Text = "Erro de conexão com a IA.";
                txtSugestaoIA.Text = "Erro ao tentar chamar a API do Gemini.\n" + ex.Message;
            }
            finally
            {
                btnSugerirSolucao.IsEnabled = true;
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            DragMove();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}