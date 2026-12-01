using CorredorVerde.Domain.Enums;
using CorredorVerde.Domain.Options;

namespace CorredorVerde.Domain.Entidades
{
    // Estado inteiro da simulação, em memória. Singleton: todos os services compartilham esta instância.
    public class Cidade
    {
        // Todo método público dos services que lê ou altera a cidade usa lock (Trava)
        public object Trava { get; } = new();

        public const int VelocidadeNormal = 1;

        public SimulacaoOptions Config { get; private set; } = new();

        public Dictionary<string, Cruzamento> Cruzamentos { get; } = [];
        public Dictionary<string, Viatura> Viaturas { get; } = [];
        public List<Ocorrencia> Ocorrencias { get; } = [];
        public List<Hospital> Hospitais { get; } = [];
        public List<Base> Bases { get; } = [];
        public List<EventoLog> Log { get; } = [];
        public HashSet<string> JaLogado { get; } = [];

        public double TempoSeg { get; set; }
        public bool Pausado { get; set; }
        public int Velocidade { get; set; } = VelocidadeNormal;
        public int SeqOcorrencia { get; set; }
        public int SeqLog { get; set; }

        public Cidade(SimulacaoOptions opcoes)
        {
            Reiniciar(opcoes);
        }

        public string IdDe(int coluna, int linha) => "C" + (linha * Config.Colunas + coluna + 1);

        // Monta a malha, os semáforos e as viaturas a partir da configuração.
        // Devolve os avisos do que não coube na malha e foi descartado ou ajustado, para quem chamou levar ao log.
        public List<string> Reiniciar(SimulacaoOptions opcoes)
        {
            lock (Trava)
            {
                var avisos = new List<string>();
                Config = opcoes;
                Cruzamentos.Clear();
                Viaturas.Clear();
                Ocorrencias.Clear();
                Hospitais.Clear();
                Bases.Clear();
                Log.Clear();
                JaLogado.Clear();
                TempoSeg = 0;
                Pausado = false;
                Velocidade = VelocidadeNormal;
                SeqOcorrencia = 0;
                SeqLog = 0;

                for (var linha = 0; linha < opcoes.Linhas; linha++)
                {
                    for (var coluna = 0; coluna < opcoes.Colunas; coluna++)
                    {
                        var id = IdDe(coluna, linha);
                        // fases defasadas para a malha não trocar toda de uma vez
                        var defasagem = (coluna * 3 + linha * 5) % 10;
                        Cruzamentos[id] = new Cruzamento
                        {
                            Id = id,
                            Coluna = coluna,
                            Linha = linha,
                            Semaforo = new Semaforo
                            {
                                EixoVerde = (coluna + linha) % 2 == 0 ? Eixo.NS : Eixo.LO,
                                EmAmarelo = false,
                                DesdeSeg = -defasagem,
                                EmFalha = false
                            }
                        };
                    }
                }

                foreach (var h in opcoes.Hospitais)
                {
                    if (!Cruzamentos.ContainsKey(h.Cruzamento))
                    {
                        avisos.Add($"{h.Nome} foi ignorado: o cruzamento {h.Cruzamento} não existe na malha.");
                        continue;
                    }
                    Hospitais.Add(new Hospital { Id = h.Id, Nome = h.Nome, Cruzamento = h.Cruzamento });
                }

                foreach (var b in opcoes.Bases)
                {
                    if (!Cruzamentos.ContainsKey(b.Cruzamento))
                    {
                        avisos.Add($"A base {b.Nome} foi ignorada: o cruzamento {b.Cruzamento} não existe na malha.");
                        continue;
                    }
                    Bases.Add(new Base { Nome = b.Nome, Cruzamento = b.Cruzamento, Tipo = b.Tipo });
                }

                foreach (var v in opcoes.Viaturas)
                {
                    var baseDoTipo = Bases.FirstOrDefault(b => b.Tipo == v.Tipo);
                    var cruzamento = baseDoTipo?.Cruzamento ?? IdDe(0, 0);
                    if (baseDoTipo is null)
                        avisos.Add($"{v.Id} não tem base válida para o tipo {v.Tipo}: começa em {cruzamento}.");
                    Viaturas[v.Id] = new Viatura
                    {
                        Id = v.Id,
                        Tipo = v.Tipo,
                        Papel = v.Papel,
                        Base = cruzamento,
                        Cruzamento = cruzamento,
                        Modo = v.Papel == PapelViatura.Reserva ? ModoViatura.Reserva : ModoViatura.Patrulha
                    };
                }

                return avisos;
            }
        }
    }
}
