using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Exceptions;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // Botões da maquete: Pausar, Velocidade e Reiniciar
    public class SimulacaoServiceTests
    {
        [Fact(DisplayName = "RNF12 · O reinício anuncia no log quem patrulha e em que base fica cada reserva")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveAnunciarAsViaturasEAsBasesDasReservas()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert: o log recomeça com um evento só, que diz quem patrulha e onde está cada reserva
            var pronta = Assert.Single(cenario.Cidade.Log);
            Assert.Contains($"{IdsDasViaturas.AmbulanciaPatrulha} e {IdsDasViaturas.BombeirosPatrulha} patrulhando", pronta.Mensagem);
            Assert.Contains($"na {LugaresDeTeste.NomeDaBaseDoSamu} ({LugaresDeTeste.BaseDoSamu})", pronta.Mensagem);
            Assert.Contains($"no {LugaresDeTeste.NomeDoQuartel} ({LugaresDeTeste.QuartelDosBombeiros})", pronta.Mensagem);
        }

        [Fact(DisplayName = "RNF12 · Com uma viatura só na patrulha, o anúncio do reinício fala dela sem 'e' sobrando")]
        [Trait("Requisito", "RNF12")]
        public void Reiniciar_DeveAnunciarAPatrulhaSemConjuncao_QuandoHaUmaViaturaSo()
        {
            // Arrange: a configuração sem a BOM-01; só a AMB-01 patrulha
            var cenario = CidadeFactory.Criar(opcoes => opcoes.Viaturas.RemoveAll(v => v.Id == IdsDasViaturas.BombeirosPatrulha));

            // Act
            cenario.Simulacao.Reiniciar();

            // Assert
            var pronta = Assert.Single(cenario.Cidade.Log);
            Assert.Contains($"Simulação pronta: {IdsDasViaturas.AmbulanciaPatrulha} patrulhando;", pronta.Mensagem);
        }

        [Theory(DisplayName = "RNF04 · A velocidade muda para qualquer uma das aceitas (1, 2 ou 4)")]
        [InlineData(1, 2)]
        [InlineData(2, 4)]
        [InlineData(4, 1)]
        [Trait("Requisito", "RNF04")]
        public void Controlar_DeveMudarAVelocidade_QuandoEUmaDasAceitas(int antes, int depois)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();
            cenario.Cidade.Velocidade = antes;

            // Act
            cenario.Simulacao.Controlar(pausado: null, velocidade: depois);

            // Assert
            Assert.Equal(depois, cenario.Cidade.Velocidade);
        }

        [Theory(DisplayName = "RNF04 · Velocidade fora de 1, 2 e 4 é recusada e nada muda, nem a pausa pedida junto")]
        [InlineData(0)]
        [InlineData(3)]
        [InlineData(8)]
        [Trait("Requisito", "RNF04")]
        public void Controlar_DeveRecusarSemMudarNada_QuandoAVelocidadeNaoEAceita(int velocidade)
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            var erro = Assert.Throws<ValidacaoException>(() => cenario.Simulacao.Controlar(pausado: true, velocidade));

            // Assert: a mensagem cita o valor e as opções, e a simulação segue como estava
            Assert.Contains($"Velocidade {velocidade} inválida", erro.Message);
            Assert.Contains("1, 2 ou 4", erro.Message);
            Assert.Equal(Cidade.VelocidadeNormal, cenario.Cidade.Velocidade);
            Assert.False(cenario.Cidade.Pausado);
        }

        [Fact(DisplayName = "UC02 · Pausar só liga a pausa; a velocidade fica como estava")]
        [Trait("Requisito", "UC02")]
        public void Controlar_DevePausarSemMudarAVelocidade_QuandoSoAPausaEInformada()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            cenario.Simulacao.Controlar(pausado: true, velocidade: null);

            // Assert
            Assert.True(cenario.Cidade.Pausado);
            Assert.Equal(Cidade.VelocidadeNormal, cenario.Cidade.Velocidade);
        }
    }
}
