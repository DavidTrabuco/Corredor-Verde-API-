using CorredorVerde.Domain;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Tests.TestSupport;

namespace CorredorVerde.Tests.Application.Service
{
    // A falha é ligada e desligada de verdade (Falhas.Definir), do jeito que a API faz.
    // Sem falha, a rota de C11 até C15 é C12, C13, C14 e C15.
    public class FalhaServiceTests
    {
        [Fact(DisplayName = "RN13 · Semáforo em falha fica em amarelo piscante nos dois sentidos")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC09")]
        public void Definir_DeveColocarEmAmareloPiscante_QuandoLigaAFalha()
        {
            // Arrange
            var cenario = CidadeFactory.Criar();

            // Act
            cenario.Falhas.Definir("C13", ativa: true);

            // Assert: piscante nos dois eixos e o evento vai para o log
            Assert.Equal(Luz.Piscante, cenario.LuzDe("C13", Eixo.NS));
            Assert.Equal(Luz.Piscante, cenario.LuzDe("C13", Eixo.LO));
            cenario.ConferirNoLog(Tags.RN13, "Semáforo de C13 em falha", "amarelo piscante");
        }

        [Fact(DisplayName = "UC09 · Ligar uma falha que já está ligada não muda nada nem vai para o log de novo")]
        [Trait("Requisito", "UC09")]
        [Trait("Requisito", "RN14")]
        public void Definir_NaoDeveFazerNada_QuandoAFalhaJaEstaComoPedido()
        {
            // Arrange: C13 já está em falha
            var cenario = CidadeFactory.Criar();
            cenario.Falhas.Definir("C13", ativa: true);
            var eventosAntes = cenario.Cidade.Log.Count;

            // Act
            cenario.Falhas.Definir("C13", ativa: true);

            // Assert
            Assert.Equal(eventosAntes, cenario.Cidade.Log.Count);
        }

        [Fact(DisplayName = "RN05 · Se a rota passava pelo semáforo que falhou, ela é recalculada para desviar")]
        [Trait("Requisito", "RN05")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC09")]
        public void Definir_DeveDesviarARota_QuandoFalhaNoMeioDoCaminho()
        {
            // Arrange: AMB-01 com o corredor aberto de C11 a C15
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: o semáforo de C13 falha
            cenario.Falhas.Definir("C13", ativa: true);

            // Assert: a rota nova dá a volta por cima, sem C13, e a reserva antiga de C13 foi solta
            Assert.Equal(["C6", "C7", "C8", "C9", "C10", "C15"], ambulancia.Rota.Cruzamentos());
            Assert.Empty(cenario.ReservasDe("C13"));
            cenario.ConferirNoLog(Tags.RN05, $"A rota de {IdsDasViaturas.AmbulanciaPatrulha} passava por C13", "Recalculando para desviar");
        }

        [Fact(DisplayName = "RN05 · O destino pode estar em falha: a rota até ele não é recalculada")]
        [Trait("Requisito", "RN05")]
        [Trait("Requisito", "RN13")]
        public void Definir_NaoDeveRecalcular_QuandoAFalhaEnoDestino()
        {
            // Arrange: AMB-01 com o corredor aberto até C15
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: o semáforo do próprio destino falha
            cenario.Falhas.Definir("C15", ativa: true);

            // Assert: a rota continua a mesma e nenhum desvio foi anunciado
            Assert.Equal(["C12", "C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
            Assert.Equal(0, cenario.QuantosLogsCom(Tags.RN05));
        }

        [Fact(DisplayName = "RN13 · Quem já está entrando no cruzamento que falhou segue com cautela, sem recalcular")]
        [Trait("Requisito", "RN13")]
        [Trait("Requisito", "UC09")]
        public void Definir_NaoDeveRecalcular_QuandoAViaturaJaEstaEntrandoNoCruzamento()
        {
            // Arrange: AMB-01 com o corredor aberto até C15, já na rua que vai de C11 a C12
            var cenario = CidadeFactory.Criar();
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);
            cenario.Frota.Saida(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", para: "C12");

            // Act: o semáforo de C12 falha
            cenario.Falhas.Definir("C12", ativa: true);

            // Assert: nenhum desvio foi anunciado
            Assert.Equal(0, cenario.QuantosLogsCom(Tags.RN05));
        }

        [Fact(DisplayName = "UC09 · Ao desligar a falha, o semáforo recomeça o ciclo do zero, com verde para Norte-Sul")]
        [Trait("Requisito", "UC09")]
        [Trait("Requisito", "RN13")]
        public void Definir_DeveRecomecarOCiclo_QuandoDesligaAFalha()
        {
            // Arrange: C12 começou com verde para o Leste-Oeste e ficou um ciclo inteiro em falha
            var cenario = CidadeFactory.Criar();
            cenario.Falhas.Definir("C12", ativa: true);
            cenario.Avancar(TemposDeTeste.CicloSeg);

            // Act
            cenario.Falhas.Definir("C12", ativa: false);

            // Assert: o ciclo recomeça agora, com o verde inteiro para o Norte-Sul
            Assert.Equal(Luz.Verde, cenario.LuzDe("C12", Eixo.NS));
            Assert.Equal(Luz.Vermelho, cenario.LuzDe("C12", Eixo.LO));
            cenario.ConferirNoLog(Tags.RN13, "Falha de C12 desligada", "o ciclo normal recomeça");
        }

        [Fact(DisplayName = "UC09 · Ao desligar a falha, quem estava sem caminho tenta a rota de novo na hora")]
        [Trait("Requisito", "UC09")]
        [Trait("Requisito", "RN13")]
        public void Definir_DeveRefazerARota_QuandoViaturaEstavaSemCaminho()
        {
            // Arrange: a coluna inteira de C3, C8, C13 e C18 está em falha, então não há desvio para AMB-01
            var cenario = CidadeFactory.Criar();
            cenario.ColocarEmFalha("C3", "C8", "C13", "C18");
            var ambulancia = cenario.ColocarEmEmergencia(IdsDasViaturas.AmbulanciaPatrulha, de: "C11", ate: "C15", criticidade: 1);
            cenario.Frota.IniciarTrecho(ambulancia);

            // Act: a falha de C13 é desligada
            cenario.Falhas.Definir("C13", ativa: false);

            // Assert: a viatura achou o caminho na hora
            Assert.False(ambulancia.SemRota);
            Assert.Equal(["C12", "C13", "C14", "C15"], ambulancia.Rota.Cruzamentos());
        }
    }
}
