# Etapa 10 — Líquidos

## Contexto para o novo chat

Adicione inicialmente apenas água. O sistema precisa ser localizado e ficar inativo quando atingir equilíbrio.

## Dados e regras

- Tipo de líquido e quantidade `0–255` por célula.
- Fluxo prioritário para baixo, depois equalização lateral.
- Células ativas em fila; nenhuma varredura integral por frame.

## Tarefas

1. Ampliar o dado de tile ou criar camada de líquido separada e compacta.
2. Criar `LiquidSystem` com fila ativa e deduplicação.
3. Implementar queda, distribuição lateral, estabilidade e limite de atualização.
4. Impedir fluxo através de blocos sólidos.
5. Suportar fluxo entre chunks e ativação dos vizinhos afetados.
6. Suspender simulação distante preservando o estado.
7. Renderizar nível parcial de líquido sem criar GameObject por célula.
8. Integrar alterações ao sistema de save.
9. Criar comandos de depuração para adicionar/remover água.
10. Adiar lava e interação entre líquidos até a água estar estável.

## Testes

- Coluna vertical, bacia, corredor e queda livre.
- Água cruzando uma borda de chunk.
- Abrir e fechar passagem por mineração/construção.
- Salvar e carregar líquido em movimento e em repouso.
- Confirmar que a fila ativa converge e o custo cai em repouso.

## Critério de aceite

A água cai e se espalha de modo consistente, cruza chunks, persiste e não consome processamento significativo quando estabilizada.

