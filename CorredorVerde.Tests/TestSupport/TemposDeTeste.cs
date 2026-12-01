namespace CorredorVerde.Tests.TestSupport
{
    // Os tempos que os testes usam, com nome. Seguem os valores do appsettings.json (RN02 e RN03).
    public static class TemposDeTeste
    {
        // O relógio da simulação anda de 0,1 em 0,1 s (o mesmo passo do worker da API)
        public const double PassoSeg = 0.1;

        public const double VerdeSeg = 8;
        public const double AmareloSeg = 2;
        public const double CicloSeg = VerdeSeg + AmareloSeg;

        // Tempo que a viatura fica no local da emergência
        public const double AtendimentoSeg = 4;

        // Quanto a viatura espera na faixa antes de cruzar um semáforo em falha (RN13)
        public const double CautelaSeg = 1;

        // Folga para passar um pouco do instante exato sem depender de arredondamento
        public const double FolgaSeg = 0.5;

        // Espera bem maior que um ciclo, para provar que o verde do corredor não troca sozinho
        public const double EsperaLongaSeg = 30;

        public const double UmaHoraSeg = 3600;
    }
}