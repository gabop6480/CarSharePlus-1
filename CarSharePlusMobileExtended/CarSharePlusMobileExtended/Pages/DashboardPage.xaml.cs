using CarSharePlusMobileExtended.ViewModels;

namespace CarSharePlusMobileExtended.Pages
{
    public partial class DashboardPage : ContentPage
    {
        // Guardamos una referencia local al ViewModel por si necesitamos acceder a él en otros eventos
        private readonly DashboardViewModel _viewModel;

        // El constructor recibe el ViewModel automáticamente gracias a la inyección de dependencias configurada en MauiProgram.cs
        public DashboardPage(DashboardViewModel viewModel)
        {
            InitializeComponent();

            _viewModel = viewModel;
            BindingContext = _viewModel;
        }

        // Este método se ejecuta cada vez que la pantalla se muestra al usuario.
        // Es el lugar perfecto para recargar los datos y asegurar que el gráfico esté al día.
        protected override async void OnAppearing()
        {
            base.OnAppearing();

            // Ejecutamos el comando de carga de datos definido en el ViewModel.
            // Esto refrescará las estadísticas y el gráfico cada vez que entres a esta pantalla.
            if (_viewModel.CargarDatosCommand.CanExecute(null))
            {
                await _viewModel.CargarDatosCommand.ExecuteAsync(null);
            }
        }
    }
}