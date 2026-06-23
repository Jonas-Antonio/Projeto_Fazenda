# Etapa 2 — Renderização do primeiro chunk

## Contexto para o novo chat

O modelo de dados da Etapa 1 existe e está testado. Agora crie uma visualização substituível, inicialmente usando Tilemap.

## Objetivos

- Mostrar `ChunkData` na cena.
- Manter dados e visual desacoplados.
- Atualizar apenas chunks modificados.

## Tarefas

1. Criar `ChunkView` e `ChunkRenderer` sem transferir a autoridade dos dados para o Tilemap.
2. Usar Tilemaps separados para foreground e background.
3. Criar ou reutilizar uma paleta simples de ar, terra, grama e pedra.
4. Implementar criação, associação e liberação de uma view para um `ChunkData`.
5. Implementar estado `dirty` e sincronização apenas quando necessária.
6. Permitir atualização localizada de um tile; manter reconstrução total do chunk somente como fallback explícito.
7. Posicionar corretamente chunks positivos e negativos.
8. Criar preenchimento determinístico de teste, sem geração definitiva.
9. Adicionar gizmos para limites e coordenadas do chunk.
10. Medir o custo de renderizar e atualizar o chunk no Profiler.

## Testes

- Exibir um chunk com padrão conhecido.
- Alterar um tile em runtime e verificar atualização visual.
- Exibir chunks vizinhos sem lacuna ou sobreposição.
- Testar vizinhos em coordenadas negativas.
- Confirmar que a renderização não modifica `ChunkData`.

## Critério de aceite

Vários chunks de teste aparecem alinhados, alterações de dados são refletidas localmente e o mundo continua correto sem usar o Tilemap como fonte de verdade.

## Extensão jogável da sandbox

Para que a validação visual seja compreensível durante o desenvolvimento, esta etapa também deve entregar uma sandbox caminhável, sem antecipar a geração procedural definitiva.

- O Tilemap de foreground deve possuir colisão 2D; o background permanece apenas visual.
- Um personagem provisório deve andar com `A/D` ou setas e pular com `Espaço`.
- A câmera ortográfica deve acompanhar o personagem suavemente.
- O preenchimento determinístico deve formar uma superfície contínua com relevo simples.
- A cena deve exibir instruções de controle e uma paleta provisória legível.
- A tecla `T` deve alterar um bloco próximo para demonstrar a atualização localizada.

### Critério de aceite adicional

Ao abrir `TerrainRenderingSandbox` e entrar em Play Mode, o jogador aparece sobre o terreno, pode caminhar e pular sem atravessar os blocos, a câmera o acompanha e não há erros no Console.
