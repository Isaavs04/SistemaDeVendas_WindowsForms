using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;
using Ativ_Sistema_de_Vendas.BancoDados;

namespace Ativ_Sistema_de_Vendas
{
    public partial class frnGerenciarCompras : FrmBase
    {
        private bool carregando;
        private bool editandoCarrinho;
        private bool carrinhoAlterado;
        private int? clienteCarregado;
        private DataTable itensCarrinho;

        public frnGerenciarCompras()
        {
            InitializeComponent();
            cBoxUsuario.Items.Clear();
            cBoxStatus.Items.AddRange(new object[] { "Ativo", "Inativo" });
            TabelaCompras.AutoGenerateColumns = false;
            TabelaCompras.MultiSelect = false;
            TabelaCompras.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            Produto.DataPropertyName = "NomeProduto";
            Quantidade.DataPropertyName = "Quantidade";
            ValorUni.DataPropertyName = "ValorUnitario";
            Subtotal.DataPropertyName = "Subtotal";
            ValorUni.DefaultCellStyle.Format = "N2";
            Subtotal.DefaultCellStyle.Format = "N2";
            Quantidade.ToolTipText = "Clique em Alterar carrinho e dê dois cliques na quantidade para editá-la.";
            nmUpdpwnQTDProd.Maximum = int.MaxValue;
            txtValorTotal.Text = 0m.ToString("N2");

            Load += (sender, e) => executar(() =>
            {
                cbProdutos.DisplayMember = "NomeProduto";
                cbProdutos.ValueMember = "CdProduto";
                cbProdutos.DataSource = consultar("SELECT CdProduto, NomeProduto, PrecoProduto FROM dbo.Produto ORDER BY NomeProduto");
                carregarClientes();
            });
            cBoxUsuario.DropDown += (sender, e) => executar(carregarClientes);
            cBoxUsuario.SelectedIndexChanged += cBoxUsuario_SelectedIndexChanged;
            TabelaCompras.CurrentCellChanged += (sender, e) =>
            {
                DataRowView item = TabelaCompras.CurrentRow == null
                    ? null : TabelaCompras.CurrentRow.DataBoundItem as DataRowView;
                if (item != null)
                    nmUpdpwnQTDProd.Value = Math.Min(nmUpdpwnQTDProd.Maximum, Convert.ToDecimal(item["Quantidade"]));
                configurarBotoes();
            };
            TabelaCompras.CellValidating += TabelaCompras_CellValidating;
            TabelaCompras.DataError += (sender, e) =>
            {
                e.ThrowException = false;
                e.Cancel = true;
                if (e.RowIndex >= 0)
                    TabelaCompras.Rows[e.RowIndex].ErrorText = "Informe uma quantidade inteira maior que zero.";
            };
            TabelaCompras.CellValueChanged += (sender, e) =>
            {
                if (!carregando && editandoCarrinho && e.RowIndex >= 0 && e.ColumnIndex == Quantidade.Index)
                    marcarAlteracao();
            };
            TabelaCompras.CurrentCellDirtyStateChanged += (sender, e) =>
            {
                if (editandoCarrinho && TabelaCompras.IsCurrentCellDirty)
                    carrinhoAlterado = true;
            };
            btnAdicionar.Click += (sender, e) => executar(adicionarProdutoAoCarrinho);
            btnAlterar.Click += (sender, e) => executar(iniciarAlteracaoCarrinho);
            btnExcluir.Click += (sender, e) => executar(excluirItemDoCarrinho);
            btnSalvar.Click += (sender, e) => executar(() =>
            {
                salvarCarrinho();
                MessageBox.Show("Carrinho salvo com sucesso!", "Carrinho de compras", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            FormClosing += (sender, e) =>
            {
                if (carrinhoAlterado && MessageBox.Show("Há alterações no carrinho que ainda não foram salvas. Deseja sair sem salvar?",
                    "Carrinho de compras", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    e.Cancel = true;
            };
            configurarBotoes();
        }

        private DataTable consultar(string sql, int? codigoCliente = null)
        {
            using (SqlConnection conn = new Conexao().conectar())
            using (SqlCommand cmd = new SqlCommand(sql, conn))
            using (SqlDataAdapter adapter = new SqlDataAdapter(cmd))
            {
                if (codigoCliente.HasValue)
                    cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value = codigoCliente.Value;
                DataTable tabela = new DataTable();
                adapter.Fill(tabela);
                return tabela;
            }
        }

        private void carregarClientes()
        {
            // Abrir a lista não deve recarregar e apagar um carrinho em edição.
            if (carrinhoAlterado)
                return;
            int? codigoAnterior = cBoxUsuario.SelectedValue as int?;
            DataTable clientes = consultar("SELECT CdCliente, NomeCliente, CPF, LimiteCredito, Status FROM dbo.Cliente ORDER BY NomeCliente");
            carregando = true;
            try
            {
                cBoxUsuario.DisplayMember = "NomeCliente";
                cBoxUsuario.ValueMember = "CdCliente";
                cBoxUsuario.DataSource = clientes;
                cBoxUsuario.SelectedIndex = -1;
                if (codigoAnterior.HasValue)
                    cBoxUsuario.SelectedValue = codigoAnterior.Value;
            }
            finally
            {
                carregando = false;
            }
            mostrarCliente();
        }

        private void cBoxUsuario_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (carregando)
                return;
            if (carrinhoAlterado && MessageBox.Show("O carrinho tem alterações não salvas. Deseja descartá-las e trocar de cliente?",
                "Trocar cliente", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                carregando = true;
                try
                {
                    cBoxUsuario.SelectedValue = clienteCarregado;
                }
                finally
                {
                    carregando = false;
                }
                return;
            }
            executar(mostrarCliente);
        }

        private void mostrarCliente()
        {
            carrinhoAlterado = false;
            editandoCarrinho = false;
            clienteCarregado = null;
            itensCarrinho = null;
            TabelaCompras.DataSource = null;
            txtValorTotal.Text = 0m.ToString("N2");
            txtCdCliente.Clear();
            txtCpf.Clear();
            txtLimiteCredito.Clear();
            cBoxStatus.SelectedIndex = -1;
            configurarBotoes();
            DataRowView cliente = cBoxUsuario.SelectedItem as DataRowView;
            if (cliente == null)
                return;
            txtCdCliente.Text = cliente["CdCliente"].ToString();
            txtCpf.Text = cliente["CPF"].ToString();
            txtLimiteCredito.Text = Convert.ToDecimal(cliente["LimiteCredito"]).ToString("N2");
            cBoxStatus.SelectedItem = cliente["Status"].ToString();
            clienteCarregado = Convert.ToInt32(cliente["CdCliente"]);
            DataTable itens = consultar(@"SELECT c.CdProduto, p.NomeProduto, c.Quantidade, c.ValorUnitario,
                                                c.Quantidade * c.ValorUnitario AS Subtotal
                                         FROM dbo.Compra c INNER JOIN dbo.Produto p ON p.CdProduto = c.CdProduto
                                         WHERE c.CdCliente = @CdCliente ORDER BY p.NomeProduto", clienteCarregado);
            exibirCarrinho(itens);
        }

        private void exibirCarrinho(DataTable itens)
        {
            carregando = true;
            try
            {
                itens.PrimaryKey = new[] { itens.Columns["CdProduto"] };
                itens.Columns["Subtotal"].Expression = "Quantidade * ValorUnitario";
                itensCarrinho = itens;
                carrinhoAlterado = false;
                editandoCarrinho = itens.Rows.Count == 0;
                TabelaCompras.DataSource = itensCarrinho;
            }
            finally
            {
                carregando = false;
            }
            atualizarTotal();
            configurarBotoes();
        }

        private void configurarBotoes()
        {
            bool temCliente = clienteCarregado.HasValue && itensCarrinho != null;
            bool temItens = itensCarrinho != null && itensCarrinho.Rows.Count > 0;
            groupBox1.Enabled = temCliente && editandoCarrinho;
            btnSalvar.Enabled = temCliente && editandoCarrinho && (temItens || carrinhoAlterado);
            btnAlterar.Enabled = temCliente && temItens && !editandoCarrinho;
            btnExcluir.Enabled = temCliente && editandoCarrinho && TabelaCompras.CurrentRow != null;
            TabelaCompras.ReadOnly = !editandoCarrinho;
            foreach (DataGridViewColumn coluna in TabelaCompras.Columns)
                coluna.ReadOnly = coluna != Quantidade || !editandoCarrinho;
        }

        private void iniciarAlteracaoCarrinho()
        {
            if (!clienteCarregado.HasValue || itensCarrinho == null || itensCarrinho.Rows.Count == 0)
                throw new InvalidOperationException("Selecione um cliente com um carrinho salvo.");
            editandoCarrinho = true;
            configurarBotoes();
            TabelaCompras.Focus();
        }

        private void verificarEdicao()
        {
            if (!clienteCarregado.HasValue || itensCarrinho == null)
                throw new InvalidOperationException("Selecione um cliente.");
            if (!editandoCarrinho)
                throw new InvalidOperationException("Clique em Alterar carrinho antes de editar.");
        }

        private void adicionarProdutoAoCarrinho()
        {
            verificarEdicao();
            DataRowView produto = cbProdutos.SelectedItem as DataRowView;
            if (produto == null)
                throw new InvalidOperationException("Selecione um produto.");
            int codigo = Convert.ToInt32(produto["CdProduto"]);
            int quantidade = Decimal.ToInt32(nmUpdpwnQTDProd.Value);
            DataRow item = itensCarrinho.Rows.Find(codigo);
            if (item == null)
                itensCarrinho.Rows.Add(codigo, produto["NomeProduto"], quantidade, produto["PrecoProduto"]);
            else
                item["Quantidade"] = checked(Convert.ToInt32(item["Quantidade"]) + quantidade);
            marcarAlteracao();
        }

        private void excluirItemDoCarrinho()
        {
            verificarEdicao();
            DataRowView item = TabelaCompras.CurrentRow == null
                ? null : TabelaCompras.CurrentRow.DataBoundItem as DataRowView;
            if (item == null)
                throw new InvalidOperationException("Selecione um item do carrinho.");
            itensCarrinho.Rows.Remove(item.Row);
            marcarAlteracao();
        }

        private void TabelaCompras_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (!editandoCarrinho || e.ColumnIndex != Quantidade.Index || e.RowIndex < 0)
                return;
            bool valido = int.TryParse(Convert.ToString(e.FormattedValue), out int quantidade) && quantidade > 0;
            e.Cancel = !valido;
            TabelaCompras.Rows[e.RowIndex].ErrorText = valido ? string.Empty : "Informe uma quantidade inteira maior que zero.";
        }

        private void marcarAlteracao()
        {
            carrinhoAlterado = true;
            atualizarTotal();
            configurarBotoes();
        }

        private void atualizarTotal()
        {
            decimal total = 0;
            if (itensCarrinho != null)
                foreach (DataRow item in itensCarrinho.Rows)
                    total += Convert.ToDecimal(item["Subtotal"]);
            txtValorTotal.Text = total.ToString("N2");
        }

        private DataTable obterCarrinhoParaSalvar()
        {
            verificarEdicao();
            if (!TabelaCompras.EndEdit())
                throw new InvalidOperationException("Corrija a quantidade antes de salvar.");
            CurrencyManager gerenciador = BindingContext[itensCarrinho] as CurrencyManager;
            if (gerenciador != null)
                gerenciador.EndCurrentEdit();
            foreach (DataRow item in itensCarrinho.Rows)
                if (Convert.ToInt32(item["Quantidade"]) <= 0)
                    throw new InvalidOperationException("A quantidade deve ser maior que zero.");
            return itensCarrinho.Copy();
        }

        private void salvarCarrinho()
        {
            DataTable itens = obterCarrinhoParaSalvar();
            using (SqlConnection conn = new Conexao().conectar())
            {
                conn.Open();
                using (SqlTransaction transacao = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (SqlCommand cmd = new SqlCommand(@"SELECT CdCliente FROM dbo.Cliente WITH (UPDLOCK, HOLDLOCK)
                                                             WHERE CdCliente = @CdCliente", conn, transacao))
                    {
                        cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value = clienteCarregado.Value;
                        if (cmd.ExecuteScalar() == null)
                            throw new InvalidOperationException("O cliente não foi encontrado.");
                        cmd.CommandText = "DELETE FROM dbo.Compra WHERE CdCliente = @CdCliente";
                        cmd.ExecuteNonQuery();
                    }
                    using (SqlCommand cmd = new SqlCommand(@"INSERT INTO dbo.Compra (CdCliente, CdProduto, Quantidade, ValorUnitario)
                                                             VALUES (@CdCliente, @CdProduto, @Quantidade, @ValorUnitario)", conn, transacao))
                    {
                        cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value = clienteCarregado.Value;
                        cmd.Parameters.Add("@CdProduto", SqlDbType.Int);
                        cmd.Parameters.Add("@Quantidade", SqlDbType.Int);
                        SqlParameter preco = cmd.Parameters.Add("@ValorUnitario", SqlDbType.Decimal);
                        preco.Precision = 10;
                        preco.Scale = 2;
                        foreach (DataRow item in itens.Rows)
                        {
                            cmd.Parameters["@CdProduto"].Value = item["CdProduto"];
                            cmd.Parameters["@Quantidade"].Value = item["Quantidade"];
                            preco.Value = item["ValorUnitario"];
                            cmd.ExecuteNonQuery();
                        }
                    }
                    transacao.Commit();
                }
            }
            itensCarrinho.AcceptChanges();
            carrinhoAlterado = false;
            editandoCarrinho = itensCarrinho.Rows.Count == 0;
            atualizarTotal();
            configurarBotoes();
        }

        private void executar(Action acao)
        {
            try
            {
                acao();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e) { }
        private void label15_Click(object sender, EventArgs e) { }
        private void nmUpDownQtd_Paint(object sender, PaintEventArgs e) { }
    }
}
