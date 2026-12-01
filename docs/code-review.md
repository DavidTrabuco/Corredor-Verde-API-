# Code review final — Corredor Verde API

Revisão feita em PRs pequenos (#18 a #50) e fechada num último PR que resolve tudo o que ainda estava pendente. Cada item diz o que foi encontrado, onde, o risco e como ficou. A situação item a item, com o PR de cada um, está em `docs/revisao-de-smells.md`; as sabotagens do exercício estão em `docs/resumo-das-sabotagens.md`.

**Como a revisão final foi feita**
1. Leitura completa de todo o código de produção e de todos os testes.
2. `dotnet format --verify-no-changes --severity info`, que lista as mesmas sugestões que o Visual Studio mostra com os três pontinhos.
3. Checagem por mutação: cada linha importante é quebrada de propósito e algum teste precisa falhar. Linha quebrada sem teste falhando é lacuna de teste (ou código que não faz falta).
4. Defeito novo só foi corrigido depois de um teste que falhava antes do conserto.

## 1. Defeitos reais (comportamento errado, não só estilo)

| # | O que foi encontrado | Onde | Risco | Situação |
|---|---|---|---|---|
| D1 | Erro 400 com texto em inglês quando falta `eixo` ou ele é inválido | `ValidacaoExtensao` | Viola o RNF04; a maquete mostra texto em inglês | Corrigido (#26) |
| D2 | Cruzamento em branco gerava "Cruzamento  não existe" (dois espaços) | `MalhaService.ObterCruzamento` | Mensagem confusa | Corrigido (#29) |
| D3 | `IniciarTrecho` preenchia a rota antes de conferir a ocorrência, e a rota sobrava depois da exceção | `CorredorService.IniciarTrecho` | Rota fantasma, estado inconsistente (RN06) | Corrigido (#36) |
| D4 | Hospital inexistente ou viatura sem base válida eram descartados em silêncio no reinício | `Cidade.Reiniciar` | Configuração errada passava sem aviso (RNF12) | Corrigido (#37) |
| D5 | O log da RN15 escrevia "AMB-01 a sem caminho" | `OcorrenciaService` | Mensagem errada; nenhum teste cobria o ramo | Corrigido (#42) |
| D6 | Viatura voltando para a base que chegava a um cruzamento fora da rota ficava com a rota velha: nada recalculava a volta | `ViaturaService.Chegada` (ramo de retorno), hoje `RetornoService.Chegada` | A maquete segue uma rota que não sai de onde a viatura está; na emergência o mesmo caso já era tratado pela RN10 | Corrigido no PR final, com teste que falhava antes |
| D7 | O `CautelaSeg` do `appsettings.json` nunca chegava à maquete, embora o contrato prometa `cautelaSeg` no `pode-atravessar` | `SemaforoService.PodeAtravessar`, `PodeAtravessarResponse` | A maquete tinha de supor 1 s; mudar a configuração não tinha efeito (RNF12) | Corrigido no PR final, com teste de service e de API |
| D8 | Viatura que chegava ao local sem rota calculada (a AMB-01 pode ser dirigida à mão) começava o atendimento ainda marcada como "sem caminho"; no trecho 2 ela passava direto pela falha, sem o aviso e a espera de 1 s da RN13 | `ViaturaService.ChegouAoDestino` | Mostrava "sem caminho" durante o atendimento e pulava a regra no trecho 2 | Corrigido no PR final (a chegada apaga a rota e a marca), com teste que falhava antes; achado ao investigar a última mutação que sobrevivia |

## 2. Code smells no código de produção

| # | Smell | Onde | Risco | Situação |
|---|---|---|---|---|
| P1–P7, P10, P12, P13, P15–P17 | Formatação, duplicações, números e strings mágicas, `Epsilon` duplicado, efeito antes de validar, camadas, código morto, defensivos, mensagens | vários | — | Corrigidos (#19 a #42) |
| P8 | Classe grande: `ViaturaService` com 352 linhas e três responsabilidades | `ViaturaService` | Cada mudança arriscava as outras responsabilidades | Corrigido no PR final: a volta à base foi para o `RetornoService`; o `ViaturaService` ficou com movimento e atendimento e ganhou `RefazerRota`, usado pela falha e pelo relógio (o `FalhaService` deixou de depender do `CorredorService`) |
| P9 | Métodos longos (`Registrar` com 75 linhas, `IniciarTrecho` com 87) | `OcorrenciaService`, `CorredorService` | Várias etapas num bloco só | Corrigido (#49, #50), com testes novos antes de mover o código |
| P11 | Detecção frágil do texto em inglês por `"The "`, `"A non-empty"` e `"request"` | `ValidacaoExtensao` | Mensagem nova do framework passaria em inglês | Corrigido no PR final: o framework é configurado para não mandar o texto em inglês (`AllowInputFormatterExceptionMessages = false` e sem o `[Required]` implícito), e a extensão só traduz o que vem sem texto |
| P14 | Guardas redundantes | `OcorrenciaService`, `FalhaService` | Ruído | Corrigido em parte (#33); a guarda `v.IndoPara != id` do `FalhaService` fica (ver seção 4) |
| P18 | A `Chegada` não confere se o cruzamento é vizinho do anterior | `ViaturaService.Chegada` | Estado pode "pular" cruzamentos | **Decidido: não vira regra.** Se um sensor da maquete perder um cruzamento, recusar a chegada deixaria a API presa na posição antiga enquanto a viatura anda. A chegada fora da rota já refaz o trecho (RN10) e, depois do D6, também a volta à base. A decisão ficou escrita no código |
| P19 | `Cidade.Reiniciar` guardava em `Bases` uma base em cruzamento que não existe | `Cidade.cs` | A maquete recebia uma base fora do mapa | Corrigido no PR final: a base é descartada com aviso RNF12 no log |
| P20 | Contagem por requisito (`Contar`, `ObterContagem`, `Cidade.Contagem`) herdada do protótipo: calculada a cada evento e troca de semáforo, mas nenhuma rota a devolve | `LogEventosService`, `SemaforoService`, `CorredorService`, `ViaturaService` | Código e custo sem uso; só os testes liam | Removida no PR final (a maquete conta pelas tags do log), junto com 5 constantes de `Tags` que ficaram sem uso |
| P21 | Código morto no retorno: o ramo de patrulha do `ChegouNaBase` nunca roda (só reserva entra em retorno), duas atribuições repetiam o que quem chama já garante, e o `LimparRota` do `VoltarAPatrulha` ficou repetido depois do conserto do D8 | `ViaturaService`, `RetornoService` | Leitura enganosa | Removido no PR final (achado pela mutação) |
| P22 | Interfaces expunham métodos que ninguém de fora chama | `IViaturaService` (`Obter`, `TerminarServico`, `IniciarRetorno`, `ChegouNaBase`, `VoltarAPatrulha`), `ICorredorService.VerificarConflito`, `IMalhaService.Vizinho` | Contrato maior que o uso; convida a chamar por fora | Corrigido no PR final |
| P23 | Strings soltas em produção: preposição escolhida por texto (`"a"`, `"por"`...), caso de uso do log deduzido do texto da URL (`"/saida"`, `"/ocorrencias"`), listas escritas à mão nas mensagens (`"1, 2 ou 3"`, `"Ambulancia ou Bombeiros"`), `"GET"` | `ViaturaService`, `RegistroChamadaFilter`, `OcorrenciaService`, `LogController` | Erro de digitação ou rota renomeada passam sem o compilador avisar; mensagem desatualiza quando a regra muda | Corrigido no PR final: enum `Preposicao`, tipo do controller, listas montadas das constantes e do enum, `HttpMethods.Get` |
| P24 | Helper de texto estático dentro de um service e usado por outro (`ViaturaService.NomeBase`, `SemaforoService.NomeEixo`); "A, B e C" escrito duas vezes de jeitos diferentes | `ViaturaService`, `SemaforoService`, `SimulacaoService`, `OcorrenciaService` | Dependência escondida entre services; três viaturas ocupadas saíam "A e B e C" | Corrigido no PR final: `TextoDoLog` |
| P25 | Código duplicado: o mesmo laço duas vezes no `HospitalMaisProximo` | `MalhaService` | Duas cópias para manter | Corrigido no PR final: `MaisProximo` |
| P26 | Formatação: linhas em branco faltando (duas vieram dos PRs #49 e #50) e alinhamento com espaços | `OcorrenciaService`, `MalhaService`, `CorredorService`, `GlobalExceptionHandler` | Leitura | Corrigido no PR final |
| P27 | Sugestões do Visual Studio: 117 avisos de nível informação (coleções no formato antigo, construtores que podem ser primários, parâmetro sem uso no `LogController`, `public partial class Program` que o .NET 10 dispensa, log que monta os argumentos sem checar o nível) | todo o projeto | Ruído no editor e código mais longo que o necessário | Corrigido no PR final: `dotnet format --verify-no-changes --severity info` sai limpo. O construtor primário mantém os campos `readonly` |
| P28 | O `SimulacaoService` ficava fora da cobertura com a justificativa de que "não tem regra de negócio", mas ele valida a velocidade (RNF04) e avisa a configuração descartada (RNF12); o `Controlar` não tinha teste | `coverlet.runsettings` | Regra sem teste e fora do portão | Corrigido no PR final: entra na cobertura e ganhou testes |
| P29 | Pacote de teste sem uso (`Microsoft.Extensions.TimeProvider.Testing`) | `CorredorVerde.Tests.csproj` | Dependência à toa | Removido no PR final |
| P30 | Limites do log (3000 guardados, 300 listados) privados e sem teste | `LogEventosService` | Mudança silenciosa no que a maquete recebe | Corrigido no PR final: constantes públicas e testes |

## 3. Smells nos testes

| # | Smell | Situação |
|---|---|---|
| T1 | Números mágicos de tempo | Corrigido (#41 e PR final): tempos em `TemposDeTeste`, constantes locais para os valores próprios de cada teste (ex.: os 5 s e 1 s da RNF12) |
| T2 | Valores importantes escondidos | Corrigido (#40 e PR final): ids, bases e hospitais (`LugaresDeTeste`), rotas da API (`RotasDaApi`), tags (`Tags`) e tipos (`nameof(TipoViatura.X)`) |
| T3 | Nome genérico (`var f`) | Corrigido (#34) |
| T4 | Comparação de mensagem exata (21 usos) | Corrigido no PR final: `ConferirNoLog(tag, trechos)` confere a regra e os trechos que importam; erros conferem o trecho que carrega a regra |
| T5 | Teste de ponta a ponta com 13 `Assert` | Corrigido no PR final: três testes, um por etapa (chegada ao local, ida ao hospital, encerramento) |
| T6 | Vários Act + Assert em sequência | Corrigido no PR final: `Theory` com os instantes de tempo ou testes separados (semáforo, relógio, hospital, corredor) |
| T7 | Fronteiras faltando | Corrigido (#20, #45 e PR final): velocidade 0, 3 e 8, limites do log |
| T8 | Teste de infraestrutura como regra | Verificado: `LogApiTests` prova o RNF05 e `SimulacaoApiTests` a parte da API do RNF08; os dois ficam, com as contagens tiradas da própria cidade |
| T9 | Assertiva fraca (`NotNull`, `NotEmpty`) | Corrigido no PR final: verificação do valor esperado; nos helpers, exceção com mensagem clara |
| T10 | Preparação longa no `ViaturaServiceTests` | Corrigido no PR final: helpers no `CidadeFactory`; os testes de volta à base foram para o `RetornoServiceTests` |
| T11 | Testes repetidos | Corrigido (#13, #22); reavaliado no fim, sem repetição |
| T12 | Comparação com texto inventado pelo helper (`"nenhuma"`, `"sem caminho"`, `"AMB-01 (LO)"`) | Corrigido no PR final: helpers tipados (`ReservasDe`, `Rota.Cruzamentos()`) |
| T13 | Índice escondido (`Cidade.Ocorrencias[0]`) | Corrigido no PR final: `OcorrenciaAtual()` |
| T14 | Código morto nos helpers (`ajustarServicos`, `Emergencias`, `LerLog`, `SemaforoDe` no `ApiFactory`) | Removido no PR final |
| T15 | Lacunas achadas pela mutação | Corrigido no PR final: os casos de teste passaram de 91 para 164 com testes novos (volta à base, pausa e velocidade, falha no destino e na entrada do cruzamento, hospital passando pela falha, limites do log, mensagens de recusa, saída entre não vizinhos, viatura inexistente) |
| T16 | RNF02 sem teste automático | Corrigido no PR final: uma hora de simulação com emergências e falhas, conferindo a RN01 e a RN02 a cada passo |

**Política para strings nos testes** (decidida no PR final): valores com papel no cenário têm nome (`IdsDasViaturas`, `LugaresDeTeste`, `TemposDeTeste`, `RotasDaApi`, `Tags`); as coordenadas da grade (C1 a C20) ficam escritas, porque são o próprio desenho do cenário e um nome como `C12 = "C12"` não diria nada; mensagens são conferidas por trecho. `DisplayName` e `Trait` são documentação do teste e ficam em texto.

## 4. Decisões aceitas (sem mudança)

- **Gênero pelo nome da base:** o `TextoDoLog` trata como masculino o nome que começa com "Quartel". A configuração não traz o gênero; uma base nova com nome masculino diferente sairia com artigo feminino.
- **Mutações equivalentes, analisadas e fora da rodada:** as guardas `v.IndoPara != id` e `r.Cruzamento != v.Base` no ramo de retorno do `FalhaService` (a volta refeita sai igual) e o `LiberarTodas` do `ChegouAoDestino` (o último cruzamento já foi liberado na chegada). Ficam como atalho e garantia, sem mudar o resultado.
- **Requisitos de tela (RNF09, RNF10):** conferidos pelo roteiro manual no README da maquete.

## 5. Números do fechamento

- Testes: 164 passando (eram 91 no começo do PR final e 82 antes do P9).
- Cobertura dos services, agora com o `SimulacaoService` (portão do CI: 80% das linhas): 99,6% das linhas e 97,8% dos ramos (antes: 93,8% e 84,5%).
- Mutação, rodada final: 125 quebras em 12 arquivos; 104 pegas de primeira; as 21 que sobreviveram viraram 20 testes novos e o defeito D8. Antes de mover código, mais 37 quebras no retorno, no `Program.cs` e no filtro de log (as 21 do retorno que passavam viraram os testes do `RetornoServiceTests`). No fim, nenhuma quebra da rodada passa sem teste falhar.
- `dotnet build` sem avisos e `dotnet format --verify-no-changes --severity info` sem sugestões.
- Defeitos reais: 8 (D1 a D8), todos com teste que falhava antes do conserto.
