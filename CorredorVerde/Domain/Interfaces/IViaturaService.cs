using CorredorVerde.Domain.Entidades;

namespace CorredorVerde.Domain.Interfaces
{
    public interface IViaturaService
    {
        void Saida(string viaturaId, string de, string para);
        void Chegada(string viaturaId, string cruzamento);
        void IniciarTrecho(Viatura viatura);
        void RefazerRota(Viatura viatura);
        void ChegouAoDestino(Viatura viatura);
        void FimDoAtendimento(Viatura viatura);
    }
}
