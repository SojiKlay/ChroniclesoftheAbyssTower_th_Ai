using ChroniclesoftheAbyssTower.Models;
using ChroniclesoftheAbyssTower.Services;
using ChroniclesoftheAbyssTower.ViewModels.Base;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChroniclesoftheAbyssTower.ViewModels
{
    public partial class AIOracleViewModel : BaseViewModel
    {
        private readonly AIOracleService _aiOracleService;
        private readonly PlayerService _playerService;

        [ObservableProperty]
        private string apiKey = string.Empty;

        [ObservableProperty]
        private string playerSummary = "ยังไม่มีตัวละครที่กำลังเล่น";

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasAdvice))]
        private string adviceText = string.Empty;

        [ObservableProperty]
        private string savedAtText = string.Empty;

        public bool HasAdvice => !string.IsNullOrWhiteSpace(AdviceText);

        public AIOracleViewModel(AIOracleService aiOracleService, PlayerService playerService)
        {
            _aiOracleService = aiOracleService;
            _playerService = playerService;
            Title = "คำทำนาย AI";
        }

        public async Task OnAppearingAsync()
        {
            ApiKey = _aiOracleService.ApiKey;
            await LoadPlayerStateAsync();
        }

        [RelayCommand]
        private async Task AskOracleAsync()
        {
            if (IsBusy) return;

            try
            {
                ClearError();
                IsBusy = true;
                _aiOracleService.ApiKey = ApiKey;

                var advice = await _aiOracleService.GenerateAdviceAsync();
                ApplyAdvice(advice);
            }
            catch (HttpRequestException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AIOracleVM.AskOracle.Http] {ex}");
                SetError("ไม่สามารถเชื่อมต่อ Gemini API ได้ กรุณาตรวจสอบอินเทอร์เน็ตแล้วลองใหม่");
            }
            catch (TaskCanceledException ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AIOracleVM.AskOracle.Timeout] {ex}");
                SetError("การเชื่อมต่อ Gemini ใช้เวลานานเกินไป กรุณาลองใหม่อีกครั้ง");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AIOracleVM.AskOracle] {ex}");
                SetError(ex.Message);
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private async Task BackAsync()
        {
            await Shell.Current.GoToAsync("..");
        }

        private async Task LoadPlayerStateAsync()
        {
            var player = await _playerService.GetActivePlayerAsync();
            if (player == null)
            {
                PlayerSummary = "กรุณาเริ่มเกมหรือเล่นต่อก่อนใช้งาน AI Oracle";
                AdviceText = string.Empty;
                SavedAtText = string.Empty;
                return;
            }

            PlayerSummary = $"{player.PlayerName} | ชั้น {player.CurrentFloor}/30 | HP {player.Hp}/{player.MaxHp} | ทอง {player.Gold}";

            var latest = await _aiOracleService.GetLatestAdviceAsync(player.PlayerId);
            if (latest != null)
            {
                ApplyAdvice(latest);
            }
        }

        private void ApplyAdvice(AIOracleAdvice advice)
        {
            AdviceText = advice.AdviceText;
            SavedAtText = $"บันทึก: {advice.CreatedAt.ToLocalTime():dd/MM/yyyy HH:mm}";
        }
    }
}
