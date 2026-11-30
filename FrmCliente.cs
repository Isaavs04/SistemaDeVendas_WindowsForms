using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
//Bibliotecas para validação do CEP
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml.Linq;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using Ativ_Sistema_de_Vendas.BancoDados;
namespace Ativ_Sistema_de_Vendas
{
    public partial class FrmCliente : Form
    {
        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int Msg, int wParam, int lParam);
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();

        private bool alterandoCliente;
        private int codigoClienteConsultado;

        public FrmCliente()
        {
            InitializeComponent();
            cBoxStatus.Items.AddRange(new object[] { "Ativo", "Inativo" });
        }

        private void panel3_Paint(object sender, PaintEventArgs e)
        {

        }

        private void FrmCliente_Load(object sender, EventArgs e)
        {
            //Habilitando e desabilitando botões, estado inicial da tela 
            btnExcluir.Enabled = false;
            btnConsultar.Enabled = true;
            btnAlterar.Enabled = false;
            btnApagar.Enabled = false;
            btnNovo.Enabled = true;
            btnSalvar.Enabled = false;
        }

        private void btnFechar_Click(object sender, EventArgs e)
        {
            this.Close();
        }
        private bool validoCPF()
        {
            string cpf = txtCpf.Text;
            if (cpf.Length != 11 || !cpf.All(char.IsDigit))
                return false;
            int soma = 0, num = 10, mult = 0, resto = 0, Pdig = 0, Sdig = 0;

            //CPFs como esses são falsos mesmo passando no teste, por isso
            //esse if testa se o cpf digitado é dieferente dos inválidos
            if (cpf != "00000000000" && cpf != "111111111111" && cpf != "22222222222" && cpf != "33333333333" && cpf != "44444444444" && cpf != "55555555555" && cpf != "66666666666" && cpf != "77777777777" && cpf != "88888888888" && cpf != "99999999999")
            {
                //O bloco de código abaixo calcula o primeiro caractere verificador

                //Multiplica os dígitos do CPF digitado por numeros decrescentes 10 a 2
                //Soma essas multiplicações em uma acumuladora
                for (int i = 0; i < 9; i++)
                {
                    int digito = int.Parse(cpf[i].ToString());
                    mult = digito * num;
                    soma += mult;
                    num--;
                }
                //Testa a condição do resto da soma total, dividida por 11
                //Caso o resto seja 2 ou mais o primeiro digito é o resto - 11;
                resto = soma % 11;
                if (resto >= 2)
                {
                    Pdig = 11 - resto;
                }
                //Caso seja menor que 2 e maior ou igual a 0, "0" e "1" o digito é 0
                else if (resto < 2 && resto >= 0)
                {
                    Pdig = 0;
                }

                //O bloco abaixo calcula o segundo caractere validador do CPF
                num = 11;
                soma = 0;
                mult = 0;
                for (int i = 0; i < 9; i++)
                {
                    int digito = int.Parse(cpf[i].ToString());
                    mult = digito * num;
                    soma += mult;
                    num--;
                }
                soma = soma + (Pdig * 2);
                resto = soma % 11;
                if (resto >= 2)
                {
                    Sdig = 11 - resto;
                }
                //Caso seja menor que 2 e maior ou igual a 0, "0" e "1" o digito é 0
                else if (resto < 2 && resto >= 0)
                {
                    Sdig = 0;
                }
                //Verifica se os dígitos verificadores são iguais aos digitados
                if (cpf[9].ToString() == Pdig.ToString())
                {
                    if (cpf[10].ToString() == Sdig.ToString())
                    {
                        return true;
                    }
                    else
                        return false;
                }
                else
                    return false;
            }
            else
                return false;
        }
        private bool semNm(string nome)
        {
            bool nm = false, simb = false;
            foreach (char i in nome)
            {
                //Verificando se tem numero
                if (char.IsDigit(i))
                {
                    nm = true;
                }
                //Verificando se tem caractere especial
                if (!char.IsLetterOrDigit(i) && i != ' ')
                {
                    simb = true;
                }
            }
            if (nm || simb)
            {
                return false;
            }
            else
            {
                return true;
            }
        }

