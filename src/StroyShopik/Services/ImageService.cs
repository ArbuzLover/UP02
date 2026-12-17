using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace StroyShopik.Services;

/// <summary>Работа с изображениями товаров: загрузка, масштабирование до 300×200, сохранение и удаление.</summary>
public static class ImageService
{
    /// <summary>
    /// Папка, из которой запущено приложение.
    /// </summary>
    private static readonly string BaseDirectory = AppDomain.CurrentDomain.BaseDirectory;

    /// <summary>
    /// Загружает фото товара; если пути нет или файл отсутствует — возвращает заглушку picture.png.
    /// </summary>
    /// <param name="relativePath">Относительный путь к файлу.</param>
    /// <returns>Изображение товара или заглушка.</returns>
    public static BitmapImage LoadProductImage(string relativePath)
    {
        if (!string.IsNullOrWhiteSpace(relativePath))
        {
            string fullPath = Path.Combine(BaseDirectory, relativePath);
            if (File.Exists(fullPath))
            {
                try
                {
                    return LoadFromFile(fullPath);
                }
                catch (Exception exception)
                {
                    DebugLog.Error("Не удалось загрузить изображение " + fullPath, exception);
                }
            }
        }

        return LoadPlaceholder();
    }

    /// <summary>
    /// Загрузка из файла без блокировки файла (его можно потом заменить или удалить).
    /// </summary>
    /// <param name="fullPath">Полный путь к файлу изображения.</param>
    /// <returns>Изображение, загруженное из файла.</returns>
    public static BitmapImage LoadFromFile(string fullPath)
    {
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
        image.UriSource = new Uri(fullPath, UriKind.Absolute);
        image.EndInit();
        image.Freeze();
        return image;
    }

    /// <summary>
    /// Загружает картинку-заглушку picture.png из ресурсов приложения.
    /// </summary>
    /// <returns>Изображение-заглушка.</returns>
    public static BitmapImage LoadPlaceholder()
    {
        var image = new BitmapImage(new Uri("pack://application:,,,/Images/picture.png", UriKind.Absolute));
        image.Freeze();
        return image;
    }

    /// <summary>
    /// Сохраняет выбранное изображение в папку приложения. Если оно больше 300×200, пропорционально уменьшается. Возвращает относительный путь для записи в БД.
    /// </summary>
    /// <param name="sourceFullPath">Полный путь к исходному файлу изображения.</param>
    /// <returns>Относительный путь сохранённого файла.</returns>
    public static string SaveProductImage(string sourceFullPath)
    {
        BitmapImage source = LoadFromFile(sourceFullPath);
        double scale = Math.Min(1.0, Math.Min(
            (double)AppConfig.ImageMaxWidth / source.PixelWidth,
            (double)AppConfig.ImageMaxHeight / source.PixelHeight));

        BitmapSource result = source;
        if (scale < 1.0)
        {
            result = new TransformedBitmap(source, new ScaleTransform(scale, scale));
        }

        // JPEG не поддерживает прозрачность — приводим к 24-битному формату
        result = new FormatConvertedBitmap(result, PixelFormats.Bgr24, null, 0);

        string folder = Path.Combine(BaseDirectory, AppConfig.ProductImagesFolder);
        Directory.CreateDirectory(folder);
        string fileName = Guid.NewGuid().ToString("N") + ".jpg";

        var encoder = new JpegBitmapEncoder { QualityLevel = 90 };
        encoder.Frames.Add(BitmapFrame.Create(result));
        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create, FileAccess.Write))
        {
            encoder.Save(stream);
        }

        return Path.Combine(AppConfig.ProductImagesFolder, fileName);
    }

    /// <summary>
    /// Удаляет файл изображения из папки приложения (ошибки удаления не прерывают работу).
    /// </summary>
    /// <param name="relativePath">Относительный путь к файлу.</param>
    public static void DeleteProductImage(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        try
        {
            string fullPath = Path.Combine(BaseDirectory, relativePath);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch (Exception exception)
        {
            DebugLog.Error("Не удалось удалить изображение " + relativePath, exception);
        }
    }
}
