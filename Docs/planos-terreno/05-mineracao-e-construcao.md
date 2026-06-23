# Etapa 5 — Mineração, colocação e colisão

## Contexto para o novo chat

O mundo básico possui streaming. Agora torne-o editável, mantendo toda alteração centralizada em um serviço de domínio.

## Tarefas

1. Criar `WorldEditService` como única entrada para modificar foreground/background.
2. Converter posição de tela para coordenada global de tile.
3. Mostrar destaque do tile apontado.
4. Validar alcance, tile existente, ferramenta, suporte e ocupação pelo jogador.
5. Implementar mineração com progresso baseado na resistência do material.
6. Implementar colocação de blocos a partir de um inventário provisório.
7. Disparar `TileChanged` contendo posição, estado anterior e novo.
8. Marcar como sujo o chunk alterado e vizinhos necessários em alterações de borda.
9. Criar/atualizar colisão por chunk sem um collider por tile.
10. Impedir colocação sobre o collider do jogador.
11. Integrar efeitos provisórios de som/partícula sem acoplar ao núcleo.
12. Preparar alterações para o futuro sistema de save.

## Testes

- Minerar em centro, canto e borda de chunks.
- Colocar blocos em ambos os lados de uma fronteira.
- Confirmar atualização visual e física no mesmo estado.
- Tentar editar fora do alcance e dentro do jogador.
- Editar rapidamente sem exceções ou reconstruções globais.

## Critério de aceite

O jogador minera e coloca blocos com regras consistentes; renderização e colisão refletem as mudanças localmente, inclusive em fronteiras de chunks.

