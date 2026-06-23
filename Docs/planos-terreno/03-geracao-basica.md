# Etapa 3 — Geração procedural básica

## Contexto para o novo chat

Dados e renderização já funcionam. Implemente apenas terreno básico determinístico e contínuo; biomas, cavernas e minérios virão depois.

## Tarefas

1. Criar configurações de geração com seed, altura-base, amplitude, frequências e profundidade da camada de terra.
2. Criar uma função de ruído estável que dependa apenas de seed e coordenadas.
3. Calcular a superfície por coluna com ruído de baixa frequência e, se necessário, combinar oitavas.
4. Colocar ar acima da superfície, grama na superfície, terra abaixo e pedra em profundidade.
5. Definir comportamento inferior: mundo vertical finito com bedrock ou regra equivalente documentada.
6. Garantir que gerar chunks em ordens diferentes produza o mesmo resultado.
7. Evitar `UnityEngine.Random` global; usar hash/PRNG local derivado da seed.
8. Integrar geração a `GetOrCreateChunk` sem bloquear a arquitetura futura de streaming.
9. Expor seed e parâmetros no painel de diagnóstico.
10. Criar comando para recriar o sandbox com outra seed.

## Testes

- Hash dos dados de um chunk idêntico em execuções com a mesma seed.
- Seeds diferentes produzem hashes diferentes.
- Gerar A→B e B→A produz os mesmos chunks.
- Não há cortes na superfície entre chunks vizinhos.
- Parâmetros extremos válidos não causam índices fora do limite.

## Critério de aceite

A mesma seed reproduz exatamente o mundo, seeds diferentes variam o terreno e todas as fronteiras de chunks são contínuas.

