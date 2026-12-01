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
- Cada usuário enxerga **apenas as próprias pessoas e transações**
- **Administrador geral** com painel de gestão de contas e auditoria (ver [🛡️ Administrador geral](#️-administrador-geral))
- Proteções de segurança detalhadas na seção [🛡️ Segurança da informação](#️-segurança-da-informação)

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

> Em produção, defina chaves próprias (mínimo 32 caracteres, aleatórias) pelas variáveis de ambiente
> `Jwt__Chave` e `Seguranca__ChavePesquisa`, ou no arquivo `Backend/appsettings.Local.json` (ignorado pelo Git).
> A API **se recusa a iniciar** fora de desenvolvimento se encontrar as chaves de exemplo.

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

## 🛡️ Administrador geral

O administrador gerencia as **contas** do sistema pelo botão **🛡️ Administração** (visível só para administradores):
- Ver totais (usuários, administradores, contas com 2FA, bloqueadas, pessoas e transações)
- Buscar contas por nome, e-mail ou CPF completo
- **Bloquear / desbloquear** (o bloqueio desconecta a pessoa na hora)
- **Tornar / remover administrador**
- **Resetar o 2FA** de quem perdeu o celular e os códigos de recuperação (confirme a identidade antes!)
- **Excluir** contas
- **Auditoria**: toda ação registra quem fez, o quê, em quem, quando e de qual IP

Regras de segurança:
- O painel **exige verificação em duas etapas** ativa na conta do administrador
- Um administrador não pode bloquear, rebaixar, resetar o 2FA ou excluir a si mesmo (evita o sistema ficar sem admin)
- Por privacidade (LGPD), o administrador **não vê** as pessoas e transações de outros usuários, e os CPFs aparecem mascarados
- O perfil é conferido no banco a cada requisição: rebaixar ou bloquear tem efeito imediato

### Criando o primeiro administrador
Por segurança, não existe botão nem rota no site para "virar administrador". O primeiro é criado no servidor:

1. Cadastre normalmente, pelo site, a conta que será administradora.
2. Pare a API (Ctrl+C) e, na pasta `Backend`, rode:
   ```bash
   dotnet run -- --promover-admin seu-email@exemplo.com
   ```
3. Inicie a API de novo (`dotnet run`), entre com essa conta e **ative a verificação em duas etapas** no perfil.

Os próximos administradores podem ser criados pelo próprio painel, no botão "Tornar admin".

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

## 🛡️ Segurança da informação

| Risco | Proteção aplicada |
|---|---|
| **Roubo de sessão por XSS** | O token de login fica em cookie `HttpOnly` + `SameSite=Strict` (+ `Secure` em HTTPS). O JavaScript da página não consegue lê-lo e nada é salvo no `localStorage`. |
| **Scripts injetados (XSS)** | Content Security Policy no frontend: só executa scripts do próprio site e do login do Google; só envia dados para a API, Google e Microsoft. React escapa todo conteúdo exibido. |
| **CSRF** (site malicioso agindo em seu nome) | Cookie `SameSite=Strict`, CORS restrito às origens do frontend e cabeçalho `X-Requested-With` obrigatório em toda requisição que altera dados. |
| **Vazamento do banco de dados** | CPF, RG, telefone e segredos do 2FA são **criptografados** (ASP.NET Data Protection, AES-256). A unicidade do CPF usa HMAC-SHA256, sem guardar o CPF em claro. Senhas com hash PBKDF2 (100 mil iterações) e códigos de recuperação com hash. |
| **Exposição de dados pessoais** | CPF e RG são devolvidos **mascarados** (`***.982.247-**`), respostas com `Cache-Control: no-store`, e o token não contém nome nem e-mail. |
| **Localização em fotos (EXIF/GPS)** | A foto é redesenhada no navegador e a API remove novamente os metadados (JPEG, PNG e WEBP). O arquivo é validado pela assinatura binária e só é entregue ao próprio usuário logado. |
| **Força bruta / abuso** | Bloqueio de 15 min após 5 erros (senha ou 2FA), 20 tentativas/min por IP nos endpoints de login e 300 requisições/min por IP no geral. |
| **Sessão roubada ou celular perdido** | "Sair de todos os dispositivos" e revogação automática de todas as sessões ao trocar a senha ou alterar o 2FA (versão de sessão validada a cada requisição). |
| **Descoberta de contas (enumeração)** | Mesma mensagem para e-mail inexistente e senha errada, e para e-mail ou CPF já cadastrados. |
| **Clickjacking e outros** | Cabeçalhos `X-Frame-Options: DENY`, `CSP frame-ancestors 'none'`, `X-Content-Type-Options`, `Referrer-Policy`, `Permissions-Policy` e `Cross-Origin-Resource-Policy`. HSTS e redirecionamento para HTTPS em produção. |
| **Uploads e requisições gigantes** | Corpo limitado a 3 MB (foto até 2 MB) e somente JPG, PNG ou WEBP. |
| **Vazamento de erros internos** | Erros inesperados retornam mensagem genérica, sem stack trace ou SQL. Swagger só em desenvolvimento. |
| **Segredos e dados no Git** | Banco de dados (`*.db`), chaves de criptografia, `appsettings.Local.json` e `.env.local` estão no `.gitignore`. |
| **Dependências vulneráveis** | `axios` atualizado (falhas de prototype pollution e header injection). `npm audit --omit=dev` e `dotnet list package --vulnerable` sem vulnerabilidades. |

### ⚠️ Checklist para produção
- **Faça backup da pasta `Backend/ChavesProtecao`** (ou da pasta configurada em `Seguranca:PastaChaves`). Sem ela, CPF, RG, telefone e 2FA **não podem ser lidos**. Guarde-a fora do servidor web e com acesso restrito.
- Defina `Jwt__Chave` e `Seguranca__ChavePesquisa` com valores longos e aleatórios. Nunca reutilize os de desenvolvimento.
- Publique **somente em HTTPS**. Ajuste `Cors:Origens` para o domínio real do frontend.
- Hospede frontend e API no **mesmo site** (ex.: `app.seudominio.com` e `api.seudominio.com`) para o cookie `SameSite=Strict` funcionar. Se forem domínios diferentes, use `Seguranca:CookieSameSite=None` (exige HTTPS).
- No servidor do frontend, envie os cabeçalhos HTTP `Content-Security-Policy` (com `frame-ancestors 'none'`), `X-Frame-Options: DENY` e `Strict-Transport-Security`. Meta tags não suportam esses itens.
- Atrás de proxy reverso (Nginx, IIS, Azure), configure `ForwardedHeaders` para o limite de requisições enxergar o IP real.
- As ferramentas de build do frontend (`react-scripts`) têm alertas no `npm audit` completo. Elas **não vão para o site publicado**; para eliminá-los, migre o projeto para Vite.

---

## 🧾 Correções e manutenção aplicadas
- `tsconfig.json` usava `moduleResolution: "bundler"`, incompatível com o TypeScript 4.9 do projeto
- Teste padrão do frontend procurava o texto "learn react" e sempre falhava
- Totais por pessoa existiam na API mas não eram exibidos; pessoas sem transações não apareciam no total
- Erros de validação da API vinham em inglês ("One or more validation errors occurred") — agora em português
- Descrição vazia de transação era aceita; valores como `1.234,56` eram interpretados incorretamente
- Menores de 18 anos: o formulário agora já bloqueia a opção "Receita" (a API continua validando)
- CORS liberado para qualquer origem foi restringido ao frontend
- Pastas `bin/` e `obj/` e o banco `ControleGastos.db` estavam versionados; agora estão no `.gitignore`
- `Backend.http` apontava para o endpoint de exemplo `weatherforecast`, inexistente

---

📌 Observações
Todas as regras de negócio foram validadas e implementadas
Código comentado e organizado para facilitar a leitura
Persistência dos dados garantida após fechar a aplicação
Estrutura preparada para expansão e troca de banco de dados
Dados cadastrados antes da criação do login (sem usuário dono) ficam preservados no banco, mas não aparecem para nenhuma conta
