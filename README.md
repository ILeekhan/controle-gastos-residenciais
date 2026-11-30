## 🛠️ Tecnologias e Ferramentas Utilizadas

<div style="display: flex; gap: 8px; flex-wrap: wrap; margin: 16px 0;">
  <!-- Backend -->
  <img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white" alt="C#">
  <img src="https://img.shields.io/badge/.NET-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET">
  <img src="https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" alt="SQLite">
  <img src="https://img.shields.io/badge/Entity%20Framework-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="EF Core">

  <!-- Frontend -->
  <img src="https://img.shields.io/badge/HTML5-E34F26?style=for-the-badge&logo=html5&logoColor=white" alt="HTML5">
  <img src="https://img.shields.io/badge/CSS3-1572B6?style=for-the-badge&logo=css3&logoColor=white" alt="CSS3">
  <img src="https://img.shields.io/badge/TypeScript-3178C6?style=for-the-badge&logo=typescript&logoColor=white" alt="TypeScript">
  <img src="https://img.shields.io/badge/React-20232A?style=for-the-badge&logo=react&logoColor=61DAFB" alt="React">
  <img src="https://img.shields.io/badge/Axios-5A29E4?style=for-the-badge&logo=axios&logoColor=white" alt="Axios">

  <!-- Ferramentas -->
  <img src="https://img.shields.io/badge/npm-CB3837?style=for-the-badge&logo=npm&logoColor=white" alt="npm">
  <img src="https://img.shields.io/badge/Git-F05032?style=for-the-badge&logo=git&logoColor=white" alt="Git">
  <img src="https://img.shields.io/badge/GitHub-181717?style=for-the-badge&logo=github&logoColor=white" alt="GitHub">
  <img src="https://img.shields.io/badge/VS%20Code-007ACC?style=for-the-badge&logo=visualstudiocode&logoColor=white" alt="VS Code">
</div>

# 📋 Desafio Técnico – Controle de Gastos Residenciais

## 🎯 Objetivo
Desenvolver um sistema para gerenciar pessoas e transações financeiras, seguindo todos os requisitos especificados no desafio técnico.

---

## 🚀 Funcionalidades Implementadas

### 🔐 Contas de Usuário e Login
- Cadastro com **nome completo, e-mail, senha, CPF, RG, telefone e data de nascimento**
- **Somente maiores de 18 anos** podem criar conta (validado no frontend e no backend)
- Validações: CPF (dígitos verificadores, único por conta), RG, telefone com DDD, e-mail único e senha forte
  (mín. 8 caracteres com maiúscula, minúscula, número e caractere especial)
- **Login com e-mail e senha** (senhas com hash PBKDF2 do ASP.NET Core Identity)
- **Login/cadastro com conta Google** e **conta Microsoft (Hotmail/Outlook/Live)** — no primeiro acesso o
  usuário completa CPF, RG, telefone e data de nascimento (com a mesma regra de +18)
- **Verificação em duas etapas (2FA)** com aplicativo autenticador (Google Authenticator, Microsoft Authenticator,
  Authy...) via QR Code, com **8 códigos de recuperação** de uso único
- **Foto de perfil** (JPG, PNG ou WEBP até 2 MB) no cadastro ou pelo perfil
- Perfil: editar nome/telefone/RG, alterar (ou definir) senha, ativar/desativar 2FA, excluir conta
- Segurança: JWT com expiração, bloqueio de 15 min após 5 tentativas erradas, limite de requisições por IP
  nos endpoints de autenticação, códigos 2FA não reutilizáveis, CORS restrito ao frontend
- Cada usuário enxerga **apenas as próprias pessoas e transações**

### 👤 Cadastro de Pessoas
- Criar, listar e excluir pessoas
- Dados: `Id` (automático), `Nome`, `Idade`
- Regra: ao excluir uma pessoa, todas as suas transações são removidas automaticamente

### 💸 Cadastro de Transações
- Criar e listar transações
- Dados: `Id` (automático), `Descrição`, `Valor`, `Tipo` (Receita/Despesa), `Pessoa`
- Regra de negócio:
  - A pessoa vinculada deve existir no cadastro
  - Pessoas menores de 18 anos **apenas podem registrar despesas**

### 📊 Consulta de Totais
- Exibe para cada pessoa: total de receitas, total de despesas e saldo (inclusive pessoas sem transações)
- Exibe o total geral consolidado de todas as pessoas

---

## 🛠️ Tecnologias Utilizadas
- **Back-end**: .NET 8, C#, ASP.NET Core Web API, Entity Framework Core, JWT
- **Banco de dados**: SQLite (desenvolvimento) / PostgreSQL ou SQL Server (preparado para produção)
- **Front-end**: React, TypeScript, Axios, MSAL (Microsoft), Google Identity Services, qrcode
- **Testes**: xUnit (backend) e Jest/Testing Library (frontend)
- **Arquitetura**: Separação em camadas (Controllers → Services → Models → Banco)

