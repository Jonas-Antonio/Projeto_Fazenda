# Etapa 0 — Preparação e sandbox

## Contexto para o novo chat

Estamos iniciando um sistema de terreno 2D procedural estilo Terraria no Unity 6. Esta etapa apenas estabelece o projeto, a cena de testes e ferramentas mínimas de diagnóstico. Não implemente geração procedural ainda.

## Objetivos

- Localizar e validar o projeto Unity correto.
- Criar um ambiente isolado para desenvolver o terreno.
- Fixar as convenções que as próximas etapas usarão.

## Tarefas

1. Identificar a raiz real do projeto por `Assets`, `Packages` e `ProjectSettings`.
2. Confirmar versão do Unity e pipeline gráfico.
3. Criar a cena `Assets/Scenes/TerrainSandbox.unity` sem alterar cenas de produção.
4. Configurar câmera ortográfica e fundo neutro.
5. Criar um jogador provisório com movimento lateral e vertical de depuração.
6. Adotar inicialmente a escala de 1 tile por 1 unidade Unity.
7. Preparar sprites provisórios para ar, terra, grama e pedra, reutilizando assets existentes quando apropriado.
8. Criar um painel de diagnóstico com FPS, posição global, futuro chunk atual, seed e chunks ativos.
9. Definir namespaces e diretórios, por exemplo `Assets/Scripts/Terrain/{Core,Generation,Rendering,Editing,Persistence,Simulation,Debug}`.
10. Registrar decisões técnicas breves em `Assets/Scripts/Terrain/README.md`.

## Validação

- Abrir a cena sem erros no Console.
- Entrar em Play Mode e movimentar o jogador.
- Confirmar câmera e painel de diagnóstico.
- Confirmar que nenhuma cena de produção foi modificada acidentalmente.

## Critério de aceite

`TerrainSandbox` funciona como ambiente isolado, o projeto compila sem erros e as convenções estão documentadas.

## Fora do escopo

Chunks, geração, mineração, líquidos, iluminação e salvamento.

