# Fila de atendimento no Venda ERP

Fila com senha, guichê e painel na TV, que roda dentro do Venda ERP. Feita em ASP.NET Razor, C#, Angular, SVG e MongoDB, a partir do modelo oficial de telas customizadas.

**Veja o projeto sendo feito, do código ao app no ar:** https://youtu.be/02mEMu_vt5U

![Painel da TV com a senha chamada e o guichê](docs/3-tv.png)

## O que ele faz

- **Totem** (`/Retirar`): a pessoa toca no serviço, e a senha sai como um bilhete, com o tempo de espera.
- **Guichê** (`/`): o atendente escolhe o lugar no balcão, vê a fila e chama, rechama ou encerra. Também pelo teclado: Espaço, R e E.
- **Painel da TV** (`/Painel`): a senha em tela cheia, na cor do serviço, com a seta para o guichê e um som.
- **Resumo do dia** (`/Resumo`): atendimentos por hora, espera média e total de cada guichê.

![Totem para retirar a senha](docs/1-totem.png)

![Tela do guichê, com a fila e os botões](docs/2-guiche.png)

![Resumo do dia](docs/4-resumo.png)

A numeração recomeça todo dia, no horário de Brasília. O aplicativo grava as senhas em uma coleção própria (`FilaSenha`), o último número de cada tipo em outra (`FilaContador`), e um índice único impede duas senhas iguais no mesmo dia.

## Os pedidos feitos ao Claude

Estão todos em [PROMPTS.md](PROMPTS.md), com data, hora e o texto inteiro.
## Não altere a conexão com o banco

Deixe como estão:

- a pasta `App/VendaERP.Core`, incluindo `Security/`
- o arquivo `App/GlobalData.cs`, que o painel troca no envio
- as linhas do `App/Program.cs` que registram `DBSettings`, `ConexoesPorLicenca`, `DBAccess` e `LicencaMiddleware`

Dentro do ERP, o aplicativo recebe a conexão da licença de quem abriu, e cada cliente usa a própria base. Se você mudar esses trechos, o aplicativo não grava.

## Ver com dados de exemplo

Não precisa de banco de dados. Instale o SDK do .NET 8 ou mais novo e rode:

```powershell
$env:DADOS_DE_EXEMPLO = '1'
dotnet watch --project App
```

Se você só tem uma versão mais nova do .NET, rode antes `$env:DOTNET_ROLL_FORWARD = 'Major'`.

O Razor abre a página, e o Angular desenha a tela. Para mudar a tela, edite a pasta `front` e gere de novo (precisa do Node.js):

```powershell
cd front
npm install
npm run build
```

O resultado vai para `App/wwwroot/front`.
## Ligar na sua conta de teste

1. Copie `App/appsettings.Local.exemplo.json` para `App/appsettings.Local.json` e preencha com os dados da sua **conta de teste**, que você cria no Painel do Parceiro.
2. Rode sem a variável `DADOS_DE_EXEMPLO`.

O git já ignora o `appsettings.Local.json`. Ele fica só no seu computador: não envie para o GitHub e não inclua no .zip do projeto.

## Testes

Não precisam de banco de dados, mas precisam do SDK do .NET 10:

```powershell
dotnet test Testes
```

## Onde está cada coisa

| Pasta ou arquivo | Conteúdo |
|---|---|
| `front/src/app` | Telas em Angular: guichê, totem, painel da TV e resumo |
| `App/Views` | Páginas Razor que abrem o Angular |
| `App/Controllers/FilaController.cs` | Rotas da fila, em `api/fila` |
| `App/Models` | Regras da fila, gravação no banco, resumo do dia e dados de exemplo |
| `App/VendaERP.Core` | Parte do modelo oficial, não altere |
| `Testes` | Testes das regras |

O primeiro commit é o modelo oficial e o segundo é a fila. A diferença entre os dois mostra tudo o que foi programado.

## Colocar no ar

1. No Painel do Parceiro, abra **Marketplace, Projetos** e crie o projeto. O nome só aceita letras, sem acento.
2. Envie o código em um arquivo `.zip` que leve só a pasta `App`, dentro de uma pasta com o nome do projeto, sem `bin`, `obj` e `appsettings.Local.json`. As outras pastas do repositório ficam de fora: a análise reprova o envio com outro arquivo de projeto além do `App.csproj`.
3. Cadastre o aplicativo, com preço, descrição, imagens e lugar no menu.
4. Aguarde a homologação, que leva até 24 horas.
5. Inclua o aplicativo no plano e marque na licença do cliente.

Quer criar o seu? https://devs.vendaerp.com.br

Todos os dados das imagens são fictícios.
