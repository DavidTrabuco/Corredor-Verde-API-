using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // Aqui a ocorrência é registrada de verdade (Emergencias.Registrar), do jeito que a API faz.
    // As duas ambulâncias começam na Base do SAMU (C11), a 4 quarteirões de C15.
    public class OcorrenciaServiceTests
    {
        // O tipo chega como texto pela API
        private const string Ambulancia = nameof(TipoViatura.Ambulancia);
        private const string Bombeiros = nameof(TipoViatura.Bombeiros);

        [Fact(DisplayName = "RN15 · Com a mesma distância, a viatura da patrulha atende antes da reserva")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveEscolherAPatrulha_QuandoADistanciaEmpata()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: emergência em C15
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: vai a AMB-01, AMB-02 continua livre na base, e o log explica a escolha
            Assert.Equal(IdsDasViaturas.AmbulanciaPatrulha, ocorrencia.ViaturaId);
            Assert.Equal(ModoViatura.Emergencia, cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).Modo);
            Assert.Equal(ModoViatura.Reserva, cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Modo);
            Assert.Equal(LugaresDeTeste.BaseDoSamu, cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Cruzamento);
            Assert.Single(cenario.Cidade.Ocorrencias);
            cenario.ConferirNoLog(Tags.RN15, $"{IdsDasViaturas.AmbulanciaPatrulha} é a viatura livre mais perto de C15",
                $"(4 quarteirões; {IdsDasViaturas.AmbulanciaReserva} a 4 quarteirões)");
        }

        [Fact(DisplayName = "RN15 · Vai a viatura livre mais perto do local, mesmo sendo a de reserva")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveEscolherAMaisPerto_QuandoReservaEstaMaisPerto()
        {
            // Arrange: AMB-02 (reserva) está em C14, ao lado do local
            var cenario = CidadeFactory.Criar();
            cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Cruzamento = "C14";

            // Act: emergência em C15
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: vai a AMB-02, que sai da reserva
            Assert.Equal(IdsDasViaturas.AmbulanciaReserva, ocorrencia.ViaturaId);
            cenario.ConferirNoLog(Tags.RN15, $"{IdsDasViaturas.AmbulanciaReserva} é a viatura livre mais perto de C15",
                $"(1 quarteirão; {IdsDasViaturas.AmbulanciaPatrulha} a 4 quarteirões)", "sai da reserva");
        }

        [Fact(DisplayName = "RN15 · Quem está voltando para a base também está livre e pode ser escolhido")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveEscolherQuemEstaVoltando_QuandoElaEstaMaisPerto()
        {
            // Arrange: BOM-02 encerrou um atendimento em C15 e está voltando para o Quartel, onde está a BOM-01 (patrulha)
            var cenario = CidadeFactory.Criar();
            cenario.ColocarReservaVoltandoParaABase("C15");

            // Act: emergência em C10, vizinho de C15
            var ocorrencia = cenario.Emergencias.Registrar(Bombeiros, "C10", 2);

            // Assert: vai a BOM-02 (1 quarteirão), e o log diz que ela estava voltando
            Assert.Equal(IdsDasViaturas.BombeirosReserva, ocorrencia.ViaturaId);
            cenario.ConferirNoLog(Tags.RN15, $"{IdsDasViaturas.BombeirosReserva} é a viatura livre mais perto de C10",
                $"(1 quarteirão; {IdsDasViaturas.BombeirosPatrulha} a 2 quarteirões)", "estava voltando à base");
        }

        [Fact(DisplayName = "RN15 · Quem está andando numa rua conta também o quarteirão que falta até o próximo cruzamento")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveContarOQuarteiraoQueFalta_QuandoAViaturaEstaNumaRua()
        {
            // Arrange: AMB-02 saiu da base e está na rua de C11 para C12; AMB-01 continua na base
            var cenario = CidadeFactory.Criar();
            cenario.Frota.Saida(IdsDasViaturas.AmbulanciaReserva, de: LugaresDeTeste.BaseDoSamu, para: "C12");

            // Act: emergência em C13
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C13", 1);

            // Assert: as duas ficam a 2 quarteirões (o resto da rua até C12, mais um), e no empate vai a da patrulha
            Assert.Equal(IdsDasViaturas.AmbulanciaPatrulha, ocorrencia.ViaturaId);
            cenario.ConferirNoLog(Tags.RN15, $"(2 quarteirões; {IdsDasViaturas.AmbulanciaReserva} a 2 quarteirões)");
        }

        [Fact(DisplayName = "RN15 · No empate, vale ser da patrulha, e não a ordem dos ids")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveEscolherAPatrulha_QuandoAReservaTemOIdMenor()
        {
            // Arrange: papéis trocados na configuração; aqui a AMB-01 é a reserva e a AMB-02 é a patrulha, as duas na base
            var cenario = CidadeFactory.Criar(opcoes =>
            {
                foreach (var viatura in opcoes.Viaturas)
                {
                    if (viatura.Id == IdsDasViaturas.AmbulanciaPatrulha)
                        viatura.Papel = PapelViatura.Reserva;
                    else if (viatura.Id == IdsDasViaturas.AmbulanciaReserva)
                        viatura.Papel = PapelViatura.Patrulha;
                }
            });

            // Act
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: vai a AMB-02, que nesta configuração é a da patrulha
            Assert.Equal(IdsDasViaturas.AmbulanciaReserva, ocorrencia.ViaturaId);
        }

        [Fact(DisplayName = "RN15 · A viatura que não tem caminho até o local aparece no log como 'sem caminho', e não 'a sem caminho'")]
        [Trait("Requisito", "RN15")]
        [Trait("Requisito", "RNF04")]
        public void Registrar_DeveEscreverSemCaminho_QuandoOutraViaturaNaoAlcancaOLocal()
        {
            // Arrange: a coluna C3, C8, C13, C18 está em falha, então AMB-01 (em C11) não alcança C15; AMB-02 está em C14
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
            cenario.PegarViatura(IdsDasViaturas.AmbulanciaReserva).Cruzamento = "C14";

            // Act
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: vai a AMB-02, e o log diz que AMB-01 está sem caminho
            Assert.Equal(IdsDasViaturas.AmbulanciaReserva, ocorrencia.ViaturaId);
            cenario.ConferirNoLog(Tags.RN15, $"(1 quarteirão; {IdsDasViaturas.AmbulanciaPatrulha} sem caminho)");
        }

        [Fact(DisplayName = "RN04 · A ambulância já nasce com o hospital mais próximo definido")]
        [Trait("Requisito", "RN04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveDefinirOHospital_QuandoEAmbulancia()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: emergência em C15; o hospital mais perto é o Hospital Sul
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert
            Assert.Equal(LugaresDeTeste.NomeDoHospitalSul, ocorrencia.Hospital?.Nome);
            cenario.ConferirNoLog(Tags.RN04, $"{ocorrencia.Id} registrada em C15 (criticidade 1) para {IdsDasViaturas.AmbulanciaPatrulha}",
                $"Trechos: {LugaresDeTeste.BaseDoSamu} → C15 → {LugaresDeTeste.NomeDoHospitalSul}");
        }

        [Fact(DisplayName = "RN04 · A ambulância já nasce com a previsão do trecho 2 (do local ao hospital)")]
        [Trait("Requisito", "RN04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveMontarAPrevisaoDoTrecho2_QuandoEAmbulancia()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act: emergência em C15
            cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: a previsão sai do local e desce até o Hospital Sul
            Assert.Equal(["C15", "C20", "C19", LugaresDeTeste.HospitalSul], cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).Previsao);
        }

        [Fact(DisplayName = "RN04 · Mesmo sem desvio até o hospital, a previsão do trecho 2 aparece, passando pelas falhas")]
        [Trait("Requisito", "RN04")]
        [Trait("Requisito", "RN13")]
        public void Registrar_DeveMontarAPrevisaoPassandoPelasFalhas_QuandoNaoHaDesvioAteOHospital()
        {
            // Arrange: os três vizinhos de C15 em falha
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C10", "C14", "C20");

            // Act
            cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: a previsão passa por C20, que está em falha, até o Hospital Sul
            Assert.Equal(["C15", "C20", "C19", LugaresDeTeste.HospitalSul], cenario.PegarViatura(IdsDasViaturas.AmbulanciaPatrulha).Previsao);
        }

        [Fact(DisplayName = "UC03 · A ocorrência guarda o momento da simulação em que foi registrada")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveGuardarOMomentoDoRegistro()
        {
            // Arrange: a simulação está em 12,5 s
            const double agoraSeg = 12.5;
            var cenario = CidadeFactory.Criar();
            cenario.Cidade.TempoSeg = agoraSeg;

            // Act
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert
            Assert.Equal(agoraSeg, ocorrencia.RegistradaEmSeg);
        }

        [Fact(DisplayName = "RN12 · Cada ocorrência recebe a próxima ordem de registro (é ela que desempata os corredores)")]
        [Trait("Requisito", "RN12")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveNumerarAsOcorrenciasEmSequencia()
        {
            // Arrange: AMB-01 já está atendendo a primeira emergência
            var cenario = CidadeFactory.Criar();
            var primeira = cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Act: segunda emergência, para a AMB-02
            var segunda = cenario.Emergencias.Registrar(Ambulancia, "C8", 1);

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
            cenario.Emergencias.Registrar(Ambulancia, "C15", 1);

            // Assert: a marca antiga foi apagada; a viatura avisa, fica sem rota e espera antes de tentar de novo
            Assert.True(ambulancia.SemRota);
            Assert.Empty(ambulancia.Rota);
            cenario.ConferirNoLog(Tags.RNF03, $"Sem caminho de {LugaresDeTeste.BaseDoSamu} até C15", $"{IdsDasViaturas.AmbulanciaPatrulha} foi avisada e aguarda");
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
            var ocorrencia = cenario.Emergencias.Registrar(Bombeiros, "C15", criticidade);

            // Assert
            Assert.Equal(IdsDasViaturas.BombeirosPatrulha, ocorrencia.ViaturaId);
            Assert.Null(ocorrencia.Hospital);
            cenario.ConferirNoLog(Tags.RN11, $"{ocorrencia.Id} registrada em C15 (criticidade {criticidade}) para {IdsDasViaturas.BombeirosPatrulha}",
                "Bombeiros vão só até o local");
        }

        [Fact(DisplayName = "UC03 · Sem viatura livre do tipo pedido, a emergência é recusada")]
        [Trait("Requisito", "UC03")]
        [Trait("Requisito", "RNF04")]
        public void Registrar_DeveRecusar_QuandoNaoHaViaturaLivre()
        {
            // Arrange: as duas ambulâncias já estão em emergência
            var cenario = CidadeFactory.Criar();
            cenario.Emergencias.Registrar(Ambulancia, "C15", 1);
            cenario.Emergencias.Registrar(Ambulancia, "C8", 1);

            // Act
            var erro = Assert.Throws<ConflitoException>(() => cenario.Emergencias.Registrar(Ambulancia, "C5", 1));

            // Assert: a mensagem diz quem está ocupado e nenhuma ocorrência nova foi criada
            Assert.Contains($"{IdsDasViaturas.AmbulanciaPatrulha} e {IdsDasViaturas.AmbulanciaReserva} estão ocupadas", erro.Message);
            Assert.Equal(2, cenario.Cidade.Ocorrencias.Count);
        }

        [Fact(DisplayName = "UC03 · Com uma viatura só do tipo pedido, a recusa fala dela no singular")]
        [Trait("Requisito", "UC03")]
        [Trait("Requisito", "RNF04")]
        public void Registrar_DeveRecusarNoSingular_QuandoAUnicaViaturaDoTipoEstaOcupada()
        {
            // Arrange: só a BOM-01 na configuração dos bombeiros, já ocupada
            var cenario = CidadeFactory.Criar(opcoes => opcoes.Viaturas.RemoveAll(v => v.Id == IdsDasViaturas.BombeirosReserva));
            cenario.Emergencias.Registrar(Bombeiros, "C15", 1);

            // Act
            var erro = Assert.Throws<ConflitoException>(() => cenario.Emergencias.Registrar(Bombeiros, "C5", 1));

            // Assert
            Assert.Contains($"{IdsDasViaturas.BombeirosPatrulha} está ocupada", erro.Message);
        }

        [Fact(DisplayName = "UC03 · Sem nenhuma viatura do tipo pedido na configuração, a recusa diz isso")]
        [Trait("Requisito", "UC03")]
        [Trait("Requisito", "RNF04")]
        public void Registrar_DeveRecusar_QuandoNaoHaViaturaDoTipoNaConfiguracao()
        {
            // Arrange: a configuração não tem bombeiros
            var cenario = CidadeFactory.Criar(opcoes => opcoes.Viaturas.RemoveAll(v => v.Tipo == TipoViatura.Bombeiros));

            // Act
            var erro = Assert.Throws<ConflitoException>(() => cenario.Emergencias.Registrar(Bombeiros, "C15", 1));

            // Assert
            Assert.Contains($"Não há viatura do tipo {Bombeiros}", erro.Message);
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
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Emergencias.Registrar(Ambulancia, "C15", criticidade));

            // Assert: a mensagem cita o valor recusado e as opções, e nada foi alterado
            Assert.Contains($"Criticidade {criticidade} inválida", erro.Message);
            Assert.Contains("use 1, 2 ou 3", erro.Message);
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
            var ocorrencia = cenario.Emergencias.Registrar(Ambulancia, "C15", criticidade);

            // Assert
            Assert.Equal(criticidade, ocorrencia.Criticidade);
            Assert.Single(cenario.Cidade.Ocorrencias);
        }

        [Fact(DisplayName = "RNF04 · Tipo de viatura desconhecido é recusado, e a mensagem diz os tipos aceitos")]
        [Trait("Requisito", "RNF04")]
        [Trait("Requisito", "UC03")]
        public void Registrar_DeveRecusar_QuandoTipoEInvalido()
        {
            // Arrange
            const string tipoInexistente = "Helicoptero";
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Emergencias.Registrar(tipoInexistente, "C15", 1));

            // Assert
            Assert.Contains($"Tipo de viatura {tipoInexistente} inválido", erro.Message);
            Assert.Contains($"{Ambulancia} ou {Bombeiros}", erro.Message);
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
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Emergencias.Registrar(Ambulancia, LugaresDeTeste.CruzamentoForaDaMalha, 1));

            // Assert
            Assert.Contains($"Cruzamento {LugaresDeTeste.CruzamentoForaDaMalha} não existe", erro.Message);
            Assert.Empty(cenario.Cidade.Ocorrencias);
        }
    }
}
