using CorredorVerde.Domain.Entidades;

namespace CorredorVerde.Domain.Interfaces
{
    // RN15: o que acontece depois do serviço. A viatura de reserva volta para a base sem corredor; a de patrulha volta a patrulhar.
    public interface IRetornoService
    {
        void TerminarServico(Viatura viatura);
        void IniciarRetorno(Viatura viatura);
        void Saida(Viatura viatura, string para);
        void Chegada(Viatura viatura, string cruzamento);
    }
}
