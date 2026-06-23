# Etapa 4 — Streaming de chunks

## Contexto para o novo chat

Chunks individuais são gerados e renderizados corretamente. Implemente carregamento ao redor do jogador sem travamentos perceptíveis.

## Tarefas

1. Criar `ChunkStreamingController` dirigido pela posição do jogador.
2. Definir raio de visualização configurável, inicialmente 4–6 chunks.
3. Usar raio de descarregamento maior que o de carregamento para evitar oscilação.
4. Priorizar chunks por distância e direção do movimento.
5. Limitar gerações e renderizações por frame através de uma fila com orçamento.
6. Separar existência dos dados, geração e existência da view.
7. Criar pool de `ChunkView`; evitar criar/destruir GameObjects repetidamente.
8. Cancelar ou ignorar trabalho obsoleto quando o jogador se deslocar rapidamente.
9. Nunca descartar alterações futuras do jogador ao liberar uma view.
10. Mostrar filas, tempos e quantidades no painel de diagnóstico.

## Testes

- Caminhar continuamente em todas as direções.
- Teleportar várias distâncias de chunk.
- Cruzar o eixo zero e coordenadas negativas.
- Verificar estabilidade da quantidade de views e da memória.
- Procurar picos de frame e GC no Profiler.

## Critério de aceite

O jogador explora continuamente, chunks próximos aparecem antes de serem necessários, views distantes são reutilizadas e não há crescimento contínuo de memória.

