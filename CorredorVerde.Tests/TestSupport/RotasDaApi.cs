namespace CorredorVerde.Tests.TestSupport
{
    // As rotas da API usadas nos testes, num lugar só (o contrato completo está em docs/referencias/contrato-api.md)
    public static class RotasDaApi
    {
        public const string Ocorrencias = "/api/v1/ocorrencias";
        public const string Estado = "/api/v1/estado";
        public const string Log = "/api/v1/log";
        public const string ControleDaSimulacao = "/api/v1/simulacao/controle";

        public static string EventoDoLog(int seq) => $"{Log}/{seq}";

        public static string Saida(string viaturaId) => $"/api/v1/viaturas/{viaturaId}/saida";

        public static string Chegada(string viaturaId) => $"/api/v1/viaturas/{viaturaId}/chegada";

        public static string PodeAtravessar(string cruzamento) => $"/api/v1/cruzamentos/{cruzamento}/pode-atravessar";

        public static string Falha(string cruzamento) => $"/api/v1/cruzamentos/{cruzamento}/falha";
    }
}
