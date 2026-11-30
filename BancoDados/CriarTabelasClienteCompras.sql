USE SistemaDeVendas;
GO

-- Complementa as tabelas Categoria e Produto que já existem no projeto.
IF OBJECT_ID(N'dbo.Cliente', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cliente (
        CdCliente INT PRIMARY KEY,
        NomeCliente VARCHAR(50) NOT NULL,
        Telefone VARCHAR(11) NOT NULL,
        CPF CHAR(11) NOT NULL UNIQUE,
        RG CHAR(9) NOT NULL,
        UFRG CHAR(2) NOT NULL,
        LimiteCredito DECIMAL(10,2) NOT NULL,
        Status VARCHAR(10) NOT NULL,
        CEP CHAR(8) NOT NULL,
        UFEndereco CHAR(2) NOT NULL,
        Cidade VARCHAR(30) NOT NULL,
        Bairro VARCHAR(30) NOT NULL,
        Rua VARCHAR(50) NOT NULL,
        Numero INT NOT NULL,
        Complemento VARCHAR(15) NULL
    );
END;
GO

-- Cada linha representa um produto no carrinho do cliente selecionado.
IF OBJECT_ID(N'dbo.Compra', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Compra (
        CdCliente INT NOT NULL,
        CdProduto INT NOT NULL,
        Quantidade INT NOT NULL CHECK (Quantidade > 0),
        ValorUnitario DECIMAL(10,2) NOT NULL,
        CONSTRAINT PK_Compra PRIMARY KEY (CdCliente, CdProduto),
        CONSTRAINT FK_Compra_Cliente FOREIGN KEY (CdCliente) REFERENCES dbo.Cliente(CdCliente),
        CONSTRAINT FK_Compra_Produto FOREIGN KEY (CdProduto) REFERENCES dbo.Produto(CdProduto)
    );
END;
GO
