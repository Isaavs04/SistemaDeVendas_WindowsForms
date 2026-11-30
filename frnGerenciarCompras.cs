using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Ativ_Sistema_de_Vendas.BancoDados;

namespace Ativ_Sistema_de_Vendas
{
    public partial class frnGerenciarCompras : FrmBase
    {
        private bool carregando;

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
            nmUpdpwnQTDProd.Maximum = int.MaxValue;
            txtValorTotal.Text = 0m.ToString("N2");

            Load += (sender, e) => executar(() =>
            {
                cbProdutos.DisplayMember = "NomeProduto";
                cbProdutos.ValueMember = "CdProduto";
                cbProdutos.DataSource = consultar("SELECT CdProduto, NomeProduto FROM dbo.Produto ORDER BY NomeProduto");
                carregarClientes();
            });
            cBoxUsuario.DropDown += (sender, e) => executar(carregarClientes);
            cBoxUsuario.SelectedIndexChanged += (sender, e) =>
            {
                if (!carregando)
                    executar(mostrarCliente);
            };
            TabelaCompras.CurrentCellChanged += (sender, e) =>
            {
                DataRowView item = TabelaCompras.CurrentRow == null
                    ? null : TabelaCompras.CurrentRow.DataBoundItem as DataRowView;
                if (item != null)
                    nmUpdpwnQTDProd.Value = Math.Min(nmUpdpwnQTDProd.Maximum, Convert.ToDecimal(item["Quantidade"]));
            };
            btnAdicionar.Click += btnAdicionar_Click;
            btnAlterar.Click += btnAlterar_Click;
            btnExcluir.Click += btnExcluir_Click;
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

        private void mostrarCliente()
        {
            TabelaCompras.DataSource = null;
            txtValorTotal.Text = 0m.ToString("N2");
            txtCdCliente.Clear();
            txtCpf.Clear();
            txtLimiteCredito.Clear();
            cBoxStatus.SelectedIndex = -1;
            DataRowView cliente = cBoxUsuario.SelectedItem as DataRowView;
            if (cliente == null)
                return;
            txtCdCliente.Text = cliente["CdCliente"].ToString();
            txtCpf.Text = cliente["CPF"].ToString();
            txtLimiteCredito.Text = Convert.ToDecimal(cliente["LimiteCredito"]).ToString("N2");
            cBoxStatus.SelectedItem = cliente["Status"].ToString();
            carregarCompras();
        }

        private int codigoCliente()
        {
            if (!(cBoxUsuario.SelectedValue is int))
                throw new InvalidOperationException("Selecione um cliente.");
            return (int)cBoxUsuario.SelectedValue;
        }

        private void carregarCompras()
        {
            DataTable itens = consultar(@"SELECT c.CdProduto, p.NomeProduto, c.Quantidade, c.ValorUnitario,
                                                c.Quantidade * c.ValorUnitario AS Subtotal
                                         FROM dbo.Compra c INNER JOIN dbo.Produto p ON p.CdProduto = c.CdProduto
                                         WHERE c.CdCliente = @CdCliente ORDER BY p.NomeProduto", codigoCliente());
            TabelaCompras.DataSource = itens;
            decimal total = 0;
            foreach (DataRow item in itens.Rows)
                total += Convert.ToDecimal(item["Subtotal"]);
            txtValorTotal.Text = total.ToString("N2");
        }

        private int codigoItemSelecionado()
        {
            DataRowView item = TabelaCompras.CurrentRow == null
                ? null : TabelaCompras.CurrentRow.DataBoundItem as DataRowView;
            if (item == null)
                throw new InvalidOperationException("Selecione um item do carrinho.");
            return Convert.ToInt32(item["CdProduto"]);
        }

        private void gravarCompra(string sql, int codigoProduto)
        {
            int cliente = codigoCliente();
            using (SqlConnection conn = new Conexao().conectar())
            {
                conn.Open();
                using (SqlTransaction transacao = conn.BeginTransaction(IsolationLevel.Serializable))
                using (SqlCommand cmd = new SqlCommand(sql, conn, transacao))
                {
                    cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value = cliente;
                    cmd.Parameters.Add("@CdProduto", SqlDbType.Int).Value = codigoProduto;
                    cmd.Parameters.Add("@Quantidade", SqlDbType.Int).Value = Decimal.ToInt32(nmUpdpwnQTDProd.Value);
                    if (cmd.ExecuteNonQuery() == 0)
                        throw new InvalidOperationException("O produto ou item do carrinho não foi encontrado.");
                    transacao.Commit();
                }
            }
            carregarCompras();
        }

        private void btnAdicionar_Click(object sender, EventArgs e)
        {
            executar(() =>
            {
                if (!(cbProdutos.SelectedValue is int))
                    throw new InvalidOperationException("Selecione um produto.");
                gravarCompra(@"UPDATE dbo.Compra WITH (UPDLOCK) SET Quantidade = Quantidade + @Quantidade
                               WHERE CdCliente = @CdCliente AND CdProduto = @CdProduto;
                               IF @@ROWCOUNT = 0
                                   INSERT INTO dbo.Compra (CdCliente, CdProduto, Quantidade, ValorUnitario)
                                   SELECT @CdCliente, CdProduto, @Quantidade, PrecoProduto
                                   FROM dbo.Produto WHERE CdProduto = @CdProduto;", (int)cbProdutos.SelectedValue);
            });
        }

        private void btnAlterar_Click(object sender, EventArgs e)
        {
            executar(() => gravarCompra(@"UPDATE dbo.Compra SET Quantidade = @Quantidade
                                          WHERE CdCliente = @CdCliente AND CdProduto = @CdProduto", codigoItemSelecionado()));
        }

        private void btnExcluir_Click(object sender, EventArgs e)
        {
            executar(() => gravarCompra(@"DELETE FROM dbo.Compra
                                          WHERE CdCliente = @CdCliente AND CdProduto = @CdProduto", codigoItemSelecionado()));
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

        private void pictureBox1_Click(object sender, EventArgs e)
        {

        }

        private void label15_Click(object sender, EventArgs e)
        {

        }

        private void nmUpDownQtd_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}