---

## 📁 Estrutura do Projeto
```
controle-gastos-residenciais/
├── Backend/                 # API e regras de negócio
│   ├── Controllers/         # Endpoints (Auth, Usuarios, Pessoas, Transacoes)
│   ├── Data/                # Contexto e configuração do banco
│   ├── Dtos/                # Contratos de entrada/saída da autenticação
│   ├── Migrations/          # Migrations do EF Core
│   ├── Models/              # Entidades (Usuario, Pessoa, Transacao)
│   ├── Services/            # Regras de negócio, tokens, 2FA, login social, fotos
│   ├── Utils/               # Validações (CPF, RG, telefone, idade) e TOTP
│   └── Program.cs
├── Backend.Tests/           # Testes automatizados do backend
├── frontend/                # Interface do usuário
│   ├── src/
│   │   ├── auth/            # Sessão, login Google/Microsoft
│   │   ├── components/      # Avatar, botões sociais, campos de cadastro
│   │   ├── pages/           # Login, Cadastro, 2FA, Painel, Perfil
│   │   ├── App.tsx
│   │   └── api.ts
│   └── package.json
└── README.md
```

---

## ▶️ Como Executar

### 1. Backend
```bash
cd Backend
dotnet restore
dotnet run
```
As migrations são aplicadas automaticamente ao iniciar (também é possível usar `dotnet ef database update`).

A API estará disponível em: http://localhost:5273 (Swagger em http://localhost:5273/swagger)

> Em produção, defina uma chave JWT própria (mínimo 32 caracteres) pela variável de ambiente `Jwt__Chave`
> ou no arquivo `Backend/appsettings.Local.json` (ignorado pelo Git). A chave de `appsettings.Development.json`
> serve apenas para desenvolvimento.

### 2. Frontend
```bash
cd frontend
npm install
npm start
```

Acesse em: http://localhost:3000

### 3. Testes
```bash
dotnet test ControleGastos.sln
cd frontend && npm test
```

---

## 🔑 Configurando login com Google e Microsoft (opcional)

Sem configuração, o sistema funciona normalmente com e-mail e senha (os botões sociais ficam ocultos).

**Google**
1. Em https://console.cloud.google.com → *APIs e serviços* → *Credenciais*, crie um **ID do cliente OAuth** do tipo
   *Aplicativo da Web*, com origem JavaScript autorizada `http://localhost:3000`.

**Microsoft (Hotmail/Outlook)**
1. Em https://entra.microsoft.com → *Registros de aplicativo* → *Novo registro*, escolha
   *Somente contas pessoais da Microsoft* (ou *qualquer diretório + contas pessoais*).
2. Em *Autenticação*, adicione a plataforma **SPA** com o URI de redirecionamento `http://localhost:3000/redirect.html`.

**Onde colocar os IDs**
- Frontend: copie `frontend/.env.example` para `frontend/.env.local` e preencha
  `REACT_APP_GOOGLE_CLIENT_ID` e `REACT_APP_MICROSOFT_CLIENT_ID`.
- Backend: preencha os mesmos valores em `Autenticacao:Google:ClientId` e `Autenticacao:Microsoft:ClientId`
  (em `Backend/appsettings.Local.json` ou variáveis `Autenticacao__Google__ClientId` etc.).
- Se usar contas corporativas Microsoft também, troque o tenant `consumers` por `common` nos dois lados.

---

## 🧾 Correções e manutenção aplicadas
- `tsconfig.json` usava `moduleResolution: "bundler"`, incompatível com o TypeScript 4.9 do projeto
- Teste padrão do frontend procurava o texto "learn react" e sempre falhava
- Totais por pessoa existiam na API mas não eram exibidos; pessoas sem transações não apareciam no total
- Erros de validação da API vinham em inglês ("One or more validation errors occurred") — agora em português
- Descrição vazia de transação era aceita; valores como `1.234,56` eram interpretados incorretamente
- Menores de 18 anos: o formulário agora já bloqueia a opção "Receita" (a API continua validando)
- CORS liberado para qualquer origem foi restringido ao frontend
- Pastas `bin/` e `obj/` estavam versionadas; agora estão no `.gitignore`
- `Backend.http` apontava para o endpoint de exemplo `weatherforecast`, inexistente

---

📌 Observações
Todas as regras de negócio foram validadas e implementadas
Código comentado e organizado para facilitar a leitura
Persistência dos dados garantida após fechar a aplicação
Estrutura preparada para expansão e troca de banco de dados
Dados cadastrados antes da criação do login (sem usuário dono) ficam preservados no banco, mas não aparecem para nenhuma conta
