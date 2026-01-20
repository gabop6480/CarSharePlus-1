using CarSharePlusShared.Models;
using CarSharePlusShared.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System;
using System.Threading.Tasks;

namespace CarSharePlusShared.ViewModels
{
    public partial class PagosViewModel : ObservableObject
    {
        private readonly IPagoService _pagoService;

        [ObservableProperty]
        private ObservableCollection<PagoConReservaViewModel> pagos = new();

        public PagosViewModel(IPagoService pagoService)
        {
            _pagoService = pagoService;

            // Mapear los pagos del servicio a la versión enriquecida
            foreach (var pago in _pagoService.Pagos)
            {
                Pagos.Add(PagoConReservaViewModel.FromModel(pago));
            }
        }

        public event EventHandler<string>? OperacionCompletada;

        [RelayCommand]
        private async Task RegistrarAsync()
        {
            var nuevoPago = new Pago
            {
                Id = _pagoService.Pagos.Count + 1,
                FechaPago = DateTime.Now,
                Monto = 100,
                Metodo = "Tarjeta",
                ReservaId = 1
            };

            var exito = await _pagoService.RegistrarPago(nuevoPago);

            if (exito)
            {
                var pagoVM = PagoConReservaViewModel.FromModel(nuevoPago);
                Pagos.Add(pagoVM);

                OperacionCompletada?.Invoke(this, "Pago registrado correctamente.");
            }
            else
            {
                OperacionCompletada?.Invoke(this, "No se pudo registrar el pago.");
            }
        }


    }

    // ViewModel auxiliar para mostrar datos de Pago + Reserva
    public class PagoConReservaViewModel
    {
        public int PagoId { get; set; }
        public decimal Monto { get; set; }
        public DateTime FechaPago { get; set; }
        public string Metodo { get; set; } = string.Empty;
        public bool Confirmado { get; set; }

        public int ReservaId { get; set; }
        public string UsuarioNombre { get; set; } = string.Empty;
        public string VehiculoPlaca { get; set; } = string.Empty;
        public DateTime? FechaInicio { get; set; }
        public DateTime? FechaFin { get; set; }

        public Pago PagoOriginal { get; set; } = new();

        public static PagoConReservaViewModel FromModel(Pago pago)
        {
            return new PagoConReservaViewModel
            {
                PagoId = pago.Id,
                Monto = pago.Monto,
                FechaPago = pago.FechaPago,
                Metodo = pago.Metodo,
                Confirmado = pago.Confirmado,
                ReservaId = pago.ReservaId,
                UsuarioNombre = pago.Reserva?.Usuario?.Nombre ?? string.Empty,
                VehiculoPlaca = pago.Reserva?.Vehiculo?.Placa ?? string.Empty,
                FechaInicio = pago.Reserva?.FechaInicio,
                FechaFin = pago.Reserva?.FechaFin,
                PagoOriginal = pago
            };
        }
    }

}