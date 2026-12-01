using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // Aqui a ocorrência é registrada de verdade (Emergencias.Registrar), do jeito que a API faz.
    public class OcorrenciaServiceTests
    {
        [Fact(DisplayName = "RN15 · Com a mesma distância, a viatura da patrulha atende antes da reserva")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveEscolherAPatrulha_QuandoADistanciaEmpata()
        {
            // Arrange: AMB-01 (patrulha) e AMB-02 (reserva) estão as duas na Base do SAMU (C11)
            var cenario = CidadeFactory.Criar();

            // Act: emergência em C15, a 4 quarteirões das duas
            var ocorrencia = cenario.Emergencias.Registrar("Ambulancia", "C15", 1);

            // Assert: vai a AMB-01, AMB-02 continua livre na base, e o log explica a escolha
            Assert.Equal(IdsDasViaturas.AmbulanciaPatrulha, ocorrencia.ViaturaId);
            Assert.Equal(ModoViatura.Emergencia, cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).Modo);
            Assert.Equal(ModoViatura.Reserva, cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Modo);
            Assert.Equal("C11", cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Cruzamento);
            Assert.Single(cenario.Cidade.Ocorrencias);
            Assert.True(cenario.LogTem("AMB-01 é a viatura livre mais perto de C15 (4 quarteirões; AMB-02 a 4 quarteirões)."));
        }

        [Fact(DisplayName = "RN15 · Vai a viatura livre mais perto do local, mesmo sendo a de reserva")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveEscolherAMaisPerto_QuandoReservaEstaMaisPerto()
        {
            // Arrange: AMB-02 (reserva) está em C14, ao lado do local; AMB-01 está na base (C11)
            var cenario = CidadeFactory.Criar();
            cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Cruzamento = "C14";

            // Act: emergência em C15
            var ocorrencia = cenario.Emergencias.Registrar("Ambulancia", "C15", 1);

            // Assert: vai a AMB-02, que sai da reserva
            Assert.Equal(IdsDasViaturas.AmbulanciaReserva, ocorrencia.ViaturaId);
            Assert.True(cenario.LogTem("AMB-02 é a viatura livre mais perto de C15 (1 quarteirão; AMB-01 a 4 quarteirões), sai da reserva."));
        }

        [Fact(DisplayName = "RN15 · A viatura que não tem caminho até o local aparece no log como 'sem caminho', e não 'a sem caminho'")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "RNF04")]
        public void Registrar_DeveEscreverSemCaminho_QuandoOutraViaturaNaoAlcancaOLocal()
        {
            // Arrange: a coluna C3, C8, C13, C18 está em falha, então AMB-01 (na base, C11) não alcança C15; AMB-02 está em C14
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
            cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Cruzamento = "C14";

            // Act
            var ocorrencia = cenario.Emergencias.Registrar("Ambulancia", "C15", 1);

            // Assert: vai a AMB-02, e o log diz que AMB-01 está sem caminho
            Assert.Equal(IdsDasViaturas.AmbulanciaReserva, ocorrencia.ViaturaId);
            Assert.True(cenario.LogTem("AMB-02 é a viatura livre mais perto de C15 (1 quarteirão; AMB-01 sem caminho), sai da reserva."));
        }

        [Fact(DisplayName = "RN04 · A ambulância já nasce com o hospital mais próximo definido")]
        [Trait("Requisito", "RN04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveDefinirOHospital_QuandoEAmbulancia()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: emergência em C15; o hospital mais perto é o Hospital Sul (C18)
            var ocorrencia = cenario.Emergencias.Registrar("Ambulancia", "C15", 1);

            // Assert
            Assert.Equal("Hospital Sul", ocorrencia.Hospital?.Nome);
            Assert.True(cenario.LogTem("OC-001 registrada em C15 (criticidade 1) para AMB-01. Trechos: C11 → C15 → Hospital Sul."));
        }

        [Fact(DisplayName = "RN04 · A ambulância já nasce com a previsão do trecho 2 (do local ao hospital)")]
        [Trait("Requisito", "RN04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveMontarAPrevisaoDoTrecho2_QuandoEAmbulancia()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: emergência em C15; o hospital é o Hospital Sul, em C18
            cenario.Emergencias.Registrar("Ambulancia", "C15", 1);

            // Assert: a previsão começa no local e termina no hospital
            var previsao = cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).Previsao;
            Assert.Equal("C15", previsao.First());
            Assert.Equal("C18", previsao.Last());
        }

        [Fact(DisplayName = "RN12 · Cada ocorrência recebe a próxima ordem de registro (é ela que desempata os corredores)")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveNumerarAsOcorrenciasEmSequencia()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: duas emergências, uma para cada ambulância
            var primeira = cenario.Emergencias.Registrar("Ambulancia", "C15", 1);
            var segunda = cenario.Emergencias.Registrar("Ambulancia", "C8", 1);

            // Assert
            Assert.Equal(1, primeira.Ordem);
            Assert.Equal(2, segunda.Ordem);
        }

        [Fact(DisplayName = "RN13 · Quem estava sem rota recomeça do zero: avisa e espera, em vez de passar direto pela falha")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveAvisarSemCaminho_QuandoAViaturaEscolhidaEstavaSemRota()
        {
            // Arrange: a coluna C3, C8, C13, C18 está em falha e a AMB-01 ficou marcada como sem rota de um serviço anterior
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
            var ambulancia = cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha);
            ambulancia.SemRota = true;

            // Act
            cenario.Emergencias.Registrar("Ambulancia", "C15", 1);

            // Assert: a marca antiga foi apagada; a viatura avisa, fica sem rota e espera 1 s antes de tentar de novo
            Assert.True(ambulancia.SemRota);
            Assert.Empty(ambulancia.Rota);
            Assert.True(cenario.LogTem("Sem caminho de C11 até C15: semáforos em falha bloqueiam a passagem. AMB-01 foi avisada e aguarda."));
        }

        // A RN11 não depende da gravidade: nenhuma das três criticidades dá hospital aos bombeiros
        [Theory(DisplayName = "RN11 · Os bombeiros vão só até o local, sem hospital, em qualquer criticidade")]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [Trait("Requisito", "RN11")]
        [Trait("Requisito", "UC03")]
        public void Registrar_NaoDeveDefinirHospital_QuandoSaoBombeiros(int criticidade)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var ocorrencia = cenario.Emergencias.Registrar("Bombeiros", "C15", criticidade);

            // Assert
            Assert.Equal(IdsDasViaturas.BombeirosPatrulha, ocorrencia.ViaturaId);
            Assert.Null(ocorrencia.Hospital);
            Assert.True(cenario.LogTem($"OC-001 registrada em C15 (criticidade {criticidade}) para BOM-01. Bombeiros vão só até o local."));
        }

        [Fact(DisplayName = "UC03 · Sem viatura livre do tipo pedido, a emergência é recusada")]
        [Trait("Requisito", "UC03")]
        [Trait("Requisito", "RNF04")]
        public void Registrar_DeveRecusar_QuandoNaoHaViaturaLivre()
        {
            // Arrange: as duas ambulâncias já estão em emergência
            var cenario = CidadeFactory.Criar();
            cenario.Emergencias.Registrar("Ambulancia", "C15", 1);
            cenario.Emergencias.Registrar("Ambulancia", "C8", 1);

            // Act
            var erro = Assert.Throws<ConflitoException>(() => cenario.Emergencias.Registrar("Ambulancia", "C5", 1));

            // Assert: a mensagem diz quem está ocupado e nenhuma ocorrência nova foi criada
            Assert.Equal("AMB-01 e AMB-02 estão ocupadas. Espere uma delas terminar.", erro.Message);
            Assert.Equal(2, cenario.Cidade.Ocorrencias.Count);
        }

        // Os dois lados da fronteira: 0 e -1 ficam abaixo do mínimo (1) e 4 fica acima do máximo (3)
        [Theory(DisplayName = "RNF04 · Criticidade fora de 1 a 3 é recusada sem mexer na cidade")]
        [InlineData(-1)]
        [InlineData(0)]
        [InlineData(4)]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveRecusar_QuandoCriticidadeEstaForaDoLimite(int criticidade)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Emergencias.Registrar("Ambulancia", "C15", criticidade));

            // Assert: a mensagem cita o valor recusado e nada foi alterado
            Assert.Contains($"Criticidade {criticidade} inválida", erro.Message);
            Assert.Empty(cenario.Cidade.Ocorrencias);
            Assert.Equal(ModoViatura.Patrulha, cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).Modo);
        }

        [Theory(DisplayName = "RNF04 · Criticidade 1 e 3, os extremos permitidos, são aceitas")]
        [InlineData(1)]
        [InlineData(3)]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveAceitar_QuandoCriticidadeEstaNoLimite(int criticidade)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var ocorrencia = cenario.Emergencias.Registrar("Ambulancia", "C15", criticidade);

            // Assert
            Assert.Equal(criticidade, ocorrencia.Criticidade);
            Assert.Single(cenario.Cidade.Ocorrencias);
        }

        [Fact(DisplayName = "RNF04 · Tipo de viatura desconhecido é recusado")]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveRecusar_QuandoTipoEInvalido()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Emergencias.Registrar("Helicoptero", "C15", 1));

            // Assert
            Assert.Equal("Tipo de viatura Helicoptero inválido: use Ambulancia ou Bombeiros.", erro.Message);
            Assert.Empty(cenario.Cidade.Ocorrencias);
        }

        [Fact(DisplayName = "RNF04 · Cruzamento que não existe na malha é recusado")]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveRecusar_QuandoCruzamentoNaoExiste()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Emergencias.Registrar("Ambulancia", "C99", 1));

            // Assert
            Assert.Equal("Cruzamento C99 não existe na malha.", erro.Message);
            Assert.Empty(cenario.Cidade.Ocorrencias);
        }
    }
}
