# Etapa 12 — Desempenho e robustez

## Contexto para o novo chat

Todos os sistemas principais existem. Esta etapa mede cargas reais, corrige gargalos comprovados e prepara o sistema para produção. Não faça reescritas sem evidência do Profiler.

## Metas a definir

- Plataforma e hardware-alvo.
- FPS e orçamento máximo por frame.
- Tempo máximo de geração/renderização por chunk.
- Memória máxima do mundo carregado.
- Tempo e tamanho aceitáveis de save.

## Tarefas

1. Criar cenários repetíveis: exploração rápida, mineração intensa, muitas tochas, inundação e carregamento de save grande.
2. Capturar CPU, GPU, memória, GC e I/O no Unity Profiler.
3. Registrar baseline antes de otimizar.
4. Corrigir alocações por frame, trabalho duplicado e filas sem limite.
5. Reutilizar buffers, views e coleções temporárias.
6. Avaliar Jobs/Burst apenas para geração/simulações dominantes e baseadas em arrays.
7. Avaliar mesh por chunk somente se Tilemap for gargalo medido.
8. Avaliar compressão RLE/paleta local somente se save ou memória justificar.
9. Criar limites e recuperação para filas, chunks inválidos, saves corrompidos e teleporte extremo.
10. Executar soak test prolongado e verificar crescimento de memória.
11. Documentar métricas finais, gargalos restantes e configuração recomendada.

## Testes finais

- Exploração contínua por período prolongado.
- Teleportes repetidos entre regiões distantes.
- Milhares de edições e recarregamento do save.
- Luz e líquidos ativos simultaneamente.
- Encerramento durante save com recuperação.

## Critério de aceite

As metas definidas são atendidas no hardware-alvo, não há crescimento contínuo de memória e falhas recuperáveis não corrompem o mundo.

