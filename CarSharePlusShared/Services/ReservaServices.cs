using CarSharePlusShared.Models;
using System;
using System.Collections.ObjectModel;
using System.Linq;

namespace CarSharePlusShared.Services
{
    public class ReservaService : IReservaService
    {
        public ObservableCollection<Reserva> Reservas { get; } = new();
        public ObservableCollection<Vehiculo> VehiculosDisponibles { get; } = new();

        private Reserva? _reservaEnEdicion;

        public ReservaService()
        {
            // Simulación de vehículos disponibles
            VehiculosDisponibles.Add(new Vehiculo { Id = 1, Marca = "Toyota", Modelo = "Yaris", Anio = 2020, Placa = "ABC-123", Transmision = TipoTransmision.Manual, Energia = TipoEnergia.Gasolina, Disponible = true });
            VehiculosDisponibles.Add(new Vehiculo { Id = 2, Marca = "Chevrolet", Modelo = "Onix", Anio = 2022, Placa = "XYZ-987", Transmision = TipoTransmision.Automatico, Energia = TipoEnergia.Gasolina, Disponible = true });
        }

        public void AgregarReserva(Reserva reserva)
        {
            reserva.Id = Reservas.Count + 1;
            reserva.Estado = EstadoReserva.Pendiente;
            Reservas.Add(reserva);
        }

        public void CancelarReserva(Reserva reserva)
        {
            var existente = Reservas.FirstOrDefault(r => r.Id == reserva.Id);
            if (existente != null)
            {
                existente.Estado = EstadoReserva.Cancelada;
            }
        }

        public void ActualizarReserva(Reserva reserva)
        {
            var existente = Reservas.FirstOrDefault(r => r.Id == reserva.Id);
            if (existente != null)
            {
                existente.VehiculoId = reserva.VehiculoId;
                existente.FechaInicio = reserva.FechaInicio;
                existente.FechaFin = reserva.FechaFin;
                existente.UbicacionInicio = reserva.UbicacionInicio;
                existente.UbicacionFin = reserva.UbicacionFin;
                existente.Estado = reserva.Estado;
            }
        }

        public void ActualizarEstadoReservas()
        {
            var ahora = DateTime.Now;
            foreach (var r in Reservas)
            {
                if (r.Estado == EstadoReserva.Cancelada || r.Estado == EstadoReserva.Finalizada)
                    continue;

                if (ahora < r.FechaInicio)
                    r.Estado = EstadoReserva.Pendiente;
                else if (ahora >= r.FechaInicio && ahora <= r.FechaFin)
                    r.Estado = EstadoReserva.Activa;
                else if (ahora > r.FechaFin)
                    r.Estado = EstadoReserva.Finalizada;
            }
        }

        public void PrepararEdicion(Reserva reserva) => _reservaEnEdicion = reserva;
    }
}
