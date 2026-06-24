# Etapa 6 — Biomas, cavernas e minérios

## Contexto para o novo chat

O corte vertical jogável está pronto. Expanda o gerador através de passes determinísticos, sem quebrar continuidade nem edições existentes.

## Pipeline obrigatório

1. Mapa climático/seleção de bioma.
2. Altura e material da superfície.
3. Camadas geológicas.
4. Máscara de cavernas e túneis.
5. Minérios por profundidade.
6. Paredes de fundo.
7. Decoração/vegetação simples.

## Tarefas

1. Criar `BiomeDefinition` com materiais, relevo, cavernas, minérios e decoração.
2. Implementar inicialmente floresta, deserto e neve.
3. Fazer transições graduais de relevo; definir regra clara para materiais na fronteira.
4. Gerar cavernas com ruído 2D e conexões/túneis quando necessário.
5. Gerar veios com distribuição e tamanho dependentes da profundidade.
6. Preencher paredes de fundo subterrâneas.
7. Usar coordenadas globais em todos os passes para atravessar chunks sem cortes.
8. Garantir que passes sejam independentes da ordem de geração dos chunks.
9. Criar visualização de depuração de biomas, cavernas e minério.
10. Manter parâmetros em configurações editáveis e versionáveis.

## Testes

- Inspecionar fronteiras horizontais e verticais de chunks.
- Comparar hashes em ordens diferentes de geração.
- Verificar cada bioma em seeds conhecidas.
- Validar minérios fora/dentro das faixas de profundidade.
- Confirmar que cavernas não removem blocos protegidos, como bedrock.

## Critério de aceite

Três biomas são reconhecíveis, cavernas são contínuas, minérios respeitam profundidade e a seed continua totalmente determinística.

## Implementado em 23/06/2026

- [x] Definições editáveis de floresta, deserto e neve, incluindo materiais, relevo, cavernas, minérios e decoração.
- [x] Relevo suavizado nas fronteiras; a coluna usa os materiais do bioma dominante.
- [x] Cavernas 2D e túneis contínuos por coordenadas globais, preservando bedrock e paredes de fundo.
- [x] Veios de carvão, cobre e ferro limitados por faixas de profundidade.
- [x] Decoração determinística simples (troncos e cactos).
- [x] Visualização F3 para biomas, cavernas e minérios no sandbox.
- [x] Testes de seeds conhecidas, ordem de chunks, transições, profundidade, paredes e bedrock.

Validação: os self-tests de núcleo, renderização, streaming e edição passaram no Unity 6000.3.2f1.
