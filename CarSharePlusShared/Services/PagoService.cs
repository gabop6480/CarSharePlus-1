using CarSharePlusShared.Models;
using System;
using System.Collections.ObjectModel;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CarSharePlusShared.Services
{
    public class PagoService : IPagoService
    {
        private readonly HttpClient _httpClient;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };

        public ObservableCollection<Pago> Pagos { get; } = new();

        // Permite configurar la URL base desde fuera (ej. appsettings o DI)
        private readonly string _baseUrl;

        public PagoService(HttpClient httpClient, string baseUrl = "https://tuservidor/api/pagos")
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _baseUrl = baseUrl;
        }

        /// <summary>
        /// Registrar un nuevo pago en la API y mantenerlo en memoria.
        /// </summary>
        public async Task<bool> RegistrarPago(Pago pago)
        {
            try
            {
                // Simulación de ID y fecha local si no viene de la API
                if (pago.Id == 0)
                    pago.Id = Pagos.Count + 1;

                pago.FechaPago = DateTime.Now;

                var json = JsonSerializer.Serialize(pago, _jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync(_baseUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    pago.Confirmado = true;
                }
                else
                {
                    pago.Confirmado = false;
                    var errorMsg = await response.Content.ReadAsStringAsync();
                    System.Diagnostics.Debug.WriteLine($"Error API al registrar pago: {errorMsg}");
                }

                // Guardar siempre en memoria para trazabilidad
                Pagos.Add(pago);

                return pago.Confirmado;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Excepción al registrar pago: {ex.Message}");
                pago.Confirmado = false;
                Pagos.Add(pago);
                return false;
            }
        }

        /// <summary>
        /// Cargar todos los pagos desde la API y sincronizar la colección local.
        /// </summary>
        public async Task<bool> CargarPagosAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync(_baseUrl);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var pagosDb = JsonSerializer.Deserialize<List<Pago>>(json, _jsonOptions);

                if (pagosDb != null)
                {
                    Pagos.Clear();
                    foreach (var pago in pagosDb)
                        Pagos.Add(pago);
                }

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error al cargar pagos: {ex.Message}");
                return false;
            }
        }
    }
}
