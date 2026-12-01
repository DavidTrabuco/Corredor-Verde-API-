# Revisão de code smells — Corredor Verde API

Lista única dos problemas encontrados no código de produção e nos testes. Cada item vira um PR pequeno, que o colega revisa.
Situação: **pendente**, **em PR** (aberto, aguardando aprovação) ou **corrigido** (mesclado na `main`). Itens marcados com (a conferir) foram vistos por amostragem e precisam de leitura completa antes do PR.

## Parte 1 — Código de produção

| # | Smell | Onde | Como foi (ou será) corrigido | PR | Situação |
|---|---|---|---|---|---|
| P1 | Formatação: falta linha em branco entre métodos | `ViaturaService` | Linha inserida | #19 | corrigido |
| P2 | Código duplicado: `Chegada` repetia o par `LiberarTodas` + `IniciarTrecho` do recálculo da RN10 | `ViaturaService` | Extraído `RefazerTrecho`. Não se reaproveitou o `RecalcularTrechoForaDaRota` inteiro, porque ele registra outra mensagem e um segundo log | #19 | corrigido |
| P3 | Código duplicado: montagem da rota (rua atual + `MontarRota`) em dois services | `ViaturaService.IniciarRetorno`, `CorredorService.IniciarTrecho` | `MalhaService.MontarRotaDaViatura` | #30 | corrigido |
| P4 | Código duplicado: blocos de "zerar o estado da viatura" | `VoltarAPatrulha`, `IniciarRetorno`, `ChegouNaBase` | `Viatura.EncerrarOcorrencia()` e `Viatura.LimparRota()` | #25 | corrigido |
| P5 | Números mágicos: `Trecho == 1/2`, retentativa `+ 1`, criticidade `1..3`, velocidades `1,2,4` | `ViaturaService`, `CorredorService`, `OcorrenciaService`, `SimulacaoService`, `Cidade` | Constantes com nome (criticidade no #24; trechos, espera e velocidade no #32) | #24, #32 | corrigido |
| P6 | Strings mágicas: chaves de `JaLogado` (`"espera:"`, `"semrota:"`, `"conflito:"`) e cerca de 30 tags de log (`"RN10"`, `"UC07"`...) | 8 arquivos | Chaves: classe `ChavesJaLogado` (#35). Tags: classe `Tags`, com as constantes usadas nos services e na API (#39) | #35, #39 | corrigido |
| P7 | `Epsilon` declarado duas vezes | `SemaforoService`, `TemporizadorService` | `ToleranciaDeTempo.EpsilonSeg` | #28 | corrigido |
| P8 | Classe grande: mais de 300 linhas e 3 responsabilidades (movimento, atendimento, retorno) | `ViaturaService` | Separar o retorno à base em outro service | — | pendente |
| P9 | Métodos longos | `OcorrenciaService.Registrar` (78 linhas), `CorredorService.IniciarTrecho` (87 linhas) | Extrair etapas com nome | — | pendente |
| P10 | Efeito colateral antes de validar: `viatura.Rota` era preenchida antes de conferir a ocorrência | `CorredorService.IniciarTrecho` | Conferência da ocorrência movida para o começo do método (teste novo falhava antes) | #36 | corrigido |
| P11 | Mensagem em inglês no 400 (viola o RNF04) e detecção frágil por `"The "` | `ValidacaoExtensao` | Mensagens do framework traduzidas na origem (`MensagensDeModelBindingExtensao`) | #26 | corrigido |
| P12 | Camadas: `Domain` importava DTO da `Application` | `ISimulacaoService` | Interface movida para `Application/Interfaces` | #31 | corrigido |
| P13 | Código morto: `RegraDeNegocioException` e o 422 do handler nunca eram usados | `Domain/Exceptions`, `GlobalExceptionHandler` | Removidos | #27 | corrigido |
| P14 | Guardas redundantes: `v.Rota = new List<PassoRota>()` ao chamar quem voltava; `v.IndoPara != id` no ramo de retorno | `OcorrenciaService`, `FalhaService` | O reset foi removido (#33). A guarda do `FalhaService` **foi mantida**: nenhum teste distingue o caso e remover pode mudar o comportamento de quem já está entrando no cruzamento em falha | #33 | corrigido em parte |
| P15 | Defensivos que a API nunca aciona: `Obter(null)`, `?? string.Empty` | `ViaturaService.Obter`, `OcorrenciaService.Registrar` | `MalhaService` no #29; `ViaturaService.Obter` e `OcorrenciaService.Registrar` no #42 (`ObterCruzamento` passou a aceitar `string?`, que ele já tratava) | #29, #42 | corrigido |
| P16 | Mensagens: espaço duplo quando o campo é nulo; "a sem caminho" (gramática) | `MalhaService`, `OcorrenciaService.Quarteiroes` | Cruzamento em branco: "Informe o cruzamento." (#29). Log da RN15: "AMB-01 sem caminho" em vez de "a sem caminho", com teste novo (#42) | #29, #42 | corrigido |
| P17 | `Cidade.Reiniciar` descartava hospital inválido e mandava viatura sem base para C1 em silêncio | `Cidade.cs`, `SimulacaoService` | `Reiniciar` devolve avisos, que vão ao log com a tag RNF12 | #37 | corrigido |
| P18 | A `Chegada` não confere se o cruzamento é vizinho da posição anterior (só a `Saida` confere) | `ViaturaService.Chegada` | Decidir se vira regra | — | a decidir |

## Parte 2 — Testes

| # | Smell | O que encontrei | Como corrigir | PR | Situação |
|---|---|---|---|---|---|
| T1 | Números mágicos | `36000`, `0.1`, `7.9`, `2.1`, `10.2`, `30.0`, `4.5`, `4.0` em `SemaforoServiceTests` e `ViaturaApiTests` | Constantes com nome em `TemposDeTeste` (`PassoSeg`, `VerdeSeg`, `AmareloSeg`, `AtendimentoSeg`...). Ficaram de fora os tempos de testes que mudam a configuração (RNF12) e alguns `Avancar(2.0)`, `3.0`, `3.5`, `0.5`, `0.6` que não estavam na lista | #41 | corrigido em parte |
| T2 | Valores importantes escondidos | 66 usos literais de `"AMB-01"`, `"BOM-01"`... em 8 arquivos | Usar `IdsDasViaturas`. Ids dentro de mensagens esperadas, comentários e URLs ficaram como texto, porque são o que o teste espera ler | #40 | corrigido |
| T3 | Nome genérico | `var f` em 330 pontos de 8 arquivos | Renomeado para `cenario` | #34 | corrigido |
| T4 | Comparação de mensagem exata | 22 usos de `LogTem("texto completo")` | Conferir só o trecho que carrega a regra | — | pendente |
| T5 | Assertiva excessiva / teste muito abrangente | `ViaturaApiTests` tem 13 `Assert` em um teste que percorre chamado, atendimento, hospital e retorno | Dividir ou assumir como teste de ponta a ponta, com nome que diga isso | — | pendente |
| T6 | Vários Act + Assert em sequência | RN03 e RN12 em `SemaforoServiceTests` | Uma ação por teste (`Theory` para os instantes de tempo) | — | pendente |
| T7 | Ausência de fronteira relevante | Criticidade só testava 4; faltavam `0` e `-1`. Velocidade fora de 1, 2 e 4 (a conferir) | Teste de limites da criticidade feito no #20 | #20 | corrigido em parte |
| T8 | Teste de infraestrutura como regra | Testes de API que só confirmam formato ou status de resposta (a conferir `LogApiTests` e `SimulacaoApiTests`). Medido: a cobertura exigida pelo CI vem só dos services, então esses testes de API não pesam no portão | Manter só o que prova regra ou RNF | — | pendente |
| T9 | Assertiva fraca | `Assert.NotNull`/`NotEmpty` em 13 pontos; a maioria é guarda antes de outras verificações (a conferir um a um) | Trocar por verificação do valor esperado | — | pendente |
| T10 | Preparação excessiva (a conferir) | `ViaturaServiceTests` (305 linhas, 15 testes) | Helpers no `CidadeFactory` | — | pendente |
| T11 | Teste duplicado | Suíte reduzida pelo PR #13 (de 167 para 66 testes); mais um teste repetido removido no #22 | Reavaliar ao final | #13, #22 | corrigido em parte |

Verificado e **sem problema**: não há `Task.Delay`, `Thread.Sleep`, `DateTime.Now` nem `Random` nos testes (o tempo é simulado); não há mocks (os testes usam os services reais); cada teste cria a sua própria cidade (sem estado compartilhado nem dependência entre testes).

## Defeitos reais encontrados (não só estilo)

Além dos smells, a revisão achou comportamentos errados, cada um corrigido com um teste que falhava antes:

| Defeito | Requisito | Onde | PR |
|---|---|---|---|
| 400 com texto em inglês quando falta `eixo` ou ele é inválido | RNF04 | `ValidacaoExtensao` | #26 |
| Cruzamento em branco gerava a mensagem "Cruzamento  não existe" (dois espaços) | RNF04 | `MalhaService` | #29 |
| Rota preenchida antes de validar a ocorrência e esquecida após a exceção | RN06 | `CorredorService.IniciarTrecho` | #36 |
| Hospital ou base inválidos descartados em silêncio no reinício | RNF12 | `Cidade.Reiniciar` | #37 |
| Log da RN15 escrevia "a sem caminho" quando a outra viatura não alcançava o local | RNF04 | `OcorrenciaService` | #42 |
