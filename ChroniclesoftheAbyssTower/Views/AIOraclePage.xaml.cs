using ChroniclesoftheAbyssTower.ViewModels;

namespace ChroniclesoftheAbyssTower.Views
{
    public partial class AIOraclePage : ContentPage
    {
        public AIOraclePage(AIOracleViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is AIOracleViewModel vm)
            {
                await vm.OnAppearingAsync();
            }
        }
    }
}
