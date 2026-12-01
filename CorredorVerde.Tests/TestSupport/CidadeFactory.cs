using CorredorVerde.Application.Service;
using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;
using CorredorVerde.Application.Interfaces;
using CorredorVerde.Domain.Interfaces;
using CorredorVerde.Domain.Options;
using Microsoft.Extensions.Options;

namespace CorredorVerde.Tests.TestSupport
{
    // Monta a cidade de teste com todos os services ligados (sem o relógio de verdade).
    // Os métodos de atalho abaixo deixam os testes curtos e fáceis de ler.
    public class CidadeFactory
    {
        public Cidade Cidade { get; }
        public ILogEventosService Log { get; }
        public IMalhaService Malha { get; }
        public ISemaforoService Semaforo { get; }
        public ICorredorService Corredor { get; }
        // "Frota" e não "Viatura", porque Viatura já é o nome do tipo devolvido por PegarViatura
        public IViaturaService Frota { get; }
        // "Emergencias" e não "Ocorrencia", porque Ocorrencia já é o nome do tipo da entidade
        public IOcorrenciaService Emergencias { get; }
        public IFalhaService Falhas { get; }
        public ITemporizadorService Temporizador { get; }
        public ISimulacaoService Simulacao { get; }

        private CidadeFactory(SimulacaoOptions opcoes)
        {
            Cidade = new Cidade(opcoes);
            Log = new LogEventosService(Cidade);
            Malha = new MalhaService(Cidade);
            Semaforo = new SemaforoService(Cidade, Malha, Log);
            Corredor = new CorredorService(Cidade, Malha, Semaforo, Log);
            var retorno = new RetornoService(Cidade, Malha, Log);
            Frota = new ViaturaService(Cidade, Malha, Semaforo, Corredor, retorno, Log);
            Emergencias = new OcorrenciaService(Cidade, Malha, Frota, Log);
            Falhas = new FalhaService(Cidade, Malha, Semaforo, Frota, Log);
            Temporizador = new TemporizadorService(Cidade, Semaforo, Frota);
            Simulacao = new SimulacaoService(Cidade, Semaforo, Log, Options.Create(opcoes));
        }

        // Cria a cidade com as opções do appsettings.json; "ajustar" permite trocar algum valor
        public static CidadeFactory Criar(Action<SimulacaoOptions>? ajustar = null)
        {
            var opcoes = OpcoesPadrao();
            ajustar?.Invoke(opcoes);
            return new CidadeFactory(opcoes);
        }

        // ---------- tempo ----------

        // Faz o tempo andar em passos de 0,1 s; a cada passo, todos os semáforos se atualizam
        public void Avancar(double segundos)
        {
            var passos = (int)Math.Round(segundos / TemposDeTeste.PassoSeg);
            for (var i = 0; i < passos; i++)
            {
                Cidade.TempoSeg += TemposDeTeste.PassoSeg;
                foreach (var cruzamento in Cidade.Cruzamentos.Values)
                    Semaforo.Atualizar(cruzamento);
            }
        }

        // ---------- pegar coisas da cidade ----------

        public Cruzamento PegarCruzamento(string id) => Cidade.Cruzamentos[id];

        public Viatura PegarViatura(string id) => Cidade.Viaturas[id];

        public Luz LuzDe(string cruzamento, Eixo eixo) => Semaforo.Luz(cruzamento, eixo);

        public List<string> IdsDosCruzamentos() => [.. Cidade.Cruzamentos.Keys];

        // ---------- montar o cenário ----------

        // O semáforo começa agora com verde para o eixo informado
        public void SemaforoComeca(string cruzamento, Eixo eixoVerde)
        {
            var semaforo = PegarCruzamento(cruzamento).Semaforo;
            semaforo.EixoVerde = eixoVerde;
            semaforo.EmAmarelo = false;
            semaforo.DesdeSeg = Cidade.TempoSeg;
        }

        public void ColocarEmFalha(params string[] cruzamentos)
        {
            foreach (var id in cruzamentos)
                PegarCruzamento(id).Semaforo.EmFalha = true;
        }

        // Põe uma reserva de corredor à mão, sem passar pelo CorredorService
        public void Reservar(string cruzamento, string viaturaId, Eixo eixo, int criticidade, int ordem)
        {
            PegarCruzamento(cruzamento).Reservas.Add(new ReservaCorredor
            {
                ViaturaId = viaturaId,
                OcorrenciaId = $"OC-{ordem:000}",
                Eixo = eixo,
                Criticidade = criticidade,
                Ordem = ordem
            });
        }

        // Faz o papel do OcorrenciaService: cria a ocorrência e põe a viatura em emergência, no trecho até o local
        public Viatura ColocarEmEmergencia(string viaturaId, string de, string ate, int criticidade)
        {
            var viatura = PegarViatura(viaturaId);
            var ordem = ++Cidade.SeqOcorrencia;
            var ocorrencia = new Ocorrencia
            {
                Id = $"OC-{ordem:000}",
                Cruzamento = ate,
                Criticidade = criticidade,
                Tipo = viatura.Tipo,
                ViaturaId = viatura.Id,
                Ordem = ordem,
                Status = StatusOcorrencia.ACaminho,
                RegistradaEmSeg = Cidade.TempoSeg
            };
            Cidade.Ocorrencias.Add(ocorrencia);

            viatura.Cruzamento = de;
            viatura.IndoPara = null;
            viatura.Modo = ModoViatura.Emergencia;
            viatura.Ocorrencia = ocorrencia;
            viatura.Trecho = Viatura.TrechoAteOLocal;
            viatura.Destino = ate;
            return viatura;
        }

