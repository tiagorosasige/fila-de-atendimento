# Pedidos feitos ao Claude

Cada pedido digitado no VS Code para criar este projeto, na ordem, com a data e a hora do envio e o texto inteiro.

## Pedido 1, 19/12/2026 às 07:05:44

Leia a pasta fila-de-atendimento. Ela tem o modelo de telas do Venda ERP e, em front, um Angular novo. Me explique em poucas linhas como os dois vão trabalhar juntos. Ainda não programe.

## Pedido 2, 19/12/2026 às 07:06:49

Crie um CLAUDE.md com as regras. Trabalhe só nesta pasta. Não altere a pasta VendaERP.Core, nem as linhas DBSettings e DBAccess do Program.cs. Não abra o appsettings.json. O app já roda com dotnet watch na porta 5210, então não inicie outro.

## Pedido 3, 19/12/2026 às 07:07:31

Agora ligue o Angular ao Razor. O Razor abre a página, e o Angular cuida da tela. O build do Angular vai para App/wwwroot/front, com nomes fixos. Comece só com o título, Fila de Atendimento, e tire do topo e do menu os exemplos do modelo.

## Pedido 4, 19/12/2026 às 07:10:40

Crie a tela do atendente, que abre direto quando o app inicia. Ela mostra quem está esperando, e tem botões para chamar a próxima senha, chamar de novo e encerrar. Use dados de exemplo por enquanto. Quero visual claro, azul #2459C4 e letras grandes.

## Pedido 5, 19/12/2026 às 07:13:21

Crie o painel da TV, em /Painel. A senha chamada aparece bem grande, com o guichê e as quatro últimas. Quando mudar, faça uma animação em SVG e toque um som curto.

## Pedido 6, 19/12/2026 às 07:16:06

Crie a tela de retirar senha, em /Retirar. A pessoa escolhe Atendimento, Caixa ou Preferencial, e recebe a senha com o tempo estimado de espera, em um relógio feito em SVG.

## Pedido 7, 19/12/2026 às 07:18:35

Agora grave as senhas no banco do ERP, em uma coleção própria, usando o DBAccess. A numeração recomeça todo dia. Cada atendente escolhe o seu guichê. Duas pessoas nunca recebem a mesma senha, e dois guichês nunca chamam a mesma. Os dados de exemplo ficam só em desenvolvimento, com DADOS_DE_EXEMPLO=1.

## Pedido 8, 19/12/2026 às 07:21:49

Não precisa baixar o MongoDB. Em desenvolvimento, com DADOS_DE_EXEMPLO=1, use dados de exemplo só na memória, sem tocar no banco. Fora disso, use sempre o banco do ERP. O app já está rodando com essa opção ligada.

## Pedido 9, 19/12/2026 às 07:23:29

Faça as três telas conversarem sozinhas. Quando o guichê chama, o painel da TV muda em até 2 segundos, sem recarregar. Se a internet cair, avise na tela e continue tentando.

## Pedido 10, 19/12/2026 às 07:28:25

Funciona, mas o visual está simples demais. Quero uma identidade própria: a senha é um bilhete de papel, com picote, desenhado em SVG. Cada serviço tem sua cor: Atendimento azul, Caixa verde, Preferencial laranja. Use a fonte Inter, que já está em front/public/fontes. Comece pelo totem, em /Retirar: três áreas enormes de toque, cada uma com a sua cor e o seu desenho. Ao escolher, o bilhete sai da impressora, animado.

## Pedido 11, 19/12/2026 às 07:32:11

O totem ficou ótimo, só alinhe os três títulos na mesma altura. Agora a tela do atendente. Pense em quem usa o dia inteiro. À esquerda, o bilhete em atendimento, com o tempo correndo. À direita, a fila, com a cor do serviço e há quanto tempo cada pessoa espera. Ao chamar, o bilhete sai da fila e vai para o atendimento. Espaço chama, R repete, E encerra. Troque a barra cinza do topo por um topo leve, e faça um desenho para a fila vazia.

## Pedido 12, 19/12/2026 às 07:35:53

Agora o painel da TV. Quem está longe precisa ler em um segundo. Tela cheia na cor do serviço chamado, o número gigante em um bilhete que entra animado, e o guichê com uma seta em SVG. Ao lado, as últimas chamadas, a hora e a data. Sem nada cortado em 1366 por 768 nem em 1920 por 1080.

## Pedido 13, 19/12/2026 às 07:39:38

Ficou muito bom. Falta a escolha do guichê, que está vazia. Desenhe um balcão em SVG, com os dez guichês. O livre fica aceso, e o ocupado mostra a senha que está atendendo. E, quando a pessoa não tem nome, mostre só a senha, sem escrever Cliente sem nome.

## Pedido 14, 19/12/2026 às 07:41:32

Crie o resumo do dia, em /Resumo, na mesma identidade, com gráficos em SVG: atendimentos por hora, tempo médio de espera e atendimentos por guichê. Os gráficos devem aparecer com animação. Use sempre o horário de Brasília. Chamar de novo não pode mudar o tempo de espera.

## Pedido 15, 19/12/2026 às 07:44:23

Por último, crie um projeto Testes, sem banco de dados. Teste a ordem da fila, a vez do preferencial, a virada do dia e a senha repetida. Compile tudo e me diga o resultado.

## Pedido 16, 19/12/2026 às 07:47:37

O resumo ainda parece um painel comum, e sobra espaço. Use as cores dos serviços: cada coluna por hora é uma pilha de bilhetes, azul, verde e laranja. A espera média vai em um relógio grande, igual ao do totem. Os atendimentos por guichê aparecem no mesmo balcão da escolha, com a quantidade em cima de cada um. Tudo em uma tela só no computador, e bem legível no celular. Depois rode os testes de novo.
