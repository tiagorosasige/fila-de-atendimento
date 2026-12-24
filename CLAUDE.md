# CLAUDE.md

## Regras

- Trabalhe somente dentro desta pasta (`fila-de-atendimento`).
- Não altere nada em `App/VendaERP.Core/` (inclui `Security/`) nem o arquivo `App/GlobalData.cs`.
- Em `App/Program.cs`, não altere as linhas de `DBSettings`, `ConexoesPorLicenca`, `DBAccess` e `LicencaMiddleware`.
- Não abra o `appsettings.Local.json`. Cuidado com buscas que mostrem o conteúdo.
- O app já está rodando com `dotnet watch` na porta 5210. Não inicie outra instância.

## Estrutura

- `App/`: ASP.NET Core (.NET 8) com as telas Razor no modelo do Venda ERP e acesso ao MongoDB por `DBAccess`.
- `front/`: Angular, que cuida das telas.

## Integração

- O Razor abre a página (`FilaAtendimentoController` e `Views/FilaAtendimento/Index.cshtml`), dentro do `_Layout.cshtml`, e o Angular desenha a tela em `<app-root>`.
- `npm run build` (em `front/`) grava em `App/wwwroot/front`, com nomes fixos (`main.min.js`, `styles.css`). Não edite esses arquivos à mão.
- Para recompilar a cada alteração: `npm run watch`.
- O Angular usa o JSON de `App/Controllers/FilaController.cs` (`/api/fila/...`).
- Todo POST precisa do código antifalsificação. Tela que envia inclui `<partial name="_EnvioDoAngular" />` antes do `main.min.js`.
- Fora do modo de exemplo, as senhas ficam na coleção `FilaSenha` do banco do ERP, via `DBAccess`. Regras em `App/Models/FilaDeSenhas.cs`.
- Numeração recomeça todo dia. Senha repetida é barrada pelo `_id`; um atendimento por guichê, por índice único.
- Em desenvolvimento com `DADOS_DE_EXEMPLO=1`, a fila fica só na memória (`App/Models/FilaEmMemoria.cs`) e não toca no banco. Fora disso, sempre o banco do ERP.
- A rota padrão (`/`) abre a tela do atendente. `/Retirar` é a tela de retirar senha.
- Visual: claro, azul `#2459C4` e letras grandes.
- As telas consultam o App a cada 1 s (2 s na retirada). Sem resposta, mostram o aviso (ront/src/app/aviso.ts) e continuam tentando.
- Identidade: a senha é um bilhete de papel com picote (SVG). Cores por serviço: Atendimento `#2459C4`, Caixa `#1F7A45`, Preferencial `#B35309`. Fonte Inter (`front/public/fontes`). Aplicada em `/Retirar` e na tela do atendente (atalhos: Espaço chama, R repete, E encerra). Também no `/Painel`, que precisa caber sem cortes em 1366×768 e 1920×1080.
- Horário sempre de Brasília (`App/Models/Brasilia.cs`; no Angular, `FUSO`). Instantes gravados em UTC.
- Tempo de espera = da retirada à primeira chamada (`AtendidaEm`); chamar de novo não muda.
- `/Resumo` mostra o dia em SVG: pilhas de bilhetes por hora, relógio da espera média e balcão por guichê. Cabe em uma tela no computador.
- Testes (sem banco): `dotnet test Testes`. Cobrem a fila em memória; a gravação no MongoDB não tem teste.
