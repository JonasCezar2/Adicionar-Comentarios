# Fish Impress — Sistema de Comentários

## Descrição

Implementação de um sistema de comentários no Fish Impress, permitindo que usuários compartilhem opiniões sobre projetos publicados na plataforma.

O sistema utiliza regras de autorização diferentes para projetos gratuitos e pagos, garantindo que somente usuários que tenham realizado o download ou uma compra aprovada possam comentar.

## Funcionalidades implementadas

### 1. Sistema de comentários
- Publicação de comentários nos projetos.
- Identificação do autor de cada comentário.
- Exibição da data e horário da publicação.
- Associação dos comentários aos respectivos projetos e usuários.
- Limite de 3 a 1.000 caracteres por comentário.
- Exibição dos comentários mais recentes primeiro.

### 2. Controle de autorização

**Projetos gratuitos:**
- O usuário precisa baixar o modelo 3D para obter autorização para comentar.
- O download é registrado automaticamente quando o usuário está autenticado.

**Projetos pagos:**
- O usuário precisa ter realizado a compra.
- Somente pagamentos com status aprovado (`approved`) autorizam a publicação.

### 3. Visualização e download de modelos 3D
- Separação entre visualização e download do modelo.
- A visualização 3D não registra um download.
- O download utiliza uma rota específica que registra o usuário.
- O registro evita downloads duplicados do mesmo projeto pelo mesmo usuário.

### 4. Segurança
- Validação de autenticação.
- Validação de token antifalsificação (Antiforgery).
- Verificação de autorização no servidor.
- Impedimento de comentários em projetos inexistentes ou arquivados.
- Validação do tamanho do conteúdo dos comentários.

## Arquivos modificados

- `backend/Models/Models.cs`
- `backend/Features/FeatureRoutes.cs`
- `backend/Features/ProjectModelRoutes.cs`
- `Program.cs`
- `backend/Pages/Pages.cs`
- `frontend/src/scripts/project-modal.js`
- `frontend/src/styles/site.css`

## Banco de dados

Foram adicionadas duas entidades:

- `ProjectComment`: armazena o conteúdo, autor, projeto e data do comentário.
- `ProjectDownload`: registra os downloads realizados pelos usuários.

Também foram configurados os relacionamentos e índices necessários no Entity Framework Core.

**Observação:** ainda é necessário gerar e aplicar a migration correspondente para criar as novas estruturas no banco de dados.

## Objetivo

Melhorar a interação entre os usuários do Fish Impress, permitindo avaliações e troca de experiências sobre os projetos publicados, mantendo o controle de acesso baseado em compras e downloads.