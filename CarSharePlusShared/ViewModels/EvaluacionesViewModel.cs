using CarSharePlusShared.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Threading.Tasks;
using System.Text;

namespace CarSharePlusShared.ViewModels
{
    public partial class EvaluacionesViewModel : ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<Evaluacion> evaluaciones = new();

        // Eventos que Mobile puede escuchar
        public event EventHandler<string>? OperacionCompletada;
        public event EventHandler<Evaluacion>? SolicitarEdicion;
        public event EventHandler? SolicitarAgregar;

        public EvaluacionesViewModel()
        {
            // Cargar evaluaciones al iniciar
            Task.Run(async () => await CargarEvaluaciones());
        }

        [RelayCommand]
        private async Task CargarEvaluaciones()
        {
            try
            {
                using var client = new HttpClient();
                var json = await client.GetStringAsync("https://tuservidor/api/evaluaciones/usuario/1");
                var lista = JsonSerializer.Deserialize<List<Evaluacion>>(json) ?? new List<Evaluacion>();

                Evaluaciones.Clear();
                foreach (var e in lista) Evaluaciones.Add(e);

                OperacionCompletada?.Invoke(this, "Evaluaciones cargadas correctamente.");
            }
            catch (Exception ex)
            {
                OperacionCompletada?.Invoke(this, $"Error al cargar evaluaciones: {ex.Message}");
            }
        }

        [RelayCommand]
        private Task AgregarEvaluacion()
        {
            // 🚫 No usar Shell aquí
            SolicitarAgregar?.Invoke(this, EventArgs.Empty);
            return Task.CompletedTask;
        }

        [RelayCommand]
        private Task EditarEvaluacion(Evaluacion evaluacion)
        {
            if (evaluacion == null) return Task.CompletedTask;

            // 🚫 No usar Shell aquí
            SolicitarEdicion?.Invoke(this, evaluacion);
            return Task.CompletedTask;
        }

        [RelayCommand]
        private async Task SolicitarEliminacion(Evaluacion evaluacion)
        {
            if (evaluacion == null) return;

            var solicitud = new
            {
                UsuarioId = evaluacion.UsuarioId,
                Tipo = "Eliminación de Evaluación",
                Descripcion = $"Solicito eliminar la evaluación #{evaluacion.Id}"
            };

            var json = JsonSerializer.Serialize(solicitud);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var client = new HttpClient();
            var response = await client.PostAsync("https://tuservidor/api/solicitudes", content);

            if (response.IsSuccessStatusCode)
            {
                OperacionCompletada?.Invoke(this, "Solicitud de eliminación enviada.");
            }
            else
            {
                OperacionCompletada?.Invoke(this, "No se pudo registrar la solicitud de eliminación.");
            }
        }
    }
}
