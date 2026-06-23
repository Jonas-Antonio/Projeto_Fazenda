# Etapa 11 — Estruturas e conteúdo persistente

## Contexto para o novo chat

O mundo já possui terreno, persistência, luz e água. Adicione estruturas determinísticas que possam atravessar chunks sem serem cortadas.

## Tarefas

1. Criar `StructureStamp` com dimensões, tiles, paredes, pontos de ancoragem e regras de substituição.
2. Criar planejamento global/regional determinístico antes de aplicar estruturas aos chunks.
3. Reservar bounding boxes para evitar sobreposições inválidas.
4. Aplicar somente a porção da estrutura correspondente ao chunk gerado.
5. Implementar árvores, pequenas ruínas e salas subterrâneas como primeiros exemplos.
6. Definir prioridade entre estruturas, cavernas, líquidos e decoração.
7. Criar entidades persistentes, como baús, com IDs únicos derivados da estrutura ou salvos explicitamente.
8. Garantir que conteúdo removido pelo jogador não seja regenerado.
9. Criar visualização das reservas e âncoras.
10. Documentar como criar novas estruturas sem alterar o gerador central.

## Testes

- Estruturas atravessando duas e quatro fronteiras de chunk.
- Gerar chunks envolvidos em ordens diferentes.
- Reabrir mundo após destruir parte de uma estrutura.
- Verificar colisões entre reservas.
- Confirmar IDs únicos de objetos persistentes.

## Critério de aceite

Estruturas aparecem completas e deterministicamente, respeitam reservas, persistem após edição e podem receber novos tipos por dados/configuração.

