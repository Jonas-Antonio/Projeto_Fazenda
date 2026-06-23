# Etapa 1 — Modelo de dados e coordenadas

## Contexto para o novo chat

A Etapa 0 deve estar concluída. Implemente o núcleo de dados do mundo sem acoplar os dados a Tilemap ou GameObject.

## Decisões-base

- Chunk inicial: `64 x 64` tiles, centralizado em uma constante configurável.
- IDs numéricos estáveis para blocos.
- Suporte correto a coordenadas globais negativas.
- Foreground e background são camadas independentes.

## Tarefas

1. Criar `TileDefinition` como `ScriptableObject` com ID, nome, solidez, resistência, sprites e propriedades de material.
2. Criar `TileRegistry` que valide IDs únicos e resolva ID para definição.
3. Criar uma representação compacta de célula com `foregroundId`, `backgroundId` e flags. Reservar a ampliação para líquidos e luz.
4. Criar `ChunkCoord` imutável, com igualdade e hash corretos.
5. Criar `ChunkData` com arrays contíguos e acesso local validado.
6. Criar utilitários para converter global ↔ chunk/local usando divisão floor, nunca truncamento incorreto de inteiros negativos.
7. Criar `WorldData`/`WorldManager` mínimo e APIs `GetTile`, `SetTile` e `GetOrCreateChunk`.
8. Impedir que sistemas externos alterem arrays sem passar por uma API controlada.
9. Criar definições de ar, terra, grama e pedra.
10. Documentar invariantes e formato dos índices.

## Testes obrigatórios

- Coordenadas `0`, `63`, `64`, `65`, `-1`, `-64` e `-65` nos dois eixos.
- Leitura/escrita nos quatro cantos do chunk.
- Fronteiras entre chunks positivos e negativos.
- Igualdade e uso de `ChunkCoord` como chave de dicionário.
- IDs duplicados no registro devem produzir erro claro.

## Critério de aceite

Tiles podem ser escritos e lidos corretamente em qualquer lado de uma fronteira de chunk; todos os testes passam e o núcleo não referencia APIs visuais.