        // A ambulância já atendeu no local e está no trecho 2, em "de", a caminho do hospital
        public Viatura ColocarIndoAoHospital(string viaturaId, string de, string local, string hospital)
        {
            var viatura = ColocarEmEmergencia(viaturaId, de, local, criticidade: 1);
            viatura.OcorrenciaAtual().Hospital = Cidade.Hospitais.Single(h => h.Cruzamento == hospital);
            viatura.Trecho = Viatura.TrechoAteOHospital;
            viatura.Destino = hospital;
            return viatura;
        }

        // O BOM-02 (bombeiros de reserva) encerra um atendimento em "local" e começa a voltar para o Quartel.
        // Bombeiros encerram no próprio local (RN11), então a volta à base começa ali mesmo.
        public Viatura ColocarReservaVoltandoParaABase(string local)
        {
            var reserva = ColocarEmEmergencia(IdsDasViaturas.BombeirosReserva, de: local, ate: local, criticidade: 2);
            Frota.FimDoAtendimento(reserva);
            return reserva;
        }

        // ---------- conferir o resultado ----------

        // Quem reservou o cruzamento e em qual eixo
        public List<(string ViaturaId, Eixo Eixo)> ReservasDe(string cruzamento) =>
            [.. PegarCruzamento(cruzamento).Reservas.Select(reserva => (reserva.ViaturaId, reserva.Eixo))];

        public bool NenhumCruzamentoReservado() =>
            Cidade.Cruzamentos.Values.All(c => c.Reservas.Count == 0);

        // Confere que algum evento do log cita a regra (tag) e traz todos os trechos.
        // Compara só o que carrega a regra, não a frase inteira: mudar a redação não quebra o teste.
        // Se não achar, a falha mostra o log inteiro, para ver o que saiu de fato.
        public void ConferirNoLog(string tag, params string[] trechos)
        {
            if (Cidade.Log.Any(evento => evento.Tags.Contains(tag) && trechos.All(trecho => evento.Mensagem.Contains(trecho))))
                return;

            var log = string.Join(Environment.NewLine, Cidade.Log.Select(e => $"  [{string.Join(", ", e.Tags)}] {e.Mensagem}"));
            Assert.Fail($"Nenhum evento {tag} com \"{string.Join("\" e \"", trechos)}\". Log:{Environment.NewLine}{log}");
        }

        public int QuantosLogsCom(string tag) =>
            Cidade.Log.Count(evento => evento.Tags.Contains(tag));

        // Quantos cruzamentos estão, agora, com verde nas duas direções (o certo é sempre 0)
        public int ContarCruzamentosComDoisVerdes() =>
            IdsDosCruzamentos().Count(id => LuzDe(id, Eixo.NS) == Luz.Verde && LuzDe(id, Eixo.LO) == Luz.Verde);

        // Quarteirões andando pela grade: diferença de colunas + diferença de linhas
        public int QuarteiroesEntre(string a, string b)
        {
            var ca = PegarCruzamento(a);
            var cb = PegarCruzamento(b);
            return Math.Abs(ca.Coluna - cb.Coluna) + Math.Abs(ca.Linha - cb.Linha);
        }

        // Mesmos valores do appsettings.json
        public static SimulacaoOptions OpcoesPadrao() => new()
        {
            Colunas = 5,
            Linhas = 4,
            VerdeSeg = TemposDeTeste.VerdeSeg,
            AmareloSeg = TemposDeTeste.AmareloSeg,
            AtendimentoSeg = TemposDeTeste.AtendimentoSeg,
            CautelaSeg = TemposDeTeste.CautelaSeg,
            TickMs = 100,
            Hospitais =
            {
                new HospitalOptions { Id = "H1", Nome = LugaresDeTeste.NomeDoHospitalNorte, Cruzamento = LugaresDeTeste.HospitalNorte },
                new HospitalOptions { Id = "H2", Nome = LugaresDeTeste.NomeDoHospitalSul, Cruzamento = LugaresDeTeste.HospitalSul }
            },
            Bases =
            {
                new BaseOptions { Nome = LugaresDeTeste.NomeDaBaseDoSamu, Cruzamento = LugaresDeTeste.BaseDoSamu, Tipo = TipoViatura.Ambulancia },
                new BaseOptions { Nome = LugaresDeTeste.NomeDoQuartel, Cruzamento = LugaresDeTeste.QuartelDosBombeiros, Tipo = TipoViatura.Bombeiros }
            },
            Viaturas =
            {
                new ViaturaOptions { Id = IdsDasViaturas.AmbulanciaPatrulha, Tipo = TipoViatura.Ambulancia, Papel = PapelViatura.Patrulha },
                new ViaturaOptions { Id = IdsDasViaturas.AmbulanciaReserva, Tipo = TipoViatura.Ambulancia, Papel = PapelViatura.Reserva },
                new ViaturaOptions { Id = IdsDasViaturas.BombeirosPatrulha, Tipo = TipoViatura.Bombeiros, Papel = PapelViatura.Patrulha },
                new ViaturaOptions { Id = IdsDasViaturas.BombeirosReserva, Tipo = TipoViatura.Bombeiros, Papel = PapelViatura.Reserva }
            }
        };
    }
}
