using Microsoft.Extensions.Logging;
using CommunityToolkit.Maui;
using CarSharePlusMobileExtended.Pages;
using CarSharePlusMobileExtended.ViewModels;
// Asegúrate de incluir el namespace de tus ViewModels compartidos si están ahí
using CarSharePlusShared.ViewModels;

namespace CarSharePlusMobileExtended
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();

            builder
                .UseMauiApp<App>()
                .UseMauiCommunityToolkit()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });

#if ANDROID || IOS
            builder.UseMauiMaps();
#endif

#if DEBUG
            builder.Logging.AddDebug();
#endif

            // 🌐 Configuración del HTTP Client
            // Esto permite que DashboardViewModel reciba un HttpClient configurado
            builder.Services.AddScoped(sp => new HttpClient
            {
                // NOTA: 
                // - Usa "http://10.0.2.2:5000" (o el puerto de tu API) para el Emulador de Android.
                // - Usa "https://localhost:7123" para Windows/Mac.
                // - Asegúrate de que el puerto coincida con el de tu 'launchSettings.json' de la API.
                BaseAddress = new Uri(
                    DeviceInfo.Platform == DevicePlatform.Android
                    ? "http://10.0.2.2:5136" // Reemplaza 5270 con tu puerto HTTP real
                    : "https://localhost:7080" // Reemplaza con tu puerto HTTPS real
                )
            });

            // 📱 Registro de Páginas y ViewModels

            // Dashboard
            builder.Services.AddTransient<DashboardViewModel>();
            builder.Services.AddTransient<DashboardPage>();

            // Mapas
            builder.Services.AddTransient<MapasViewModel>();
            builder.Services.AddTransient<MapasPage>();

            // Evaluaciones
            builder.Services.AddTransient<EvaluacionesViewModel>();
            builder.Services.AddTransient<EvaluacionesPage>();
            builder.Services.AddTransient<AgregarEvaluacionViewModel>();
            builder.Services.AddTransient<AgregarEvaluacionPage>();
            builder.Services.AddTransient<EditarEvaluacionViewModel>();
            builder.Services.AddTransient<EditarEvaluacionPage>();

            // Pagos
            builder.Services.AddTransient<PagosViewModel>();
            builder.Services.AddTransient<PagosPage>();

            // Perfil
            builder.Services.AddTransient<PerfilViewModel>();
            builder.Services.AddTransient<PerfilPage>();

            // Reservas
            // Nota: Verifica si ReservarVehiculo usa VehiculoViewModel o ReservaViewModel
            builder.Services.AddTransient<VehiculoViewModel>();
            builder.Services.AddTransient<ReservarVehiculoPage>();

            builder.Services.AddTransient<ReservasViewModel>();
            builder.Services.AddTransient<ReservasPage>();

            // Recomendaciones
            builder.Services.AddTransient<RecomendacionesViewModel>();
            builder.Services.AddTransient<RecomendacionesPage>();

            var app = builder.Build();

            // 🛑 Verificación de Servicios en Debug
            if (global::System.Diagnostics.Debugger.IsAttached)
            {
                // Verificamos que se pueda resolver el DashboardViewModel correctamente
                try
                {
                    var vm = app.Services.GetService<DashboardViewModel>();
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error resolviendo servicios: {ex.Message}");
                    global::System.Diagnostics.Debugger.Break();
                }
            }

            return app;
        }
    }
}