namespace CorredorVerde.Domain
{
    // O relógio soma passos de 0,1 s e compara com os tempos configurados; esta folga evita perder um tick por arredondamento
    public static class ToleranciaDeTempo
    {
        public const double EpsilonSeg = 1e-9;
    }
}
