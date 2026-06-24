# Etapa 7 — Autotiling e acabamento visual

## Contexto para o novo chat

O conteúdo procedural existe, mas precisa de conexões visuais coerentes e feedback. Não refaça o modelo de dados para resolver apenas aparência.

## Tarefas

1. Definir o conjunto de máscaras de vizinhança usado pelo projeto: 4 ou 8 vizinhos.
2. Criar resolução de sprite baseada em material, máscara e variação.
3. Recalcular somente o tile alterado e seus vizinhos imediatos.
4. Considerar vizinhos pertencentes a outros chunks.
5. Criar regras independentes para foreground e background.
6. Adicionar variação visual determinística por hash de seed/posição.
7. Resolver transições de grama, terra, pedra e materiais de bioma.
8. Criar feedback de mineração: rachaduras, partículas, som e pequeno impacto visual.
9. Garantir que variação cosmética não seja persistida quando puder ser reproduzida.
10. Medir atualizações rápidas no Profiler.

## Testes

- Formas isoladas, linhas, cantos, cavidades e massas sólidas.
- Todas as formas atravessando bordas de chunk.
- Minerar e recolocar o mesmo bloco.
- Recarregar o chunk e obter a mesma variação visual.
- Editar repetidamente sem alocações excessivas.

## Critério de aceite

Superfícies se conectam visualmente, alterações atualizam apenas a vizinhança necessária e nenhuma borda de chunk denuncia a divisão interna.

## Implementado em 23/06/2026

- [x] Máscara de 8 vizinhos com diagonais condicionadas aos dois cardinais adjacentes.
- [x] Resolução visual em cache por material, camada, máscara e uma de quatro variações.
- [x] Variação cosmética reproduzida por hash de seed e coordenada global, sem persistência.
- [x] Foreground e background possuem regras, cores e colisão independentes.
- [x] Edições recalculam somente a região 3x3 e propagam para views em chunks vizinhos.
- [x] Entrada de novos chunks atualiza suas bordas compartilhadas, incluindo diagonais.
- [x] Grama e neve recebem acabamento de superfície; terra, pedra, areia, minérios e materiais de bioma recebem bordas e variações coerentes.
- [x] Mineração possui rachaduras progressivas, partículas, som padrão sintetizado e impacto visual curto.
- [x] Marcadores `Terrain.ChunkView.FullSync` e `Terrain.ChunkView.LocalSync` mantidos para medição no Profiler.
- [x] Self-test cobre isolamento, canto de 8 vizinhos, determinismo e conexão atravessando borda de chunk.

Validação: compilação e self-tests de núcleo/autotiling, renderização, streaming e edição passaram no Unity 6000.3.2f1.
