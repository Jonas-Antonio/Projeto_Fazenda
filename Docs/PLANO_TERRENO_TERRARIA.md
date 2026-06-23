# Plano de implementação — terreno 2D estilo Terraria

## Objetivo

Criar um mundo 2D procedural, dividido em chunks, no qual o jogador possa minerar e colocar blocos. O sistema terá blocos de primeiro plano, paredes de fundo, biomas, cavernas, minérios, iluminação, líquidos e salvamento incremental.

## Princípios da arquitetura

- Os dados do mundo serão independentes da representação visual.
- A seed produzirá sempre o mesmo mundo base.
- Apenas chunks próximos ao jogador ficarão carregados e renderizados.
- Alterações do jogador serão salvas como diferenças em relação ao mundo original.
- Sistemas caros, como geração, iluminação e líquidos, trabalharão com orçamento por frame.
- A primeira implementação privilegiará correção e clareza; otimizações virão após medição no Profiler.

## Estrutura técnica inicial

### Unidade do mundo

- Tile: uma célula do mundo.
- Chunk: região de `64 x 64` tiles.
- Coordenada global: posição absoluta do tile.
- Coordenada de chunk: `floor(global / 64)`.
- Coordenada local: posição do tile dentro do chunk.

### Dados de um tile

Cada célula deverá guardar, no mínimo:

- `foregroundId`: bloco sólido ou vazio.
- `backgroundId`: parede de fundo ou vazio.
- `flags`: variação, orientação e estado necessário.
- `liquidType`: nenhum, água ou lava.
- `liquidAmount`: valor entre 0 e 255.
- Luz natural e luz colorida, adicionadas em uma fase posterior.

Os IDs devem ser numéricos e estáveis. `ScriptableObject` será usado como catálogo de definições, nunca como dado individual de cada célula.

### Componentes principais

- `WorldManager`: coordena carregamento, descarregamento e acesso ao mundo.
- `WorldData`: seed, dimensões e metadados globais.
- `ChunkData`: arrays com os dados dos tiles.
- `TileDefinition`: propriedades de cada tipo de bloco.
- `TileRegistry`: converte IDs em definições.
- `WorldGenerator`: pipeline determinístico de geração.
- `ChunkRenderer`: sincroniza dados com a representação visual.
- `ChunkCollider`: atualiza colisões de regiões alteradas.
- `WorldEditService`: mineração e colocação de blocos.
- `WorldSaveService`: persistência de chunks modificados.
- `LightingSystem`: luz solar e fontes emissivas.
- `LiquidSystem`: simulação localizada de líquidos.

## Etapa 0 — decisões e projeto de teste

### Implementar

- Criar uma cena exclusiva chamada `TerrainSandbox`.
- Definir escala: inicialmente, 1 tile = 1 unidade Unity.
- Escolher uma textura provisória simples para pedra, terra e grama.
- Definir uma câmera ortográfica e um jogador de teste.
- Criar uma janela ou painel de depuração mostrando seed, FPS, chunk atual e quantidade de chunks carregados.

### Critério de conclusão

A cena abre rapidamente, o jogador se move e as informações básicas de diagnóstico aparecem.

## Etapa 1 — modelo de dados e coordenadas

### Implementar

- `TileDefinition`, `TileRegistry`, `TileData`, `ChunkCoord` e `ChunkData`.
- Conversões entre coordenadas globais, locais e de chunk, inclusive para valores negativos.
- APIs centrais:
  - `GetTile(globalX, globalY)`
  - `SetTile(globalX, globalY, tileId)`
  - `GetOrCreateChunk(chunkCoord)`
- Testes automatizados das conversões e dos limites entre chunks.

### Critério de conclusão

É possível escrever e ler tiles corretamente nos quatro lados de uma fronteira de chunk, inclusive em coordenadas negativas.

## Etapa 2 — renderização do primeiro chunk

### Implementar

- Renderizar inicialmente com Tilemap, mantendo um Tilemap de primeiro plano e outro de fundo.
- Criar `ChunkView`/`ChunkRenderer` separado de `ChunkData`.
- Marcar chunks como `dirty` após alterações e redesenhar apenas os necessários.
- Implementar regras visuais simples para grama sobre terra.

