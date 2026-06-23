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

