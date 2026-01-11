using CommunityToolkit.Maui.Storage;
using PixelMasterMob.Services;
using SkiaSharp;
using SkiaSharp.Views.Maui;
using System.Threading;

namespace PixelMasterMob;

public partial class MainPage : ContentPage
{
    SKBitmap originalBitmap;
    SKBitmap currentBitmap;

    Stack<SKBitmap> history = new Stack<SKBitmap>();

    List<IFilter> filters = new List<IFilter>();

    float wmX = 50;
    float wmY = 50;

    public MainPage()
    {
        InitializeComponent();
        InitializeFilters();
    }

    private void InitializeFilters()
    {
        filters.Add(new GrayScaleFilter());
        filters.Add(new SepiaFilter());
        filters.Add(new InvertFilter());

        double[,] sharpKernel = { { 0, -1, 0 }, { -1, 5, -1 }, { 0, -1, 0 } };
        filters.Add(new KernelFilter("Резкость", sharpKernel));

        double[,] blurKernel = { { 0.11, 0.11, 0.11 }, { 0.11, 0.11, 0.11 }, { 0.11, 0.11, 0.11 } };
        filters.Add(new KernelFilter("Размытие", blurKernel));

        foreach (var filter in filters)
        {
            var btn = new Button
            {
                Text = filter.Name,
                BackgroundColor = Color.FromArgb("#2D2D2D"),
                TextColor = Colors.White,
                Padding = 10,
                Margin = new Thickness(0, 0, 5, 0),
                CornerRadius = 8
            };
            btn.Clicked += (s, e) => ApplyFilter(filter);
            FiltersContainer.Children.Add(btn);
        }
    }
    // мяу
    private async void OnPickImage(object sender, EventArgs e)
    {
        var result = await FilePicker.Default.PickAsync(PickOptions.Images);
        if (result != null)
        {
            using var stream = await result.OpenReadAsync();
            originalBitmap = SKBitmap.Decode(stream);

            history.Clear();
            currentBitmap?.Dispose();

            currentBitmap = originalBitmap.Copy();
            UpdatePreview();
        }
    }

    private void ApplyFilter(IFilter filter)
    {
        if (currentBitmap == null) return;

        history.Push(currentBitmap.Copy());

        filter.Apply(currentBitmap);
        UpdatePreview();
    }

    private void OnUndoClicked(object sender, EventArgs e)
    {
        if (history.Count > 0)
        {
            currentBitmap?.Dispose();
            currentBitmap = history.Pop();
            UpdatePreview();
        }
    }

    private void OnResetClicked(object sender, EventArgs e)
    {
        if (originalBitmap == null) return;

        history.Clear();
        currentBitmap?.Dispose();
        currentBitmap = originalBitmap.Copy();
        UpdatePreview();
    }

    private void OnWatermarkPan(object sender, PanUpdatedEventArgs e)
    {
        if (currentBitmap == null) return;

        switch (e.StatusType)
        {
            case GestureStatus.Running:
                wmX += (float)e.TotalX / 5;
                wmY += (float)e.TotalY / 5;
                break;

            case GestureStatus.Completed:
                history.Push(currentBitmap.Copy());
                var wmService = new WatermarkService();
                wmService.DrawWatermark(currentBitmap, "PixelMaster", (int)wmX, (int)wmY);
                UpdatePreview();
                break;
        }
    }

    private void UpdatePreview()
    {
        if (currentBitmap == null) return;

        SKImage image = SKImage.FromBitmap(currentBitmap);
        SKData data = image.Encode(SKEncodedImageFormat.Png, 100);
        PreviewImage.Source = ImageSource.FromStream(() => data.AsStream());
    }

    private async void OnSaveImage(object sender, EventArgs e)
    {
        if (currentBitmap == null) return;

        try
        {
            using var image = SKImage.FromBitmap(currentBitmap);
            using var data = image.Encode(SKEncodedImageFormat.Jpeg, 100);

            var fileSaveResult = await FileSaver.Default.SaveAsync($"PM_{DateTime.Now:yyyyMMdd_HHmmss}.jpg", data.AsStream(), CancellationToken.None);

            if (fileSaveResult.IsSuccessful)
                await DisplayAlert("Успех", "Фото сохранено в галерею!", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", "Не удалось сохранить: " + ex.Message, "OK");
        }
    }
}