### Critério de conclusão

Um chunk preenchido por código aparece corretamente e uma alteração em seu array é refletida na tela sem reconstruir o mundo inteiro.

## Etapa 3 — geração procedural básica

### Pipeline

1. Calcular a altura da superfície com ruído de baixa frequência.
2. Preencher terra abaixo da superfície.
3. Converter regiões profundas em pedra.
4. Colocar grama no tile exposto da superfície.
5. Aplicar uma bedrock temporária no limite inferior, se o mundo for finito.

### Regras

- Todo cálculo dependerá apenas da seed e das coordenadas.
- Não usar estado aleatório global da Unity durante a geração.
- A geração de um chunk não poderá depender da ordem em que outros chunks foram gerados.

### Critério de conclusão

A mesma seed gera exatamente o mesmo terreno após reiniciar; seeds diferentes geram terrenos diferentes e contínuos entre chunks.

## Etapa 4 — streaming de chunks

### Implementar

- Carregar chunks em um raio configurável ao redor do jogador.
- Separar raio de carregamento e raio de descarregamento para evitar oscilação nas bordas.
- Usar pool de `ChunkView` para reduzir criação e destruição de GameObjects.
- Limitar quantos chunks podem ser gerados ou desenhados por frame.
- Priorizar chunks mais próximos e na direção do movimento.

### Meta inicial

- Chunk: `64 x 64`.
- Raio visual inicial: 4 a 6 chunks, ajustado pelo Profiler.
- Nenhum travamento perceptível ao atravessar uma fronteira.

### Critério de conclusão

O jogador percorre o mundo continuamente, a memória permanece estável e chunks distantes deixam de ter representação visual.

## Etapa 5 — mineração, colocação e colisão

### Implementar

- Converter posição do mouse para coordenada global de tile.
- Destacar o tile apontado.
- Validar alcance, ocupação, ferramenta e regras de colocação.
- Remover e adicionar blocos por meio de `WorldEditService`.
- Atualizar o chunk alterado e também os vizinhos quando a borda for afetada.
- Atualizar collider somente da região/chunk sujo.
- Disparar eventos como `TileChanged`, evitando acoplamento entre inventário, renderização e áudio.

### Critério de conclusão

O jogador minera e coloca blocos, atravessa o espaço escavado e não consegue colocar um bloco sobre o próprio corpo.

## Etapa 6 — cavernas, minérios e biomas

### Geração em passes

1. Máscara e altura do bioma.
2. Superfície e camadas geológicas.
3. Cavernas com ruído 2D e túneis guiados.
4. Bolsões de minérios condicionados por profundidade.
5. Paredes de fundo.
6. Decoração e vegetação.
7. Estruturas com reserva de área.

### Biomas iniciais

- Floresta/planície.
- Deserto.
- Neve.

Cada bioma define blocos de superfície, blocos subterrâneos, frequência de cavernas, minérios, vegetação e paleta visual.

### Critério de conclusão

Há transições legíveis entre pelo menos três biomas, cavernas atravessam chunks sem cortes e minérios respeitam faixas de profundidade.

## Etapa 7 — autotiling e acabamento visual

### Implementar

- Calcular máscara de vizinhança para escolher sprite de borda/canto.
- Recalcular apenas o tile alterado e seus oito vizinhos.
- Separar aparência de foreground e background.
- Adicionar variações visuais determinísticas para evitar repetição.
- Adicionar partículas e sons de impacto por material.

### Critério de conclusão

Blocos conectados formam superfícies coerentes e editar um tile atualiza corretamente todas as bordas próximas.

## Etapa 8 — salvamento e carregamento

### Implementar

- Cabeçalho do mundo com versão, seed, dimensões e metadados.
- Arquivo ou registro separado por chunk modificado.
- Salvar somente diferenças do jogador e estados não reproduzíveis pela seed.
- Escrita atômica: gravar arquivo temporário e substituir o anterior após sucesso.
- Fila de salvamento assíncrona sem acessar APIs Unity fora da thread principal.
- Migração explícita de versão do formato.

