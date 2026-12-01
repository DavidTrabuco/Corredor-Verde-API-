# Resumo das sabotagens

Seis mudanças que quebram o projeto de propósito, cada uma com a pegadinha de parecer desenvolvimento normal. Em todas, o CI ficou vermelho, o PR vermelho foi **fechado sem mesclar** (a branch ficou, para o ❌ continuar visível) e um **PR separado, correto**, entrou na `main`.

| # | O que foi sabotado | Como o PR disfarçava | O que o CI pegou | PR vermelho | PR do conserto |
|---|---|---|---|---|---|
| 1 | **RN10**: ao sair da rota, a viatura deixou de recalcular o trecho | Refactor "extrai o recálculo da rota na saída". Na extração sumiram as chamadas `LiberarTodas` e `IniciarTrecho` | Teste da RN10 falhou | #14 | #15 |
| 2 | **RN02**: o amarelo passou de 2 s para 1 s | Refactor "centraliza o tempo do amarelo": a conta virou `AmareloSeg / 2` | Testes do semáforo (RN02 e RN03) falharam | #16 | #17 |
| 3 | **Cobertura mínima** (RN do CI: 80% das linhas dos services) caiu para 74% | "Remove testes repetidos": saíram os testes de `ViaturaService` e `FalhaService` por inteiro | O portão de cobertura reprovou, sem nenhum teste falhar | #21 | #22 |
| 4 | **RNF04**: a criticidade 0 passou a ser aceita | Refactor "extrai os limites da criticidade para constantes": `CriticidadeMinima = 0` no lugar de 1 | Teste de limites da criticidade falhou | #23 | #24 |
| 5 | **RN11**: os bombeiros passaram a receber hospital | "Ocorrência grave mostra o hospital": `|| crit < CriticidadeMaxima` na condição | Teste da RN11 falhou | #44 | #45 |
| 6 | **Compilação**: constante inexistente | Refactor "extrai `VerdeTerminou`", com `EpsilonSegundos` no lugar de `EpsilonSeg` | A build quebrou, antes de qualquer teste | #46 | #47 |

## O que cada conserto fez

1. **#15**: o recálculo extraído voltou a refazer o trecho, preservando a RN10.
2. **#17**: o amarelo voltou aos 2 s da configuração.
3. **#22**: saiu só o teste de fato repetido (a chegada ao destino) e a cobertura dos services voltou a passar de 80%.
4. **#24**: o mínimo da criticidade voltou a ser 1.
5. **#45**: o teste da RN11 virou um `Theory` com criticidade 1, 2 e 3. Uma variante da sabotagem (`|| crit == 1`) passava no teste antigo e agora falha.
6. **#47**: o mesmo refactor, com o nome certo da constante.

## O que ficou aprendido

- Cada tipo de proteção pegou um tipo de defeito: **teste** (1, 2, 4, 5), **portão de cobertura** (3) e **build** (6).
- A sabotagem 3 mostra que o portão de cobertura sozinho não basta: ele reprovou sem nenhum teste falhar, e mudanças como a 1 e a 4 dependem do teste de regra existir.
- A sabotagem 5 mostra o contrário: o teste existia, mas só cobria uma criticidade. O conserto fechou essa fronteira.
