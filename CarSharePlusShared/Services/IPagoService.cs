using CarSharePlusShared.Models;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace CarSharePlusShared.Services
{
    public interface IPagoService
    {
        ObservableCollection<Pago> Pagos { get; }
        Task<bool> RegistrarPago(Pago pago);
    }
}
