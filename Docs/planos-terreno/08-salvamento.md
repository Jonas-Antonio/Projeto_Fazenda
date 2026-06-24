# Etapa 8 — Salvamento e carregamento

## Contexto para o novo chat

O mundo pode ser explorado e editado. Implemente persistência segura das diferenças em relação ao mundo reproduzível pela seed.

## Formato mínimo

- Cabeçalho: versão, seed, parâmetros/versão do gerador e metadados.
- Registro por chunk modificado.
- Foreground, background e futuros estados não deriváveis.
- Coordenadas e IDs estáveis; nunca referências diretas a assets.

## Tarefas

1. Criar `WorldSaveService` desacoplado da UI.
2. Marcar chunks modificados pelo jogador.
3. Serializar somente diferenças ou, inicialmente, chunks modificados inteiros com formato versionado.
4. Usar escrita atômica: temporário, flush e substituição segura.
5. Implementar fila assíncrona com snapshots imutáveis; não usar API Unity em thread secundária.
6. Carregar alterações sobre o chunk procedural recém-gerado.
7. Salvar antes de descarregar dados modificados e no encerramento seguro.
8. Preservar backup recuperável.
9. Detectar arquivo corrompido e falhar com diagnóstico, sem apagar o backup.
10. Preparar migração explícita entre versões.

## Testes

- Alterar chunks positivos e negativos, fechar e reabrir.
- Confirmar que chunks nunca editados não precisam ser persistidos.
- Interromper uma gravação simulada e recuperar o arquivo anterior.
- Tentar carregar versão desconhecida e arquivo truncado.
- Comparar mundo carregado com o estado anterior célula a célula.

## Critério de aceite

Todas as alterações reaparecem após reiniciar, saves incompletos não destroem o último estado válido e o formato possui versão documentada.

## Implementado em 23/06/2026

- [x] `WorldSaveService` desacoplado da UI, com snapshots imutáveis e fila serial assíncrona.
- [x] Persistência exclusiva dos chunks alterados, incluindo foreground, background e flags.
- [x] Formato binário versionado com seed, versão/fingerprint do gerador, timestamp e SHA-256.
- [x] Escrita temporária com flush durável, substituição atômica e backup recuperável.
- [x] Overlay carregado imediatamente depois da geração procedural do chunk.
- [x] Snapshot e salvamento antes de liberar chunks distantes e no encerramento seguro.
- [x] Diagnóstico de corrupção, recuperação automática do backup e rejeição explícita de versões desconhecidas.
- [x] Testes para coordenadas positivas/negativas, chunks intactos, interrupção, backup, truncamento, versão futura e comparação célula a célula.

Validação: compilação, self-test completo e smoke test em Play Mode passaram no Unity 6000.3.2f1.
