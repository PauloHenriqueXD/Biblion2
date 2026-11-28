# 📚 Biblion

Sistema desktop de **gestão para bibliotecas e livrarias** desenvolvido em **C# / Windows Forms (.NET Framework 4.8)** com banco de dados **SQLite**.

Cuida do acervo e dos empréstimos (biblioteca) e também das vendas, do estoque, das consignações e do financeiro (livraria).

> Projeto elaborado para aprendizagem. Sem fins lucrativos ou intenção de venda.

---

## ✨ Funcionalidades

### Cadastros
| Módulo | O que faz |
|---|---|
| 🔐 **Login** | Somente usuários *Ativos*, limite de 3 tentativas, senhas com *hash* PBKDF2 e nível de acesso |
| 👤 **Usuários** | Cadastro com foto e nível de acesso (Básico, Gerente, Master) |
| 🧑‍🤝‍🧑 **Clientes** | Documento, contato, data de nascimento, endereço com UF/cidade |
| 📖 **Livros** | ISBN, autores, editora, páginas, categoria, idioma e capa. O botão **Buscar** preenche tudo pelo ISBN (BrasilAPI / Google Books), inclusive a capa |
| 🏷️ **Exemplares** | Cada cópia física do livro, com código próprio (`LIV0001-001`) e situação: disponível, emprestado, manutenção ou baixado. Também gera vários exemplares de uma vez |
| 🏭 **Fornecedores / Editoras** | CNPJ/CPF, contato, cidade e status |
| 🗺️ **Estados / 🏙️ Cidades** | Cadastro manual ou importação pela API do IBGE |

### Movimentações
| Módulo | O que faz |
|---|---|
| 📕 **Empréstimos** (F2) | Empréstimo por exemplar, prazo padrão configurável, **renovação**, **devolução** e **multa por atraso** (gera conta a receber). Atrasados aparecem em vermelho |
| 🔖 **Reservas** (F3) | Fila de espera por livro. Na devolução, o primeiro da fila passa a "Disponível p/ retirada" e o sistema mostra quem avisar |
| 🛒 **Vendas / PDV** (F4) | Itens, desconto, forma de pagamento (dinheiro, Pix, cartões, a prazo), baixa do estoque, **recibo** com impressão e cancelamento com estorno |
| 📦 **Estoque** (F5) | Saldo por livro calculado pelos movimentos, preço de venda, estoque mínimo, entrada de compra (com conta a pagar), saída avulsa e **inventário** |
| 🤝 **Consignações** | Envio para parceiros, vendidos/devolvidos, comissão. Integrada ao estoque, e o acerto gera a conta a receber |
| 💰 **Financeiro** (F6) | Contas a pagar e a receber: baixa, estorno, cancelamento, vencidas em vermelho e totais em aberto. Recebe lançamentos automáticos de multas, vendas a prazo, compras e consignações |

### Gestão
| Módulo | O que faz |
|---|---|
| 🏠 **Painel inicial** | Quadros com atrasos, reservas para retirada, vendas do dia/mês, contas a receber/pagar, estoque baixo, consignações vencidas e acervo. Clique em um quadro para abrir a tela |
| 📊 **Relatórios** | 13 relatórios com filtro de período e **exportação para CSV/Excel**: atrasos, clientes com pendências, mais emprestados, mais vendidos, vendas por dia e por forma de pagamento, estoque baixo e posição do estoque, consignações vencidas, contas em aberto, fluxo de caixa, reservas e log de auditoria |
| 🕵️ **Auditoria** | Registra quem incluiu, alterou, excluiu, emprestou, vendeu, deu baixa etc., e quando |
| 💾 **Backup** | Backup automático diário ao abrir o sistema (guarda os N últimos), backup manual e **restauração** (com cópia de segurança antes) |
| ⚙️ **Configurações** | Prazo do empréstimo, multa por dia, máximo de renovações e de empréstimos por cliente, bloqueio de clientes em atraso, estoque negativo e backup |

### Níveis de acesso
| Nível | Acesso |
|---|---|
| 0 - Básico | Cadastros e movimentações do dia a dia |
| 1 - Gerente | + Financeiro e Relatórios |
| 2 - Master | + Usuários, Configurações e Backup/Restauração |

## 📏 Regras de negócio

- **Empréstimo:** só exemplares *disponíveis* e clientes *ativos*. Há um limite de empréstimos simultâneos por cliente. Com o bloqueio ligado, cliente com atraso ou multa em aberto não pega livro novo.
- **Reserva:** quando o livro tem fila e o exemplar vai para outro cliente, o sistema avisa e pede confirmação. Ao emprestar para quem reservou, a reserva é concluída.
- **Renovação:** não é permitida se o empréstimo está atrasado, se atingiu o limite de renovações ou se há outros clientes na fila do livro.
- **Devolução:** multa = dias de atraso × multa por dia. Um exemplar devolvido danificado vai para *manutenção* e não libera a fila.
- **Estoque:** o saldo é sempre a soma dos movimentos (o histórico nunca se perde). Vendas e consignações não deixam o saldo ficar negativo, a menos que isso seja liberado nas Configurações.
  > Para quem já usava o sistema: lance o saldo inicial dos livros em **Estoque → Inventário** antes de vender ou consignar.
