# Etapa 9 — Iluminação

## Contexto para o novo chat

O terreno persistente está funcionando. Implemente uma grade de luz localizada, começando por luz solar e tochas.

## Tarefas

1. Definir representação compacta de luz: solar e, se desejado, RGB emissivo.
2. Calcular entrada de luz do céu por coluna.
3. Propagar luz por flood fill com atenuação por material.
4. Manter filas separadas de remoção e adição para atualizações corretas.
5. Atualizar região afetada após colocar/remover bloco ou fonte.
6. Propagar através de fronteiras de chunks carregados.
7. Definir comportamento de borda para chunk ainda não carregado.
8. Criar tocha como primeira fonte emissiva.
9. Aplicar visualmente por textura de luz, cores de vértice ou estratégia compatível com o renderer atual.
10. Processar com orçamento por frame e ferramenta de depuração.

## Testes

- Caverna completamente fechada fica escura.
- Abrir/fechar um poço altera luz solar.
- Adicionar/remover tocha atualiza luz sem resíduos.
- Luz atravessa uma fronteira de chunk.
- Muitas edições não causam recálculo do mundo inteiro.

## Critério de aceite

Luz solar, oclusão e tochas funcionam dinamicamente; atualizações são locais e não geram travamentos perceptíveis.