### Critério de conclusão

Após fechar e reabrir o jogo, todos os blocos minerados/colocados reaparecem corretamente sem precisar salvar chunks nunca modificados.

## Etapa 9 — iluminação

### Implementar

- Luz do céu propagada verticalmente.
- Oclusão por blocos.
- Propagação por flood fill com fila de remoção e fila de adição.
- Fontes emissivas, começando por tochas.
- Atualização localizada após mineração ou colocação.
- Atualização visual por cores de vértice, textura de luz ou solução equivalente compatível com o renderer escolhido.

### Critério de conclusão

Cavernas fechadas ficam escuras, aberturas deixam entrar luz e tochas iluminam a área sem recalcular todos os chunks.

## Etapa 10 — líquidos

### Implementar

- Lista ativa apenas com células que precisam ser simuladas.
- Fluxo prioritário para baixo e depois para os lados.
- Quantidade por célula de 0 a 255.
- Orçamento máximo de atualizações por frame.
- Suspender chunks líquidos muito distantes, preservando seu estado.
- Começar somente com água; adicionar lava após estabilizar a simulação.

### Critério de conclusão

A água cai, se espalha, atravessa fronteiras de chunks e não derruba o FPS quando está em repouso.

## Etapa 11 — estruturas e conteúdo

### Implementar

- Árvores, pequenas ruínas e salas subterrâneas.
- Sistema de `StructureStamp` com largura, altura, tiles e regras de substituição.
- Reserva global de área para estruturas que cruzam chunks.
- Baús e objetos persistentes com IDs únicos.

### Critério de conclusão

Estruturas surgem deterministicamente, podem cruzar chunks e não aparecem cortadas ou sobrepostas de forma inválida.

## Etapa 12 — desempenho e robustez

### Medir antes de otimizar

- Tempo de geração por chunk.
- Tempo de renderização e collider por chunk.
- Memória por chunk carregado.
- Picos de garbage collection.
- Custo da iluminação e dos líquidos.

### Otimizações possíveis

- Jobs/Burst para geração baseada em arrays, se o Profiler justificar.
- Mesh combinada por chunk caso Tilemap se torne o gargalo.
- Compressão RLE ou paleta local para saves.
- Reutilização de buffers e filas.
- Atualização parcial de colliders e meshes.

### Critério de conclusão

O jogo mantém a meta de FPS definida no hardware-alvo durante exploração, mineração intensa, iluminação e líquidos.

## Ordem dos primeiros entregáveis

### Marco A — protótipo editável

Etapas 0 a 5. Resultado: mundo simples, infinito ou amplo, com streaming, mineração, colocação e colisão.

### Marco B — mundo reconhecível

Etapas 6 e 7. Resultado: biomas, cavernas, minérios e acabamento visual.

### Marco C — mundo persistente

Etapa 8. Resultado: progresso salvo com segurança.

### Marco D — atmosfera e simulação

Etapas 9 e 10. Resultado: iluminação, tochas e água.

### Marco E — conteúdo e otimização

Etapas 11 e 12. Resultado: estruturas, objetos persistentes e desempenho validado.

## Primeira sessão de implementação

1. Localizar o projeto Unity correto e confirmar versão e pipeline gráfico.
2. Criar `TerrainSandbox`.
3. Criar as definições de tile para ar, terra, grama e pedra.
4. Implementar `ChunkCoord`, `TileData` e `ChunkData`.
5. Escrever testes de coordenadas globais/locais.
6. Desenhar um chunk de teste em Tilemap.
7. Alterar um tile em execução e confirmar a atualização visual.

Somente depois desse corte vertical mínimo começaremos geração procedural e streaming.

## Fora do escopo inicial

- Multiplayer e sincronização de mundo.
- Mundos compartilhados por servidor.
- Inclinações e blocos com física complexa.
- Grande quantidade de tipos de líquido.
- Otimização prematura com ECS/DOTS.
- Compatibilidade de saves durante a fase inicial de prototipagem.