- **Financeiro:** lançamentos automáticos não podem ser excluídos (use *Cancelar*). Para cancelar uma venda ou alterar uma consignação já recebida, é preciso estornar o recebimento antes.

## 🔒 Segurança

- As senhas são guardadas com **PBKDF2-SHA256** (100 mil iterações e *salt* aleatório). Senhas antigas, em texto puro, são convertidas automaticamente no primeiro login de cada usuário.
- Ao alterar um usuário, deixar o campo senha em branco mantém a senha atual.
- Todas as consultas usam parâmetros, o que protege contra SQL Injection.
- O log de auditoria fica na tabela `tbauditoria` e pode ser consultado em **Relatórios**.

## 🛠️ Tecnologias

- **C#** / **Windows Forms** / **.NET Framework 4.8**
- **SQLite** via [`System.Data.SQLite`](https://system.data.sqlite.org/) 1.0.119 (incluindo a API de *backup online*)
- **Newtonsoft.Json** 13.0.3
- APIs públicas: [IBGE Localidades](https://servicodados.ibge.gov.br/api/docs/localidades), [BrasilAPI ISBN](https://brasilapi.com.br/docs#tag/ISBN) e [Google Books](https://developers.google.com/books)

## 📁 Estrutura do projeto

```
Biblion/
├── Apresentacao/
│   ├── Base/
│   │   ├── F_CadastroBase.cs   → tela base dos cadastros novos (filtros, barra, abas Lista/Dados, Gravar/Cancelar)
│   │   ├── F_Dialogo.cs        → diálogo montado por código (entrada de estoque, devolução, baixa...)
│   │   └── Ui.cs               → utilitários de tela (combos, mensagens, grid, exportação CSV)
│   ├── Form1.cs / Principal.cs → login e menu principal com o painel
│   ├── F_Usuarios, F_Clientes, F_Livros, F_Estados, F_Cidades, F_ImportaCidades
│   ├── F_Exemplares, F_Fornecedores
│   ├── F_Emprestimos, F_Reservas, F_Vendas, F_Estoque, F_Consignacoes, F_Financeiro
│   └── F_Relatorios, F_Configuracoes
├── DAL/
│   ├── Banco.cs        → acesso a dados com parâmetros e transações
│   ├── Esquema.cs      → cria/atualiza as tabelas e guarda as configurações
│   └── Conexao.cs, LoginDaoComandos.cs
├── Entities/           → entidades e utilitários globais
├── Services/           → regras de negócio (controllers), ISBN, backup e segurança
└── bd/
    ├── bd_biblion.db   → banco de dados SQLite
    └── backup/         → backups (fora do Git)
```

## 🗄️ Banco de dados

O banco `bd/bd_biblion.db` acompanha o projeto. **As tabelas novas são criadas automaticamente ao abrir o sistema**, por isso bancos antigos continuam funcionando sem rodar nenhum script.

| Tabelas | |
|---|---|
| Cadastros | `tbusuarios` · `tbcliente` · `tblivros` · `tbexemplares` · `tbfornecedores` · `tbestados` · `tbcidades` |
| Movimentações | `tbemprestimos` · `tbreservas` · `tbvendas` · `tbvenda_itens` · `tbestoque_movimentos` · `tbconsignacoes` · `tbconsignacao_itens` · `tbfinanceiro` |
| Sistema | `tbconfiguracoes` · `tbauditoria` |

As datas são gravadas em ISO (`yyyy-MM-dd`) e não dependem da configuração regional do Windows.

O sistema procura a pasta `bd` a partir da pasta do executável, subindo os diretórios (por isso, ao rodar pelo Visual Studio, é usado o banco da raiz do projeto). Para distribuir o programa, basta colocar a pasta `bd` ao lado do `Biblion.exe`. As imagens são copiadas para a pasta `img`, também ao lado do executável.

## ▶️ Como executar

1. Tenha o **Visual Studio** (2019 ou superior) com a carga de trabalho **Desenvolvimento para desktop com .NET**.
2. Clone o repositório:
   ```bash
   git clone https://github.com/PauloHenriqueXD/Biblion2.git
   ```
3. Abra o arquivo `Biblion.sln`, compile e execute (**F5**). Os pacotes NuGet são restaurados automaticamente.
4. Faça login com um usuário cadastrado na tabela `tbusuarios`.

## 🚀 Fluxo rápido

1. **Livros** → cadastre, ou digite o ISBN e clique em **Buscar**.
2. **Exemplares** → *Gerar vários* para criar as cópias da biblioteca.
3. **Empréstimos** → *Incluir*, escolha o cliente e o exemplar, depois use *Devolver* ou *Renovar*.
4. **Estoque** → *Entrada* para lançar a compra, que pode gerar a conta a pagar.
5. **Vendas** → *Incluir*, adicione os livros e grave. O recibo sai na hora.
6. **Financeiro** → *Baixar* as contas pagas e recebidas.
7. **Relatórios** → escolha o relatório e o período e exporte para o Excel.

## 👨‍💻 Autor

Desenvolvido por **Paulo Henrique** — [@PauloHenriqueXD](https://github.com/PauloHenriqueXD)
