using LostTechClient.Models;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace LostTechClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly HttpClient client = new()
        {
            BaseAddress = new Uri("http://172.16.0.13:5000/"),
            Timeout = TimeSpan.FromSeconds(10)
        };

        public MainWindow()
        {
            InitializeComponent();

            client.DefaultRequestHeaders.Add("X-Student-Id", "student01");
            Loaded += MainWindow_Loaded;
        }
        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadCategoriesAsync();
            await LoadEquipmentAsync("api/equipment"); 
        }
        private async Task LoadCategoriesAsync()
        {
            try
            {
                using var response = await client.GetAsync("api/categories");
                var result = await response.Content
                    .ReadFromJsonAsync<ApiResponse<List<string>>>();

                if (result?.Success == true && result.Data != null)
                {
                    CategoryBox.ItemsSource = result.Data;
                }
                else
                {
                    StatusText.Text = result?.Message ?? "Не удалось загрузить категории";
                }
            }
            catch
            {
                StatusText.Text = "Ошибка загрузки категорий";
            }
        }
        private async Task LoadEquipmentAsync(string url)
        {
            try
            {
                StatusText.Text = "Загрузка...";

                using var response = await client.GetAsync(url);
                var result = await response.Content
                    .ReadFromJsonAsync<ApiResponse<List<Equipment>>>();

                if (result?.Success == true && result.Data != null)
                {
                    EquipmentGrid.ItemsSource = result.Data;
                    StatusText.Text = $"Получено записей: {result.Data.Count}";
                }
                else
                {
                    StatusText.Text = result?.Message ?? "Ошибка ответа сервера";
                }
            }
            catch
            {
                StatusText.Text = "Ошибка получения данных";
            }
        }


        private async void BtnByPrice_Click(object sender, RoutedEventArgs e)
        {
            string rawPrice = PriceBox.Text.Trim().Replace(',', '.');

            if (!decimal.TryParse(rawPrice, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out decimal maxPrice) || maxPrice < 0)
            {
                StatusText.Text = "Введите корректную неотрицательную цену";
                return;
            }

            string value = rawPrice.ToString(CultureInfo.InvariantCulture);
            await LoadEquipmentAsync($"api/equipment/filter?maxPrice={value}");
        }

        private async void BtnByCategory_Click(object sender, RoutedEventArgs e)
        {
            string? category = CategoryBox.SelectedItem?.ToString() ?? CategoryBox.Text;

            if (string.IsNullOrWhiteSpace(category))
            {
                StatusText.Text = "Выберите или введите категорию";
                return;
            }

            string encodedCategory = Uri.EscapeDataString(category.Trim());
            await LoadEquipmentAsync($"api/equipment/search?category={encodedCategory}");
        }

        private async void BtnRented_Click(object sender, RoutedEventArgs e)
        {
            await LoadEquipmentAsync("api/equipment/rented");
        }

        private async void BtnAvailable_Click(object sender, RoutedEventArgs e)
        {
            await LoadEquipmentAsync("api/equipment/available");
        }
        

        private async void BtnAll_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StatusText.Text = "Загрузка...";

                // Отправка GET-запроса
                using var response = await client.GetAsync("api/equipment");

                // Преобразование JSON-ответа в объект C#
                var result = await response.Content
                    .ReadFromJsonAsync<ApiResponse<List<Equipment>>>();

                // Проверка успешности запроса
                if (result?.Success == true &&
                    result.Data != null)
                {
                    // Отображение оборудования в таблице
                    EquipmentGrid.ItemsSource = result.Data;

                    StatusText.Text = $"Получено записей: {result.Data.Count}";
                }
                else
                {
                    // Обработка ошибки, возвращённой сервером
                    StatusText.Text = $"{result.Message}";
                }
            }
            catch
            {
                // Обработка исключений при обращении к серверу
                StatusText.Text = "Ошибка получения данных";
            }

        }

        private async void BtnDetails_Click(object sender, RoutedEventArgs e)
        {
            if (EquipmentGrid.SelectedItem is not Equipment selected)
            {
                StatusText.Text = "Выберите запись в таблице";
                return;
            }

            try
            {
                StatusText.Text = "Загрузка деталей...";

                using var response = await client.GetAsync($"api/equipment/{selected.Id}");
                var result = await response.Content
                    .ReadFromJsonAsync<ApiResponse<Equipment>>();

                if (result?.Success == true && result.Data != null)
                {
                    var item = result.Data;
                    StatusText.Text = $"Загружено: {item.Title}";

                    MessageBox.Show(
                        $"ID: {item.Id}\n" +
                        $"Название: {item.Title}\n" +
                        $"Категория: {item.Category}\n" +
                        $"Серийный номер: {item.SerialNumber}\n" +
                        $"Цена за сутки: {item.PricePerDay} ₽\n" +
                        $"Статус: {(item.IsRented ? "В аренде" : "Свободно")}",
                        "Подробная информация",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                else
                {
                    StatusText.Text = result?.Message ?? "Запись не найдена";
                }
            }
            catch
            {
                StatusText.Text = "Ошибка получения данных";
            }
        }
    }
}