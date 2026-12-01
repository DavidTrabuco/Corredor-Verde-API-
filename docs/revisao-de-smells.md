# Revisão de code smells — Corredor Verde API

Lista única dos problemas encontrados no código de produção e nos testes. Cada item vira um PR pequeno, que o colega revisa.
Situação: **corrigido** (mesclado na `main` ou neste PR), **decidido** (mantido de propósito, com o motivo) ou **verificado** (conferido e sem mudança). "Este PR" é o PR final, que fechou a revisão.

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
| P8 | Classe grande: mais de 300 linhas e 3 responsabilidades (movimento, atendimento, retorno) | `ViaturaService` | A volta à base foi para o `RetornoService`; o `ViaturaService` ganhou `RefazerRota`, usado pela falha e pelo relógio. Antes, a mutação mostrou 21 linhas do retorno sem teste: vieram 13 testes novos e o defeito D6 | este PR | corrigido |
| P9 | Métodos longos | `OcorrenciaService.Registrar` (78 linhas), `CorredorService.IniciarTrecho` (87 linhas) | Etapas com nome, depois de testes novos para as linhas que a mutação mostrou sem teste | #49, #50 | corrigido |
| P10 | Efeito colateral antes de validar: `viatura.Rota` era preenchida antes de conferir a ocorrência | `CorredorService.IniciarTrecho` | Conferência da ocorrência movida para o começo do método (teste novo falhava antes) | #36 | corrigido |
| P11 | Mensagem em inglês no 400 (viola o RNF04) e detecção frágil por `"The "` | `ValidacaoExtensao` | Mensagens do framework traduzidas na origem (#26). A detecção por `"The "`, `"A non-empty"` e `"request"` ainda existia e saiu neste PR: o JSON quebrado chega como exceção e o `[Required]` implícito foi desligado | #26, este PR | corrigido |
| P12 | Camadas: `Domain` importava DTO da `Application` | `ISimulacaoService` | Interface movida para `Application/Interfaces` | #31 | corrigido |
| P13 | Código morto: `RegraDeNegocioException` e o 422 do handler nunca eram usados | `Domain/Exceptions`, `GlobalExceptionHandler` | Removidos | #27 | corrigido |
| P14 | Guardas redundantes: `v.Rota = new List<PassoRota>()` ao chamar quem voltava; `v.IndoPara != id` no ramo de retorno | `OcorrenciaService`, `FalhaService` | O reset foi removido (#33). A guarda do `FalhaService` **foi mantida**: nenhum teste distingue o caso e remover pode mudar o comportamento de quem já está entrando no cruzamento em falha | #33 | corrigido em parte |
| P15 | Defensivos que a API nunca aciona: `Obter(null)`, `?? string.Empty` | `ViaturaService.Obter`, `OcorrenciaService.Registrar` | `MalhaService` no #29; `ViaturaService.Obter` e `OcorrenciaService.Registrar` no #42 (`ObterCruzamento` passou a aceitar `string?`, que ele já tratava) | #29, #42 | corrigido |
| P16 | Mensagens: espaço duplo quando o campo é nulo; "a sem caminho" (gramática) | `MalhaService`, `OcorrenciaService.Quarteiroes` | Cruzamento em branco: "Informe o cruzamento." (#29). Log da RN15: "AMB-01 sem caminho" em vez de "a sem caminho", com teste novo (#42) | #29, #42 | corrigido |
| P17 | `Cidade.Reiniciar` descartava hospital inválido e mandava viatura sem base para C1 em silêncio | `Cidade.cs`, `SimulacaoService` | `Reiniciar` devolve avisos, que vão ao log com a tag RNF12 | #37 | corrigido |
| P18 | A `Chegada` não confere se o cruzamento é vizinho da posição anterior (só a `Saida` confere) | `ViaturaService.Chegada` | Decidido: não vira regra. Se um sensor perder um cruzamento, recusar a chegada prenderia a API na posição antiga. Fora da rota, a RN10 refaz o trecho e, depois do D6, também a volta à base. A decisão ficou escrita no código | este PR | decidido |
| P19 | `Cidade.Reiniciar` guardava em `Bases` uma base em cruzamento que não existe | `Cidade.cs` | Base descartada com aviso RNF12 (teste falhava antes) | este PR | corrigido |
| P20 | Contagem por requisito (`Contar`, `ObterContagem`) calculada a cada evento, mas sem nenhuma rota que a devolva | `LogEventosService` e mais 3 services | Removida (a maquete conta pelas tags do log), com 5 constantes de `Tags` que ficaram sem uso | este PR | corrigido |
| P21 | Código morto: ramo de patrulha do `ChegouNaBase` (só reserva entra em retorno), atribuições repetidas e o `LimparRota` do `VoltarAPatrulha`, repetido depois do conserto do D8 | `ViaturaService`, `RetornoService` | Removidos (achados pela mutação) | este PR | corrigido |
| P22 | Interfaces com métodos que ninguém de fora chama | `IViaturaService`, `ICorredorService`, `IMalhaService` | `Obter`, `TerminarServico`, `IniciarRetorno`, `ChegouNaBase`, `VoltarAPatrulha`, `VerificarConflito` e `Vizinho` saíram das interfaces | este PR | corrigido |
| P23 | Strings soltas em produção: preposição por texto, caso de uso deduzido da URL, listas escritas à mão nas mensagens, `"GET"` | `ViaturaService`, `RegistroChamadaFilter`, `OcorrenciaService`, `LogController` | Enum `Preposicao`, tipo do controller, listas montadas das constantes e do enum, `HttpMethods.Get` | este PR | corrigido |
| P24 | Helper de texto estático num service e usado por outro; "A, B e C" escrito duas vezes | `ViaturaService`, `SemaforoService`, `SimulacaoService`, `OcorrenciaService` | `TextoDoLog` (três viaturas ocupadas saíam "A e B e C") | este PR | corrigido |
| P25 | Laço duplicado no `HospitalMaisProximo` | `MalhaService` | `MaisProximo` | este PR | corrigido |
| P26 | Formatação: linhas em branco faltando (duas vindas do #49 e do #50) e alinhamento com espaços | 4 arquivos | Corrigido | este PR | corrigido |
| P27 | 117 sugestões do Visual Studio (coleções antigas, construtor primário, parâmetro sem uso, `partial class Program`, log sem checar o nível) | todo o projeto | `dotnet format --verify-no-changes --severity info` limpo | este PR | corrigido |
| P28 | `SimulacaoService` fora da cobertura com justificativa errada e `Controlar` sem teste | `coverlet.runsettings` | Entra na cobertura, com testes | este PR | corrigido |
| P29 | Pacote de teste sem uso | `CorredorVerde.Tests.csproj` | Removido | este PR | corrigido |
| P30 | Limites do log (3000 e 300) privados e sem teste | `LogEventosService` | Constantes públicas e testes | este PR | corrigido |

## Parte 2 — Testes

| # | Smell | O que encontrei | Como corrigir | PR | Situação |
|---|---|---|---|---|---|
| T1 | Números mágicos | `36000`, `0.1`, `7.9`, `2.1`, `10.2`, `30.0`, `4.5`, `4.0` em `SemaforoServiceTests` e `ViaturaApiTests` | Constantes com nome em `TemposDeTeste` (#41); as sobras (`2.0`, `3.0`, `3.5`, `0.5`, `0.6` e os tempos da RNF12) ganharam nome neste PR | #41, este PR | corrigido |
| T2 | Valores importantes escondidos | 66 usos literais de `"AMB-01"`, `"BOM-01"`... em 8 arquivos | `IdsDasViaturas` (#40). Neste PR: ids dentro dos textos esperados, bases e hospitais (`LugaresDeTeste`), rotas da API (`RotasDaApi`), tags (`Tags`) e tipos (`nameof`) | #40, este PR | corrigido |
| T3 | Nome genérico | `var f` em 330 pontos de 8 arquivos | Renomeado para `cenario` | #34 | corrigido |
| T4 | Comparação de mensagem exata | 22 usos de `LogTem("texto completo")` | `ConferirNoLog(tag, trechos)`: confere a regra e os trechos que importam; a falha mostra o log inteiro | este PR | corrigido |
| T5 | Assertiva excessiva / teste muito abrangente | `ViaturaApiTests` tem 13 `Assert` em um teste que percorre chamado, atendimento, hospital e retorno | Três testes, um por etapa (chegada ao local, ida ao hospital, encerramento) | este PR | corrigido |
| T6 | Vários Act + Assert em sequência | RN03 e RN12 em `SemaforoServiceTests` | `Theory` com os instantes ou testes separados (semáforo, relógio, hospital, corredor) | este PR | corrigido |
| T7 | Ausência de fronteira relevante | Criticidade só testava 4; faltavam `0` e `-1`. Velocidade fora de 1, 2 e 4 não tinha teste | Criticidade (#20); velocidade 0, 3 e 8 e limites do log neste PR | #20, este PR | corrigido |
| T8 | Teste de infraestrutura como regra | Testes de API que só confirmam formato ou status de resposta (`LogApiTests` e `SimulacaoApiTests`). Medido: a cobertura exigida pelo CI vem só dos services, então esses testes de API não pesam no portão | Conferido: os dois provam requisito (RNF05 e a parte da API do RNF08) e ficam, com as contagens tiradas da própria cidade | este PR | verificado |
| T9 | Assertiva fraca | `Assert.NotNull`/`NotEmpty` em 13 pontos; a maioria era guarda antes de outras verificações | Verificação do valor esperado; nos helpers, exceção com mensagem clara | este PR | corrigido |
| T10 | Preparação excessiva | `ViaturaServiceTests` (305 linhas, 15 testes) | Helpers no `CidadeFactory`; os testes de volta à base foram para o `RetornoServiceTests` | este PR | corrigido |
| T11 | Teste duplicado | Suíte reduzida pelo PR #13 (de 167 para 66 testes); mais um teste repetido removido no #22 | Reavaliado no fim: sem repetição | #13, #22 | corrigido |
| T12 | Comparação com texto inventado pelo helper | `"nenhuma"`, `"sem caminho"`, `"AMB-01 (LO)"` | Helpers tipados (`ReservasDe`, `Rota.Cruzamentos()`) | este PR | corrigido |
| T13 | Índice escondido | `Cidade.Ocorrencias[0]` | `OcorrenciaAtual()` | este PR | corrigido |
| T14 | Código morto nos helpers | `ajustarServicos`, `Emergencias`, `LerLog`, `SemaforoDe` no `ApiFactory` | Removidos | este PR | corrigido |
| T15 | Lacunas achadas pela mutação | Linhas que podiam ser quebradas sem nenhum teste falhar | Testes novos (detalhe em `docs/code-review.md`) | este PR | corrigido |
| T16 | RNF02 sem teste automático | — | Uma hora de simulação com emergências e falhas, conferindo a RN01 e a RN02 | este PR | corrigido |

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
| Viatura voltando para a base que chegava fora da rota ficava com a rota velha | RN15 | `RetornoService.Chegada` | este PR |
| O `CautelaSeg` da configuração nunca chegava à maquete, embora o contrato o prometa | RN13, RNF12 | `SemaforoService.PodeAtravessar` | este PR |
| Viatura que chegava ao local sem rota começava o atendimento marcada como "sem caminho" e, no trecho 2, pulava o aviso e a espera da RN13 | RN13 | `ViaturaService.ChegouAoDestino` | este PR |
