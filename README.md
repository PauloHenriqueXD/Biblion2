# 📚 Biblion

Sistema desktop de **gerenciamento de biblioteca** desenvolvido em **C# / Windows Forms (.NET Framework 4.8)** com banco de dados **SQLite**.

> Projeto elaborado para aprendizagem. Sem fins lucrativos ou intenção de venda.

---

## ✨ Funcionalidades

| Módulo | O que faz |
|---|---|
| 🔐 **Login** | Autenticação de usuários (somente usuários *Ativos*), limite de 3 tentativas e nível de acesso |
| 👤 **Usuários** | Cadastro, alteração, exclusão e filtro de usuários, com foto de perfil |
| 🧑‍🤝‍🧑 **Clientes** | Cadastro completo (documento, contato, data de nascimento, endereço com UF/cidade) |
| 📖 **Livros** | Cadastro de livros (ISBN, título, autores, editora, data de publicação, páginas, categoria, idioma) com imagem de capa |
| 🗺️ **Estados** | Cadastro manual ou **importação automática pela API do IBGE** |
| 🏙️ **Cidades** | Cadastro manual ou **importação dos municípios por estado pela API do IBGE**, com barra de progresso |
| 📦 **Consignações** | Envio de livros em consignação para clientes/parceiros: controle de vendidos, devolvidos e pendentes, comissão e cálculo do valor a receber no acerto |

Recursos comuns às telas de cadastro:

- Grid com navegação (primeiro / anterior / próximo / último) e atalhos pelas setas do teclado
- Filtro por texto e por status (Ativo, Bloqueado, Cancelado, Todos)
- Abas **Lista** e **Dados**, com habilitação automática dos botões conforme a ação (inclusão/alteração)

## 🛠️ Tecnologias

- **C#** / **Windows Forms**
- **.NET Framework 4.8**
- **SQLite** via [`System.Data.SQLite`](https://system.data.sqlite.org/) 1.0.119
- **Newtonsoft.Json** 13.0.3 (leitura da API do IBGE)
- [API de Localidades do IBGE](https://servicodados.ibge.gov.br/api/docs/localidades)

## 📁 Estrutura do projeto

```
Biblion/
├── Apresentacao/   # Formulários (telas) do sistema
│   ├── Form1.cs            → Tela de login
│   ├── Principal.cs        → Menu principal
│   ├── F_Usuarios.cs       → Cadastro de usuários
│   ├── F_Clientes.cs       → Cadastro de clientes
│   ├── F_Livros.cs         → Cadastro de livros
│   ├── F_Estados.cs        → Cadastro / importação de estados
│   ├── F_Cidades.cs        → Cadastro de cidades
│   ├── F_ImportaCidades.cs → Importação de cidades do IBGE
│   └── F_Consignacoes.cs   → Consignação de livros (menu Movimentações)
├── DAL/            # Acesso a dados (conexão SQLite e comandos de login)
├── Entities/       # Entidades (Usuarios, Clientes, Livros, Estados, Cidades) e utilitários globais
├── Modelo/         # Regras da tela de login
├── Services/       # Controllers (CRUD) e serviços de integração com a API do IBGE
├── Resources/      # Ícones e imagens da interface
└── bd/
    └── bd_biblion.db       → Banco de dados SQLite
```

## 🗄️ Banco de dados

O banco `bd/bd_biblion.db` já acompanha o projeto, com as tabelas:

`tbusuarios` · `tbcliente` · `tblivros` · `tbestados` · `tbcidades` · `tbconsignacoes` · `tbconsignacao_itens`

> As tabelas de consignação são criadas automaticamente na primeira vez que a tela é aberta, então bancos antigos continuam funcionando.

O sistema localiza o banco automaticamente: ele procura a pasta `bd` a partir da pasta do executável, subindo os diretórios (por isso, ao rodar pelo Visual Studio, é usado o banco da raiz do projeto). Para distribuir o programa, basta colocar a pasta `bd` ao lado do `Biblion.exe`.

As imagens (fotos de usuários e capas de livros) são copiadas para a pasta `img` ao lado do executável.

## ▶️ Como executar

1. Tenha o **Visual Studio** (2019 ou superior) com a carga de trabalho **Desenvolvimento para desktop com .NET**.
2. Clone o repositório:
   ```bash
   git clone https://github.com/PauloHenriqueXD/Biblion2.git
   ```
3. Abra o arquivo `Biblion.sln`.
4. Restaure os pacotes NuGet (o Visual Studio faz isso automaticamente ao compilar).
5. Compile e execute (**F5**).
6. Faça login com um usuário cadastrado na tabela `tbusuarios`.

## 📦 Como funciona a consignação

1. Em **Movimentações → Consignações**, clique em **Incluir** e escolha o cliente/parceiro, as datas e a comissão.
2. Adicione os livros com a quantidade e o valor unitário.
3. Conforme o parceiro vende, altere a consignação e informe os **vendidos** e **devolvidos** de cada livro.
4. No acerto, o botão **Devolver pendentes** marca como devolvido tudo o que não foi vendido; depois mude o status para **Finalizada**.
5. O rodapé mostra o resumo: total consignado, vendido, comissão e **valor a receber**.

Regras: vendidos + devolvidos não podem passar do que foi enviado, e a consignação só pode ser finalizada sem livros pendentes.

## 🚧 Próximos passos

- [ ] Módulo de empréstimos e devoluções
- [ ] Relatórios
- [ ] Armazenar senhas com *hash* (hoje são salvas em texto puro)
- [ ] Restringir as telas pelo nível de acesso do usuário

## 👨‍💻 Autor

Desenvolvido por **Paulo Henrique** — [@PauloHenriqueXD](https://github.com/PauloHenriqueXD)
