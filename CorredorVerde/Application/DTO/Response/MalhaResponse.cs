using CorredorVerde.Domain.Entidades;

namespace CorredorVerde.Application.DTO.Response
{
    // GET /api/v1/malha: a maquete lê uma vez, ao abrir
    public class MalhaResponse
    {
        public int Colunas { get; set; }
        public int Linhas { get; set; }
        public List<CruzamentoResponse> Cruzamentos { get; set; } = [];
        public List<HospitalResponse> Hospitais { get; set; } = [];
        public List<BaseResponse> Bases { get; set; } = [];

        public static MalhaResponse De(Cidade cidade) => new()
        {
            Colunas = cidade.Config.Colunas,
            Linhas = cidade.Config.Linhas,
            Cruzamentos = [.. cidade.Cruzamentos.Values.Select(CruzamentoResponse.De)],
            Hospitais = [.. cidade.Hospitais.Select(HospitalResponse.De)],
            Bases = [.. cidade.Bases.Select(BaseResponse.De)]
        };
    }
}
