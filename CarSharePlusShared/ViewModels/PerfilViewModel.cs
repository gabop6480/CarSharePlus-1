using CarSharePlusShared.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Text;
using System.Text.Json;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace CarSharePlusShared.ViewModels
{
    public partial class PerfilViewModel : ObservableObject
    {
        [ObservableProperty]
        private Usuario usuario;

        [ObservableProperty]
        private Vehiculo vehiculo;

        public PerfilViewModel()
        {
            Usuario = new Usuario
            {
                Id = 1,
                Nombre = "Josué",
                Correo = "josue@email.com",
                Telefono = "0999999999"
            };

            Vehiculo = new Vehiculo
            {
                Placa = "ABC123",
                Transmision = TipoTransmision.Automatico,
                Energia = TipoEnergia.Electrico,
                AutonomiaKm = 300,
                ConsumoPorKm = 0
            };
        }

        [RelayCommand]
        private async Task EnviarSolicitud(string tipo)
        {
            var solicitud = new
            {
                UsuarioId = Usuario.Id,
                Tipo = tipo,
                Descripcion = $"Solicitud de {tipo.ToLower()} enviada desde la app."
            };

            var json = JsonSerializer.Serialize(solicitud);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = new HttpClient();
            var response = await client.PostAsync("https://tuservidor/api/solicitudes", content);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException("No se pudo enviar la solicitud.");
            }
        }
    }
}
