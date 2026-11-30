using CorredorVerde.Domain.Enums;

namespace CorredorVerde.Domain.Entidades
{
    public class Viatura
    {
        // Trechos da emergência: 1 = até o local da ocorrência; 2 = do local até o hospital (só a ambulância)
        public const int SemTrecho = 0;
        public const int TrechoAteOLocal = 1;
        public const int TrechoAteOHospital = 2;

        // Sem caminho por causa de falha (RN13): o temporizador tenta de novo depois deste tempo
        public const double EsperaParaNovaTentativaSeg = 1;

        public string Id { get; set; } = string.Empty;
        public TipoViatura Tipo { get; set; }
        public PapelViatura Papel { get; set; }
        public string Base { get; set; } = string.Empty;
        public ModoViatura Modo { get; set; }

        // Último cruzamento por onde a viatura passou
        public string Cruzamento { get; set; } = string.Empty;

        // Próximo cruzamento, quando está andando numa rua; null quando parada num cruzamento
        public string? IndoPara { get; set; }

        public Ocorrencia? Ocorrencia { get; set; }
        public int Trecho { get; set; }
        public string? Destino { get; set; }
        public List<PassoRota> Rota { get; set; } = new();
        public List<string> Previsao { get; set; } = new();
        public bool SemRota { get; set; }
        public double? AtendimentoAteSeg { get; set; }
        public double ProximaTentativaSeg { get; set; }

        // Fim do serviço de emergência: sem ocorrência, trecho, previsão nem atendimento marcado
        public void EncerrarOcorrencia()
        {
            Ocorrencia = null;
            Trecho = SemTrecho;
            Previsao = new List<string>();
            AtendimentoAteSeg = null;
        }

        // Apaga a rota calculada e o aviso de que estava sem caminho
        public void LimparRota()
        {
            Rota = new List<PassoRota>();
            SemRota = false;
        }
    }
}
