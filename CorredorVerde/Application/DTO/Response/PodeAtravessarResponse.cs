using CorredorVerde.Domain.Entidades;
using CorredorVerde.Domain.Enums;

namespace CorredorVerde.Application.DTO.Response
{
    public class PodeAtravessarResponse
    {
        public bool Pode { get; set; }

        // Semáforo em falha: passa, mas espera CautelaSeg na faixa antes (RN13)
        public bool Cautela { get; set; }

        // Segundos de parada na faixa antes de passar pelo semáforo em falha (vem do appsettings; 0 quando não há cautela)
        public double CautelaSeg { get; set; }

        public Luz Luz { get; set; }

        public static PodeAtravessarResponse De(ResultadoTravessia resultado) => new()
        {
            Pode = resultado.Pode,
            Cautela = resultado.Cautela,
            CautelaSeg = resultado.CautelaSeg,
            Luz = resultado.Luz
        };
    }
}