        private void btnSalvar_Click(object sender, EventArgs e)
        {
            //Cria uma variavel booleana, tenta converter em double, se der para converter limCredValido passa a valer true e o valor o txtLimiteCredito.Text é armazenado na variabvel limcred, caso a conersão não possa ocorrer a variavel booleana ficará valendo false e o texto do txt não entra na variavel limcred
            bool limCredValido = double.TryParse(txtLimiteCredito.Text, out double limCred);
            bool numResidenciaVal = int.TryParse(txtNum.Text, out int numResidencia);
            bool cdClienteValido = int.TryParse(txtCdCliente.Text, out int cdCliente);
            string nome = txtNome.Text, cidade = txtCidade.Text, rua = txtRua.Text, bairro = txtBairro.Text;

            //Verifica se todos os itens foram preenchidos antes de testar se são válidos
            // && cBoxStatus.SelectedIndex != -1
            if (txtNome.Text != "" || txtTelefone.Text != "" || txtCdCliente.Text != "" || txtCpf.Text != "" || txtRG.Text != "" || txtRG.Text != "" || txtCEP.Text != "" || txtCidade.Text != "" || txtBairro.Text != "" || txtRua.Text != "" || txtNum.Text != "" || txtComplemento.Text != "" || cBoxUFEndereco.SelectedIndex != -1 || cBoxUFRG.SelectedIndex != -1)
            {
                //Bloco de validação do usuário

                if (!cdClienteValido)
                {
                    txtCdCliente.BackColor = Color.LightPink;
                    txtCdCliente.ForeColor = Color.Red;
                    //Checa se já tem o asterisco do erro
                    if (txtCdCliente.Text.Contains('*'))
                        txtCdCliente.Text = "*" + txtCdCliente.Text;
                }
                else
                {
                    txtCdCliente.BackColor = Color.White;
                    txtCdCliente.ForeColor = Color.Black;
                }
                //Verifica se o nome é válido, sem caracteres e números
                if (!semNm(nome))
                {
                    txtNome.BackColor = Color.LightPink;
                    txtNome.ForeColor = Color.Red;
                    //Checa se já tem o asterisco do erro
                    if (txtNome.Text.Contains('*'))
                        txtNome.Text = "*" + txtNome.Text;
                }
                else
                {
                    txtNome.BackColor = Color.White;
                    txtNome.ForeColor = Color.Black;
                }

                //Verifica se o número é válido
                if (!nmTelValido())
                {
                    txtTelefone.BackColor = Color.LightPink;
                    txtTelefone.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtTelefone.Text = "*" + txtTelefone.Text;
                }
                else
                {
                    txtTelefone.BackColor = Color.White;
                    txtTelefone.ForeColor = Color.Black;
                }

                if (!validoCPF())
                {
                    txtCpf.BackColor = Color.LightPink;
                    txtCpf.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtCpf.Text = "*" + txtCpf.Text;
                }
                else
                {
                    txtCpf.BackColor = Color.White;
                    txtCpf.ForeColor = Color.Black;
                }

                if (!limCredValido)
                {
                    txtRG.BackColor = Color.LightPink;
                    txtRG.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtRG.Text = "*" + txtRG.Text;
                }
                else
                {
                    txtRG.BackColor = Color.White;
                    txtRG.ForeColor = Color.Black;
                }
                if (!validarRG())
                {
                    txtRG.BackColor = Color.LightPink;
                    txtRG.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtRG.Text = "*" + txtRG.Text;
                }
                else
                {
                    txtRG.BackColor = Color.White;
                    txtRG.ForeColor = Color.Black;
                }


                //Bloco de validação do endereço do usuário
                //Validação do CEP
                //if(){}
                if (!numResidenciaVal)
                {
                    txtNum.BackColor = Color.LightPink;
                    txtNum.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtNum.Text = "*" + txtNum.Text;
                }
                else
                {
                    txtNum.BackColor = Color.White;
                    txtNum.ForeColor = Color.Black;
                }
                if (!semNm(cidade))
                {
                    txtCidade.BackColor = Color.LightPink;
                    txtCidade.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtCidade.Text = "*" + txtCidade.Text;
                }
                else
                {
                    txtCidade.BackColor = Color.White;
                    txtCidade.ForeColor = Color.Black;
                }
                if (!semNm(bairro))
                {
                    txtBairro.BackColor = Color.LightPink;
                    txtBairro.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtBairro.Text = "*" + txtBairro.Text;
                }
                else
                {
                    txtBairro.BackColor = Color.White;
                    txtBairro.ForeColor = Color.Black;
                }
                if (!semNm(rua))
                {
                    txtRua.BackColor = Color.LightPink;
                    txtRua.ForeColor = Color.Red;
                    if (txtNome.Text.Contains('*'))
                        txtRua.Text = "*" + txtRua.Text;
                }
                else
                {
                    txtRua.BackColor = Color.White;
                    txtRua.ForeColor = Color.Black;
                }

                if (semNm(nome) && nmTelValido() && validoCPF() && cdClienteValido && limCredValido && numResidenciaVal && semNm(cidade) && semNm(bairro) && semNm(rua))
                {
                    if (salvarCliente())
                        reiniciarTela();
                }
            }
            else
            {
                MessageBox.Show("Todos os campos devem ser preenchidos", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnMinimizar_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        private void btnFechar_Click_1(object sender, EventArgs e)
        {
            this.Close();
        }

        private void btnFechar_Hover(object sender, EventArgs e)
        {
            BackColor = Color.FromArgb(78, 38, 102);
        }

        private void painelArrastar_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0xA1, 0x2, 0);
            }
        }

