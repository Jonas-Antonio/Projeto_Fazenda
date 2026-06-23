# Roteiro do sistema de terreno

Cada arquivo deste diretório corresponde a uma conversa de implementação. Ao iniciar um novo chat, peça para executar integralmente a etapa indicada e informe que o plano está neste arquivo.

## Premissas gerais

- Unity 6, jogo 2D e single-player.
- Mundo procedural, destrutível e dividido em chunks.
- Dados do mundo separados de Tilemaps, GameObjects e renderização.
- Seed determinística e salvamento incremental.
- Medir no Profiler antes de trocar Tilemap por mesh ou introduzir Jobs/Burst.

## Ordem obrigatória

1. [Etapa 0 — Preparação](00-preparacao.md)
2. [Etapa 1 — Dados e coordenadas](01-dados-e-coordenadas.md)
3. [Etapa 2 — Renderização](02-renderizacao.md)
4. [Etapa 3 — Geração básica](03-geracao-basica.md)
5. [Etapa 4 — Streaming de chunks](04-streaming-de-chunks.md)
6. [Etapa 5 — Mineração e construção](05-mineracao-e-construcao.md)
7. [Etapa 6 — Biomas e cavernas](06-biomas-cavernas-minerios.md)
8. [Etapa 7 — Autotiling](07-autotiling-e-visual.md)
9. [Etapa 8 — Salvamento](08-salvamento.md)
10. [Etapa 9 — Iluminação](09-iluminacao.md)
11. [Etapa 10 — Líquidos](10-liquidos.md)
12. [Etapa 11 — Estruturas](11-estruturas-e-conteudo.md)
13. [Etapa 12 — Otimização](12-desempenho-e-robustez.md)

Não avance se o critério de aceite da etapa atual não estiver atendido. Cada chat deve primeiro inspecionar o que já existe, preservar mudanças anteriores e executar testes proporcionais ao risco.

