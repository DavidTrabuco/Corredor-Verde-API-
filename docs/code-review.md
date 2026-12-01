# Code review — Corredor Verde API

Revisão feita em PRs pequenos, um por problema. Cada item diz o que foi encontrado, onde, o risco, e se foi **corrigido** (com o PR) ou está **pendente**. A lista completa de smells, com a situação de cada um, está em `docs/revisao-de-smells.md`.

## 1. Defeitos reais (comportamento errado, não só estilo)

| # | O que foi encontrado | Onde | Risco | Situação |
|---|---|---|---|---|
| D1 | Erro 400 com texto em inglês quando falta `eixo` ou ele é inválido | `ValidacaoExtensao` | Viola o RNF04 (mensagens em português); a maquete mostra texto em inglês | Corrigido (#26), com teste |
| D2 | Cruzamento em branco gerava "Cruzamento  não existe" (dois espaços) | `MalhaService.ObterCruzamento` | Mensagem confusa ao usuário da API | Corrigido (#29), com teste |
| D3 | `IniciarTrecho` preenchia `viatura.Rota` antes de conferir a ocorrência, e a rota ficava para trás após a exceção | `CorredorService.IniciarTrecho` | Viatura com rota fantasma e estado inconsistente (RN06) | Corrigido (#36), com teste que falhava antes |
| D4 | Hospital inexistente ou viatura sem base válida eram descartados em silêncio no reinício | `Cidade.Reiniciar` | Configuração errada passava sem aviso (RNF12) | Corrigido (#37): o reinício devolve avisos e eles vão ao log |
| D5 | O log da RN15 escrevia "AMB-01 a sem caminho" | `OcorrenciaService.Registrar` | Mensagem errada no log; nenhum teste cobria esse ramo | Corrigido (#42), com teste |

## 2. Code smells no código de produção

| # | Smell | Onde | Risco | Situação |
|---|---|---|---|---|
| P1 | Falta linha em branco entre métodos | `ViaturaService` | Leitura | Corrigido (#19) |
| P2 | Código duplicado: `LiberarTodas` + `IniciarTrecho` repetidos na chegada | `ViaturaService` | Duas cópias para manter | Corrigido (#19, `RefazerTrecho`) |
| P3 | Código duplicado: montagem da rota em dois services | `ViaturaService`, `CorredorService` | Mudar a regra em um lugar só | Corrigido (#30) |
| P4 | Código duplicado: blocos que zeram o estado da viatura | `ViaturaService` | Esquecer um campo em um dos blocos | Corrigido (#25) |
| P5 | Números mágicos (trechos 1/2, espera, criticidade, velocidades) | vários | Valor sem significado | Corrigido (#24, #32) |
| P6 | Strings mágicas (chaves do `JaLogado`, tags de log) | 8 arquivos | Erro de digitação silencioso | Corrigido (#35, #39) |
| P7 | `Epsilon` declarado duas vezes | `SemaforoService`, `TemporizadorService` | Os dois podem divergir | Corrigido (#28) |
| P10 | Efeito colateral antes de validar | `CorredorService.IniciarTrecho` | Ver D3 | Corrigido (#36) |
| P11 | Mensagem em inglês e detecção frágil por `"The "` | `ValidacaoExtensao` | Ver D1 | Corrigido (#26) |
| P12 | `Domain` importava DTO da `Application` | `ISimulacaoService` | Camada de dentro dependia da de fora | Corrigido (#31) |
| P13 | Código morto (`RegraDeNegocioException`, 422 do handler) | `Domain/Exceptions`, `GlobalExceptionHandler` | Confusão sobre o que a API devolve | Corrigido (#27) |
| P14 | Guardas redundantes | `OcorrenciaService`, `FalhaService` | Ruído; ver nota | Corrigido em parte (#33) |
| P15 | Defensivos que a API nunca aciona (`?? string.Empty`) | `ViaturaService.Obter`, `OcorrenciaService` | Ruído que esconde o contrato | Corrigido (#29, #42) |
| P16 | Mensagens com espaço duplo e gramática | `MalhaService`, `OcorrenciaService` | Ver D2 e D5 | Corrigido (#29, #42) |
| P17 | Configuração inválida descartada em silêncio | `Cidade.Reiniciar` | Ver D4 | Corrigido (#37) |
| **P8** | Classe grande: 352 linhas e 3 responsabilidades (movimento, atendimento e retorno à base) | `ViaturaService` | Difícil de entender e de testar por partes; cada mudança arrisca as outras duas responsabilidades | **Pendente.** Plano: separar o retorno à base (`TerminarServico`, `IniciarRetorno`, `ChegouNaBase`, `VoltarAPatrulha`) em outro service |
| **P9** | Métodos longos | `OcorrenciaService.Registrar` (linhas 33 a 107), `CorredorService.IniciarTrecho` (a partir da linha 27) | Várias etapas (validar, escolher viatura, criar a ocorrência, calcular o hospital, abrir corredor) num bloco só | **Pendente.** Plano: extrair uma etapa por método, com o nome da regra |
| **P18** | A `Chegada` não confere se o cruzamento informado é vizinho da posição anterior (só a `Saida` confere, na linha 47) | `ViaturaService.Chegada` (linha 106) | A maquete pode avisar uma chegada impossível e o estado da viatura pula cruzamentos | **Decisão do time:** vira regra com erro 400/409, ou fica como está porque a maquete é confiável |
| **P19** | `Cidade.Reiniciar` ainda adiciona à lista `Bases` uma base em cruzamento que não existe (linhas 93 e 94), embora a viatura já ignore essa base | `Cidade.cs` | Lista de bases fica com item inútil; o aviso do #37 já avisa, mas o dado fica | **Pendente**, baixo risco |

Sobre o P14: a guarda `v.IndoPara != id` do `FalhaService` **foi mantida** de propósito. Nenhum teste distingue o caso, e removê-la pode mudar o comportamento de quem já está entrando no cruzamento em falha.

## 3. Smells nos testes

| # | Smell | Onde | Situação |
|---|---|---|---|
| T1 | Números mágicos de tempo | `SemaforoServiceTests`, `TemporizadorServiceTests`, `ViaturaApiTests` | Corrigido em parte (#41): constantes em `TemposDeTeste`. Sobraram alguns `Avancar(2.0)`, `3.0`, `3.5`, `0.5`, `0.6` |
| T2 | Ids de viatura escritos à mão | 8 arquivos | Corrigido (#40): `IdsDasViaturas` |
| T3 | Variável `f` genérica em 330 pontos | 8 arquivos | Corrigido (#34): `cenario` |
| T7 | Faltava fronteira da criticidade | `OcorrenciaServiceTests` | Corrigido em parte (#20); RN11 por criticidade no #45 |
| T11 | Testes repetidos | suíte inteira | Corrigido em parte (#13, #22) |
| **T4** | Comparação de mensagem exata: 21 usos de `LogTem("texto completo")` | vários | **Pendente.** Risco: o teste quebra por mudança de redação, não de regra. Plano: conferir só o trecho que carrega a regra |
| **T5** | Teste de ponta a ponta com 13 `Assert` | `ViaturaApiTests` | **Pendente.** Plano: dividir ou assumir como ponta a ponta |
| **T6** | Vários Act + Assert em sequência | `SemaforoServiceTests` (RN03, linha 58; RN02, linha 32) | **Pendente.** Plano: um `Theory` com os instantes de tempo |
| **T8** | Testes de API que só confirmam formato ou status | `LogApiTests`, `SimulacaoApiTests` | **Pendente**, a conferir. A cobertura exigida pelo CI vem só dos services, então esses testes não pesam no portão |
| **T9** | Assertiva fraca (`NotNull`/`NotEmpty`) em 13 pontos | vários | **Pendente.** A maioria é guarda antes de outras verificações; revisar um a um |
| **T10** | Preparação longa em `ViaturaServiceTests` (285 linhas, 14 testes) | `ViaturaServiceTests` | **Pendente.** Plano: mover trechos para helpers do `CidadeFactory` |

Verificado e **sem problema**: não há `Task.Delay`, `Thread.Sleep`, `DateTime.Now` nem `Random` nos testes (o tempo é simulado); não há mocks; cada teste cria a sua própria cidade, sem estado compartilhado.

## 4. Resumo

- Os PRs de revisão mesclados vão do #18 ao #45; eles corrigiram 5 defeitos reais, cada um com teste que falhava antes.
- Suíte de **82 testes**; cobertura de linhas dos services acima do mínimo de 80% do CI.
- **Pendentes:** P8, P9, P19, T4, T5, T6, T8, T9, T10 e a decisão do P18.
- O exercício das sabotagens está em `docs/resumo-das-sabotagens.md`.
