using CorredorVerde.Domain.Enums;

namespace CorredorVerde.Domain.Entidades
{
    // Resposta de "posso atravessar?" (RN07). Cautela = semáforo em falha: a viatura para na faixa por CautelaSeg e depois passa (RN13).
    public record ResultadoTravessia(bool Pode, bool Cautela, Luz Luz, double CautelaSeg = 0);
}