        private void btnFechar_MouseEnter(object sender, EventArgs e)
        {
            btnFechar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnFechar_MouseLeave(object sender, EventArgs e)
        {
            btnFechar.BackColor = Color.Transparent;
        }

        private void btnMinimizar_MouseEnter(object sender, EventArgs e)
        {
            btnMinimizar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnMinimizar_MouseLeave(object sender, EventArgs e)
        {
            btnMinimizar.BackColor = Color.Transparent;
        }

        private void btnApagar_Click(object sender, EventArgs e)
        {
            if (txtNome.Text != "" || txtTelefone.Text != "" || txtCdCliente.Text != "" || txtCpf.Text != "" || txtRG.Text != "" || txtRG.Text != "" || txtCEP.Text != "" && txtCidade.Text != "" || txtBairro.Text != "" || txtRua.Text != "" || txtNum.Text != "" || txtComplemento.Text != "" || cBoxUFEndereco.SelectedIndex != -1 || cBoxUFRG.SelectedIndex != -1)
            {
                btnApagarErros.Visible = true;
                btnApagarTudo.Visible = true;
            }
            else
            {
                MessageBox.Show("Não há campos para limpar", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void reiniciarTela()
        {
            txtNome.Clear();
            txtNome.Focus();
            txtCdCliente.Clear();
            txtTelefone.Clear();
            txtCpf.Clear();
            txtRG.Clear();
            cBoxUFRG.SelectedIndex = -1;
            txtRG.Clear();
            cBoxStatus.SelectedIndex = -1;
            txtCEP.Clear();
            cBoxUFEndereco.SelectedIndex = -1;
            txtCidade.Clear();
            txtRua.Clear();
            txtBairro.Clear();
            txtNum.Clear();
            txtComplemento.Clear();
            txtLimiteCredito.Clear();
            if (alterandoCliente)
                txtCdCliente.Text = codigoClienteConsultado.ToString();
        }

        private void btnExcluir_Click(object sender, EventArgs e)
        {
            txtNome.Enabled = false;
            txtTelefone.Enabled = false;
            txtCpf.Enabled = false;
            txtRG.Enabled = false;
            txtRG.Enabled = false;
            txtCdCliente.Enabled = false;
            cBoxUFRG.Enabled = false;
            cBoxStatus.Enabled = false;
            txtCEP.Enabled = false;
            txtCidade.Enabled = false;
            txtBairro.Enabled = false;
            cBoxUFEndereco.Enabled = false;
            txtRua.Enabled = false;
            txtNum.Enabled = false;
            txtComplemento.Enabled = false;

            DialogResult Apagar = MessageBox.Show("Deseja mesmo excluir esse cadastro?", "Exclusão de cadastro", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (Apagar == DialogResult.Yes)
            {
                excluirCliente();
            }
            else
            {
                MessageBox.Show("O cadastro não foi excluído", "Exclusão de cadastro", MessageBoxButtons.OK, MessageBoxIcon.Information);
                System.Media.SystemSounds.Hand.Play();
            }
        }

        private void btnConsultar_Click(object sender, EventArgs e)
        {
            codigoClienteConsultado = 0;
            alterandoCliente = false;
            btnAlterar.Enabled = false;
            btnExcluir.Enabled = false;
            txtLimiteCredito.Enabled = false;
            txtNome.Enabled = false;
            txtTelefone.Enabled = false;
            txtCpf.Enabled = false;
            txtRG.Enabled = false;
            txtRG.Enabled = false;
            txtCdCliente.Enabled = true;
            cBoxUFRG.Enabled = false;
            cBoxStatus.Enabled = false;
            txtCEP.Enabled = false;
            txtCidade.Enabled = false;
            txtBairro.Enabled = false;
            cBoxUFEndereco.Enabled = false;
            txtRua.Enabled = false;
            txtNum.Enabled = false;
            txtComplemento.Enabled = false;
            btnBuscar.Visible = true;
            btnSalvar.Enabled = false;

        }

        private void btnAlterar_Click(object sender, EventArgs e)
        {
            alterandoCliente = true;
            txtNome.Enabled = true;
            txtTelefone.Enabled = true;
            txtCpf.Enabled = true;
            txtRG.Enabled = true;
            txtRG.Enabled = true;
            txtCdCliente.Enabled = false;
            txtLimiteCredito.Enabled = true;
            cBoxUFRG.Enabled = true;
            cBoxStatus.Enabled = true;
            txtCEP.Enabled = true;
            txtCidade.Enabled = true;
            txtBairro.Enabled = true;
            cBoxUFEndereco.Enabled = true;
            txtRua.Enabled = true;
            txtNum.Enabled = true;
            txtComplemento.Enabled = true;
            btnBuscar.Visible = false;
            btnSalvar.Enabled = true;
        }

        private void btnNovo_Click(object sender, EventArgs e)
        {
            alterandoCliente = false;
            codigoClienteConsultado = 0;
            btnAlterar.Enabled = false;
            btnExcluir.Enabled = false;
            txtNome.Enabled = true;
            txtTelefone.Enabled = true;
            txtCpf.Enabled = true;
            txtRG.Enabled = true;
            txtLimiteCredito.Enabled = true;
            txtCdCliente.Enabled = true;
            cBoxUFRG.Enabled = true;
            cBoxStatus.Enabled = true;
            txtCEP.Enabled = true;
            txtCidade.Enabled = true;
            txtBairro.Enabled = true;
            cBoxUFEndereco.Enabled = true;
            txtRua.Enabled = true;
            txtNum.Enabled = true;
            txtComplemento.Enabled = true;
            btnBuscar.Visible = false;
            btnSalvar.Enabled = true;
            btnApagar.Enabled = true;
            reiniciarTela();
        }

        private void btnExcluir_MouseEnter(object sender, EventArgs e)
        {
            btnExcluir.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnExcluir_MouseLeave(object sender, EventArgs e)
        {
            btnExcluir.BackColor = Color.Transparent;
        }

        private void btnConsultar_MouseEnter(object sender, EventArgs e)
        {
            btnConsultar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnConsultar_MouseLeave(object sender, EventArgs e)
        {
            btnConsultar.BackColor = Color.Transparent;
        }

        private void btnAlterar_MouseEnter(object sender, EventArgs e)
        {
            btnAlterar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnAlterar_MouseLeave(object sender, EventArgs e)
        {
            btnAlterar.BackColor = Color.Transparent;
        }

        private void btnApagar_MouseEnter(object sender, EventArgs e)
        {
            btnApagar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnApagar_MouseLeave(object sender, EventArgs e)
        {
            btnApagar.BackColor = Color.Transparent;
        }

        private void btnNovo_MouseEnter(object sender, EventArgs e)
        {
            btnNovo.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnNovo_MouseLeave(object sender, EventArgs e)
        {
            btnNovo.BackColor = Color.Transparent;
        }

        private void btnSalvar_MouseEnter(object sender, EventArgs e)
        {
            btnSalvar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnSalvar_MouseLeave(object sender, EventArgs e)
        {
            btnSalvar.BackColor = Color.Transparent;
        }

        private void btnBuscar_MouseEnter(object sender, EventArgs e)
        {
            btnBuscar.BackColor = Color.FromArgb(122, 75, 150);
        }

        private void btnBuscar_MouseLeave(object sender, EventArgs e)
        {
            btnBuscar.BackColor = Color.Transparent;
        }

        private void painelArrastar_Paint(object sender, PaintEventArgs e)
        {

        }

        private void btnApagarTudo_Click(object sender, EventArgs e)
        {
            reiniciarTela();
            txtNome.Clear();
            txtNome.BackColor = Color.White;
            txtNome.ForeColor = Color.Black;
            txtTelefone.Clear();
            txtTelefone.BackColor = Color.White;
            txtTelefone.ForeColor = Color.Black;
            txtCpf.Clear();
            txtCpf.BackColor = Color.White;
            txtCpf.ForeColor = Color.Black;
            txtRG.Clear();
            txtRG.BackColor = Color.White;
            txtRG.ForeColor = Color.Black;
            txtRG.Clear();
            txtRG.BackColor = Color.White;
            txtRG.ForeColor = Color.Black;
            txtNum.Clear();
            txtNum.BackColor = Color.White;
            txtNum.ForeColor = Color.Black;
            txtCidade.Clear();
            txtCidade.BackColor = Color.White;
            txtCidade.ForeColor = Color.Black;
            txtBairro.Clear();
            txtBairro.BackColor = Color.White;
            txtBairro.ForeColor = Color.Black;
            txtRua.Clear();
            txtRua.BackColor = Color.White;
            txtRua.ForeColor = Color.Black;
            txtCEP.Clear();
            txtCEP.BackColor = Color.White;
            txtCEP.ForeColor = Color.Black;

            btnApagarTudo.Visible = false;
            btnApagarErros.Visible = false;
            btnApagarTudo.Visible = false;
            btnApagarErros.Visible = false;
        }

        private async void btnApagarErros_Click(object sender, EventArgs e)
        {
            bool limCredValido = double.TryParse(txtRG.Text, out double limCred);
            bool numResidenciaVal = int.TryParse(txtNum.Text, out int numResidencia);
            //Espera o resultado da consulta do cep para pegar se ele é real ou não
            bool enderecoValido = await validarCEP();
            string nome = txtNome.Text, cidade = txtCidade.Text, rua = txtRua.Text, bairro = txtBairro.Text;

            if (validarRG() && nmTelValido() && validoCPF() && semNm(nome) && enderecoValido && limCredValido && numResidenciaVal && semNm(cidade) && semNm(bairro) && semNm(rua))
            {
                MessageBox.Show("Não há erros para apagar", "Interface sem erros", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }

            if (!semNm(nome))
            {
                txtNome.Clear();
                txtNome.BackColor = Color.White;
                txtNome.ForeColor = Color.Black;
            }

            //Verifica se o número é válido
            if (!nmTelValido())
            {
                txtTelefone.Clear();
                txtTelefone.BackColor = Color.White;
                txtTelefone.ForeColor = Color.Black;
            }

            if (!validoCPF())
            {
                txtCpf.Clear();
                txtCpf.BackColor = Color.White;
                txtCpf.ForeColor = Color.Black;
            }

            if (!limCredValido)
            {
                txtRG.Clear();
                txtRG.BackColor = Color.White;
                txtRG.ForeColor = Color.Black;
            }
            if (!validarRG())
            {
                txtRG.Clear();
                txtRG.BackColor = Color.White;
                txtRG.ForeColor = Color.Black;
            }


            //Bloco de validação do endereço do usuário
            //Validação do CEP
            //if(){}
            if (!numResidenciaVal)
            {
                txtNum.Clear();
                txtNum.BackColor = Color.White;
                txtNum.ForeColor = Color.Black;
            }
            if (!semNm(cidade))
            {
                txtCidade.Clear();
                txtCidade.BackColor = Color.White;
                txtCidade.ForeColor = Color.Black;
            }
            if (!semNm(bairro))
            {
                txtBairro.Clear();
                txtBairro.BackColor = Color.White;
                txtBairro.ForeColor = Color.Black;
            }
            if (!semNm(rua))
            {
                txtRua.Clear();
                txtRua.BackColor = Color.White;
                txtRua.ForeColor = Color.Black;
            }
            if (!enderecoValido)
            {
                txtCEP.Clear();
                txtCEP.BackColor = Color.White;
                txtCEP.ForeColor = Color.Black;
            }

            btnApagarTudo.Visible = false;
            btnApagarErros.Visible = false;
        }

        private void btnBuscar_Click(object sender, EventArgs e)
        {
            buscarCliente();
        }
        private bool salvarCliente()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtNome.Text) || !txtTelefone.MaskCompleted ||
                    !txtRG.MaskCompleted || !txtCEP.MaskCompleted ||
                    string.IsNullOrWhiteSpace(cBoxUFRG.Text) || string.IsNullOrWhiteSpace(cBoxUFEndereco.Text) ||
                    cBoxStatus.SelectedIndex < 0 || string.IsNullOrWhiteSpace(txtCidade.Text) ||
                    string.IsNullOrWhiteSpace(txtBairro.Text) || string.IsNullOrWhiteSpace(txtRua.Text))
                    throw new Exception("Preencha todos os campos obrigatórios. O complemento é opcional.");
                if (!decimal.TryParse(txtLimiteCredito.Text, out decimal limite))
                    throw new Exception("Informe um limite de crédito válido.");

                string sql = alterandoCliente
                    ? @"UPDATE dbo.Cliente SET NomeCliente = @NomeCliente, Telefone = @Telefone,
                            CPF = @CPF, RG = @RG, UFRG = @UFRG, LimiteCredito = @LimiteCredito,
                            Status = @Status, CEP = @CEP, UFEndereco = @UFEndereco, Cidade = @Cidade,
                            Bairro = @Bairro, Rua = @Rua, Numero = @Numero, Complemento = @Complemento
                        WHERE CdCliente = @CdCliente"
                    : @"INSERT INTO dbo.Cliente (CdCliente, NomeCliente, Telefone, CPF, RG, UFRG,
                            LimiteCredito, Status, CEP, UFEndereco, Cidade, Bairro, Rua, Numero, Complemento)
                        VALUES (@CdCliente, @NomeCliente, @Telefone, @CPF, @RG, @UFRG, @LimiteCredito,
                            @Status, @CEP, @UFEndereco, @Cidade, @Bairro, @Rua, @Numero, @Complemento)";

                using (SqlConnection conn = new Conexao().conectar())
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value =
                        alterandoCliente ? codigoClienteConsultado : int.Parse(txtCdCliente.Text);
                    cmd.Parameters.Add("@NomeCliente", SqlDbType.VarChar, 50).Value = txtNome.Text.Trim();
                    cmd.Parameters.Add("@Telefone", SqlDbType.VarChar, 11).Value = txtTelefone.Text;
                    cmd.Parameters.Add("@CPF", SqlDbType.Char, 11).Value = txtCpf.Text;
                    cmd.Parameters.Add("@RG", SqlDbType.Char, 9).Value = txtRG.Text;
                    cmd.Parameters.Add("@UFRG", SqlDbType.Char, 2).Value = cBoxUFRG.Text;
                    SqlParameter parametroLimite = cmd.Parameters.Add("@LimiteCredito", SqlDbType.Decimal);
                    parametroLimite.Precision = 10;
                    parametroLimite.Scale = 2;
                    parametroLimite.Value = limite;
                    cmd.Parameters.Add("@Status", SqlDbType.VarChar, 10).Value = cBoxStatus.Text;
                    cmd.Parameters.Add("@CEP", SqlDbType.Char, 8).Value = txtCEP.Text;
                    cmd.Parameters.Add("@UFEndereco", SqlDbType.Char, 2).Value = cBoxUFEndereco.Text;
                    cmd.Parameters.Add("@Cidade", SqlDbType.VarChar, 30).Value = txtCidade.Text.Trim();
                    cmd.Parameters.Add("@Bairro", SqlDbType.VarChar, 30).Value = txtBairro.Text.Trim();
                    cmd.Parameters.Add("@Rua", SqlDbType.VarChar, 50).Value = txtRua.Text.Trim();
                    cmd.Parameters.Add("@Numero", SqlDbType.Int).Value = int.Parse(txtNum.Text);
                    cmd.Parameters.Add("@Complemento", SqlDbType.VarChar, 15).Value =
                        string.IsNullOrWhiteSpace(txtComplemento.Text) ? (object)DBNull.Value : txtComplemento.Text.Trim();
                    conn.Open();
                    if (cmd.ExecuteNonQuery() == 0)
                        throw new Exception("O cliente não foi encontrado para alteração.");
                }
                alterandoCliente = false;
                btnSalvar.Enabled = false;
                btnAlterar.Enabled = false;
                btnExcluir.Enabled = false;
                MessageBox.Show("Cliente salvo com sucesso!");
                return true;
            }
            catch (Exception ex)
            {
                mostrarErroBancoCliente(ex);
                return false;
            }
        }

        private void buscarCliente()
        {
            try
            {
                if (!int.TryParse(txtCdCliente.Text, out int codigo))
                    throw new Exception("Informe um código de cliente válido.");
                using (SqlConnection conn = new Conexao().conectar())
                using (SqlCommand cmd = new SqlCommand("SELECT * FROM dbo.Cliente WHERE CdCliente = @CdCliente", conn))
                {
                    cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value = codigo;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (!reader.Read())
                            throw new Exception("Cliente não encontrado.");
                        txtNome.Text = reader["NomeCliente"].ToString();
                        txtTelefone.Text = reader["Telefone"].ToString();
                        txtCpf.Text = reader["CPF"].ToString();
                        txtRG.Text = reader["RG"].ToString();
                        cBoxUFRG.SelectedItem = reader["UFRG"].ToString();
                        txtLimiteCredito.Text = Convert.ToDecimal(reader["LimiteCredito"]).ToString("0.00");
                        cBoxStatus.SelectedItem = reader["Status"].ToString();
                        txtCEP.Text = reader["CEP"].ToString();
                        cBoxUFEndereco.SelectedItem = reader["UFEndereco"].ToString();
                        txtCidade.Text = reader["Cidade"].ToString();
                        txtBairro.Text = reader["Bairro"].ToString();
                        txtRua.Text = reader["Rua"].ToString();
                        txtNum.Text = reader["Numero"].ToString();
                        txtComplemento.Text = reader["Complemento"].ToString();
                    }
                }
                codigoClienteConsultado = codigo;
                txtCdCliente.Enabled = false;
                btnBuscar.Visible = false;
                btnAlterar.Enabled = true;
                btnExcluir.Enabled = true;
            }
            catch (Exception ex)
            {
                mostrarErroBancoCliente(ex);
            }
        }

        private void excluirCliente()
        {
            try
            {
                using (SqlConnection conn = new Conexao().conectar())
                using (SqlCommand cmd = new SqlCommand("DELETE FROM dbo.Cliente WHERE CdCliente = @CdCliente", conn))
                {
                    cmd.Parameters.Add("@CdCliente", SqlDbType.Int).Value = codigoClienteConsultado;
                    conn.Open();
                    if (cmd.ExecuteNonQuery() == 0)
                        throw new Exception("Cliente não encontrado para exclusão.");
                }
                alterandoCliente = false;
                reiniciarTela();
                btnAlterar.Enabled = false;
                btnExcluir.Enabled = false;
                btnSalvar.Enabled = false;
                MessageBox.Show("Cliente excluído com sucesso!");
            }
            catch (Exception ex)
            {
                mostrarErroBancoCliente(ex);
            }
        }

        private void mostrarErroBancoCliente(Exception erro)
        {
            SqlException erroSql = erro as SqlException;
            string mensagem = erroSql != null && (erroSql.Number == 2601 || erroSql.Number == 2627)
                ? "Já existe um cliente com esse código ou CPF."
                : erroSql != null && erroSql.Number == 547
                    ? "Não é possível excluir este cliente porque existem compras vinculadas a ele."
                    : erro.Message;
            MessageBox.Show(mensagem, "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private bool validarRG()
        {
            string rg = txtRG.Text;
            if (rg != "000000000" && rg != "111111111" && rg != "222222222" && rg != "333333333" && rg != "444444444" && rg != "555555555" & rg != "666666666" && rg != "777777777" && rg != "888888888" & rg != "999999999")
                return true;
            else
                return false;
        }
        private bool nmTelValido()
        {
            string num = txtTelefone.Text;
            if (num != "00000000000" && num != "11111111111" && num != "22222222222" && num != "33333333333" && num != "44444444444" && num != "55555555555" & num != "66666666666" && num != "77777777777" && num != "88888888888" & num != "99999999999")
                return true;
            else
                return false;
        }
        private async Task<bool> validarCEP()
        {
            string cep = txtCEP.Text.Replace("-", "").Trim();
            //URL do via cep com o cep que o usuário passou
            string url = $"https://viacep.com.br/ws/{cep}/json/";
            //Um CEP não tem menos ou mais que 8 números
            if (cep.Length != 8)
            {
                return false;
            }
            try
            {
                //Declara o cliente
                using (HttpClient client = new HttpClient())
                {
                    //Requere o endereço
                    HttpResponseMessage resposta = await client.GetAsync(url);
                    //Requisição bem sucedida
                    if (resposta.IsSuccessStatusCode)
                    {
                        string jsonRespostas = await resposta.Content.ReadAsStringAsync();
                        //Separa a resposta pela vírgula cada parte vira uma parte do array
                        string[] endereco = jsonRespostas.Split(',');

                        foreach (string e in endereco)
                        {
                            //Encontra as partes, as limpam e mandam para seus respectivos campos
                            if (e.Contains("localidade"))
                            {
                                txtCidade.Text = e.Replace("localidade", "").Replace("\"", " ").Replace(":", " ").Trim();
                                txtCidade.Enabled = false;
                            }
                            else
                                txtCidade.Enabled = true;
                            if (e.Contains("bairro"))
                            {
                                txtBairro.Text = e.Replace("bairro", "").Replace("\"", " ").Replace(":", " ").Trim();
                                txtBairro.Enabled = false;
                            }
                            else
                                txtBairro.Enabled = true;
                            if (e.Contains("logradouro"))
                            {
                                txtRua.Text = e.Replace("logradouro", "").Replace("\"", " ").Replace(":", " ").Trim();
                                txtRua.Enabled = false;
                            }
                            else
                                txtRua.Enabled = true;
                            if (e.Contains("uf"))
                            {
                                string ufLimpa = e.Replace("uf", "").Replace(":", "").Replace("\"", "").Trim();
                                cBoxUFEndereco.SelectedItem = ufLimpa;
                                cBoxUFEndereco.Enabled = false;
                            }
                            else
                                cBoxUFEndereco.Enabled = true;
                        }
                    }
                }

                return true;
            }
            catch
            {
                return false;
            }
        }
        //Quando o usuário deixa o campo ele verifica se ele está certo
        private async void txtCEP_Leave(object sender, EventArgs e)
        {
            await validarCEP();
        }

        private void btnApagarTudo_MouseLeave(object sender, EventArgs e)
        {
           
        }

        private void btnApagarTudo_MouseEnter(object sender, EventArgs e)
        {
            
        }
    }
}
