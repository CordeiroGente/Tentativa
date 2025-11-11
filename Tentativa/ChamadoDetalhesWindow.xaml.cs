using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Collections.ObjectModel;
using System.Windows.Controls;

namespace Tentativa
{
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

        private static readonly HttpClient httpClient = new HttpClient();
        public ObservableCollection<Tecnico> TecnicosList { get; set; }

        public ChamadoDetalhesWindow(int chamadoId)
        {
            InitializeComponent();
            this.chamadoId = chamadoId;
            TecnicosList = new ObservableCollection<Tecnico>();
            cmbTecnicos.ItemsSource = TecnicosList;
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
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

                                cmbStatus.Text = reader["Status"]?.ToString() ?? "Aberto";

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
                int? tecnicoId = (int?)cmbTecnicos.SelectedValue;

                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    string query = "UPDATE Chamados SET Status = @Status, TecnicoId = @TecnicoId WHERE ChamadoId = @ChamadoId";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Status", novoStatus);
                        cmd.Parameters.AddWithValue("@TecnicoId", (object)tecnicoId ?? DBNull.Value);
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

        private async void BtnPerguntarIA_Click(object sender, RoutedEventArgs e)
        {
            lblIAStatus.Text = "Pensando... A IA está analisando o problema...";
            txtSugestaoIA.Text = "";
            btnPerguntarIA.IsEnabled = false;

            string prompt = $"Sou um técnico de suporte de TI. Um usuário relatou o seguinte problema: \"{this.descricaoProblema}\". Forneça uma solução técnica passo-a-passo para este problema. Se for um problema simples, apenas informe a solução.";

            try
            {
                string apiKey = "AIzaSyAGOQDyPDB_ANWUUmWcTODRwxHMRO6HHYM"; // <-- COLE SUA CHAVE AQUI

                if (apiKey == "COLE_SUA_API_KEY_AQUI")
                {
                    MessageBox.Show("Erro: A Chave de API (API Key) não foi definida.\n\nPor favor, gere uma chave no Google AI Studio e cole no arquivo 'ChamadoDetalhesWindow.xaml.cs', na linha 209.", "Erro de Configuração", MessageBoxButton.OK, MessageBoxImage.Stop);
                    lblIAStatus.Text = "Erro: API Key não configurada.";
                    btnPerguntarIA.IsEnabled = true;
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

                    // --- CÓDIGO CORRIGIDO AQUI ---
                    // Esta é a lógica correta para ler a resposta da IA
                    using (JsonDocument doc = JsonDocument.Parse(jsonResponse))
                    {
                        string? iaText = doc.RootElement
                            .GetProperty("candidates")[0]
                            .GetProperty("content")
                            .GetProperty("parts")[0]
                            .GetProperty("text")
                            .GetString();

                        lblIAStatus.Text = "Sugestão da IA (gerada com sucesso):";
                        txtSugestaoIA.Text = iaText ?? "A IA não retornou um texto.";
                    }
                    // --- FIM DA CORREÇÃO ---
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    lblIAStatus.Text = "A IA não conseguiu responder.";
                    txtSugestaoIA.Text = $"Erro da API: {response.StatusCode}\n{error}";
                }
            }
            catch (Exception ex)
            {
                lblIAStatus.Text = "Erro de conexão com a IA.";
                txtSugestaoIA.Text = "Erro ao tentar chamar a API do Gemini.\n" + ex.Message;
            }
            finally
            {
                btnPerguntarIA.IsEnabled = true;
            }
        }
    }
}