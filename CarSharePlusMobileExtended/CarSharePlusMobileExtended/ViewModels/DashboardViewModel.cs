using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microcharts;
using SkiaSharp;
using System.Collections.ObjectModel;
using System.Net.Http.Json;
using CarSharePlusShared.Models; // Asegúrate de que este namespace coincida con tus modelos compartidos

namespace CarSharePlusMobileExtended.ViewModels
{
    public partial class DashboardViewModel : ObservableObject
    {
        private readonly HttpClient _httpClient;

        // URL base de tu API (Ajusta esto según tu entorno: localhost para emulador suele ser 10.0.2.2 en Android)
        // Si pruebas en Windows usa "https://localhost:7xxx"
        private const string ApiUrl = "https://localhost:7123/api/reservas";

        [ObservableProperty] private int totalReservas;
        [ObservableProperty] private int activas;
        [ObservableProperty] private int finalizadas;
        [ObservableProperty] private int canceladas;
        [ObservableProperty] private double promedioDuracionHoras;
        [ObservableProperty] private bool isBusy; // Para mostrar indicador de carga si lo deseas

        [ObservableProperty]
        private Chart chart;

        // Inyección de dependencias del HttpClient
        public DashboardViewModel(HttpClient httpClient)
        {
            _httpClient = httpClient;

            // Inicializar gráfico vacío o con datos por defecto mientras carga
            Chart = new DonutChart { Entries = Array.Empty<ChartEntry>() };

            // Cargar datos al iniciar
            CargarDatosCommand.Execute(null);
        }

        [RelayCommand]
        public async Task CargarDatosAsync()
        {
            if (IsBusy) return;

            try
            {
                IsBusy = true;

                // 1. Obtener datos de la API
                // Nota: Asegúrate de que tu modelo 'Reserva' en el cliente coincida con el JSON de la API
                var reservas = await _httpClient.GetFromJsonAsync<List<Reserva>>("api/reservas");

                if (reservas != null && reservas.Any())
                {
                    // 2. Calcular Estadísticas
                    TotalReservas = reservas.Count;
                    Activas = reservas.Count(r => r.Estado == EstadoReserva.Activa);
                    Finalizadas = reservas.Count(r => r.Estado == EstadoReserva.Finalizada);
                    Canceladas = reservas.Count(r => r.Estado == EstadoReserva.Cancelada);

                    // Calcular duración promedio (solo de las que tienen fechas válidas)
                    var reservasConDuracion = reservas.Where(r => r.FechaFin > r.FechaInicio).ToList();
                    if (reservasConDuracion.Any())
                    {
                        double totalHoras = reservasConDuracion.Sum(r => (r.FechaFin - r.FechaInicio).TotalHours);
                        PromedioDuracionHoras = totalHoras / reservasConDuracion.Count;
                    }
                    else
                    {
                        PromedioDuracionHoras = 0;
                    }

                    // 3. Actualizar el Gráfico
                    ActualizarGrafico();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error al obtener datos: {ex.Message}");
                // Aquí podrías mostrar una alerta al usuario: await Shell.Current.DisplayAlert("Error", "No se pudo conectar a la API", "OK");
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ActualizarGrafico()
        {
            var entries = new List<ChartEntry>();

            if (Activas > 0)
            {
                entries.Add(new ChartEntry(Activas)
                {
                    Label = "Activas",
                    ValueLabel = Activas.ToString(),
                    Color = SKColor.Parse("#34C759") // Verde
                });
            }

            if (Finalizadas > 0)
            {
                entries.Add(new ChartEntry(Finalizadas)
                {
                    Label = "Fin",
                    ValueLabel = Finalizadas.ToString(),
                    Color = SKColor.Parse("#007AFF") // Azul
                });
            }

            if (Canceladas > 0)
            {
                entries.Add(new ChartEntry(Canceladas)
                {
                    Label = "Cancel",
                    ValueLabel = Canceladas.ToString(),
                    Color = SKColor.Parse("#FF3B30") // Rojo
                });
            }

            // Si no hay datos, mostrar una entrada vacía gris
            if (entries.Count == 0)
            {
                entries.Add(new ChartEntry(1)
                {
                    Label = "Sin datos",
                    ValueLabel = "0",
                    Color = SKColor.Parse("#E5E5EA")
                });
            }

            Chart = new DonutChart
            {
                Entries = entries,
                LabelTextSize = 30,
                HoleRadius = 0.5f
            };
        }
    }
}