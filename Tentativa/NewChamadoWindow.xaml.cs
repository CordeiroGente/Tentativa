using System;
using System.Windows;
using Microsoft.Data.SqlClient;
using System.Threading.Tasks;

namespace Tentativa
{
    /// <summary>
    /// Lógica interna para NewChamadoWindow.xaml
    /// </summary>
    public partial class NewChamadoWindow : Window
    {
        private string connectionString = "Server=Serina;Database=DB_CHAMADOS;Trusted_Connection=True;TrustServerCertificate=True;";

        // Vamos guardar o ID do usuário que está criando o chamado
        private int autorId;

        // O construtor agora exige o ID do autor
        public NewChamadoWindow(int autorId)
        {
            InitializeComponent();
            this.autorId = autorId;
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // 1. Coletar dados da tela
            string titulo = txtTitulo.Text.Trim();
            string descricao = txtDescricao.Text.Trim();

            // 2. Validar
            if (string.IsNullOrWhiteSpace(titulo) || string.IsNullOrWhiteSpace(descricao))
            {
                MessageBox.Show("Por favor, preencha o título e a descrição.", "Erro de Validação", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // 3. Salvar no Banco
            try
            {
                using (SqlConnection conn = new SqlConnection(connectionString))
                {
                    await conn.OpenAsync();

                    // O Status e a DataAbertura têm valores DEFAULT no SQL,
                    // então só precisamos inserir o que é obrigatório.
                    string query = "INSERT INTO Chamados (Titulo, Descricao, AutorId) VALUES (@Titulo, @Descricao, @AutorId)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@Titulo", titulo);
                        cmd.Parameters.AddWithValue("@Descricao", descricao);
                        cmd.Parameters.AddWithValue("@AutorId", this.autorId); // Usamos o ID que recebemos!

                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                MessageBox.Show("Chamado aberto com sucesso!", "Sucesso", MessageBoxButton.OK, MessageBoxImage.Information);
                this.Close(); // Fecha a janela
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao salvar o chamado.\n" + ex.Message, "Erro de Banco de Dados");
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.Close(); // Apenas fecha a janela
        }
    }
}