using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;

namespace StroyShopik.Views;

public partial class ProductEditWindow : Window
{
    private sealed record LookupEntry(int Id, string Name);

    private readonly int? _productId;
    private string? _photoFileName;
    private string? _selectedSourceFile;

    public ProductEditWindow(int? productId = null)
    {
        InitializeComponent();
        _productId = productId;
        LoadLookups();
        if (_productId.HasValue)
        {
            TitleText.Text = "Редактирование товара";
            IdLabel.Visibility = Visibility.Visible;
            IdBox.Visibility = Visibility.Visible;
            LoadProduct(_productId.Value);
        }
        else
        {
            LoadPreview(null);
        }
    }

    private void LoadLookups()
    {
        CategoryComboBox.ItemsSource = QueryLookup("SELECT CategoryId, CategoryName FROM dbo.Categories ORDER BY CategoryName");
        ManufacturerComboBox.ItemsSource = QueryLookup("SELECT ManufacturerId, ManufacturerName FROM dbo.Manufacturers ORDER BY ManufacturerName");
        SupplierComboBox.ItemsSource = QueryLookup("SELECT SupplierId, SupplierName FROM dbo.Suppliers ORDER BY SupplierName");
        UnitComboBox.ItemsSource = QueryLookup("SELECT UnitId, UnitName FROM dbo.Units ORDER BY UnitName");
    }

    private static List<LookupEntry> QueryLookup(string sql)
    {
        var list = new List<LookupEntry>();
        using var conn = new SqlConnection(AppConfig.ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(sql, conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(new LookupEntry(reader.GetInt32(0), reader.GetString(1)));
        return list;
    }

    private void LoadProduct(int id)
    {
        using var conn = new SqlConnection(AppConfig.ConnectionString);
        conn.Open();
        using var cmd = new SqlCommand(
            "SELECT ProductId, Article, Name, UnitId, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, PhotoPath FROM dbo.Products WHERE ProductId = @id",
            conn);
        cmd.Parameters.AddWithValue("@id", id);
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return;

        IdBox.Text = r.GetInt32(0).ToString();
        ArticleBox.Text = r.GetString(1);
        NameBox.Text = r.GetString(2);
        UnitComboBox.SelectedValue = r.GetInt32(3);
        PriceBox.Text = r.GetDecimal(4).ToString("0.##", CultureInfo.CurrentCulture);
        SupplierComboBox.SelectedValue = r.GetInt32(5);
        ManufacturerComboBox.SelectedValue = r.GetInt32(6);
        CategoryComboBox.SelectedValue = r.GetInt32(7);
        DiscountBox.Text = r.GetDecimal(8).ToString("0.##", CultureInfo.CurrentCulture);
        StockBox.Text = r.GetInt32(9).ToString();
        DescriptionBox.Text = r.IsDBNull(10) ? "" : r.GetString(10);
        _photoFileName = r.IsDBNull(11) ? null : r.GetString(11);
        LoadPreview(_photoFileName);
    }

    private void LoadPreview(string? photoPath)
    {
        var baseDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");
        var candidate = string.IsNullOrWhiteSpace(photoPath)
            ? Path.Combine(baseDir, "picture.png")
            : Path.Combine(baseDir, "Products", Path.GetFileName(photoPath));
        if (!File.Exists(candidate))
            candidate = Path.Combine(baseDir, "picture.png");
        if (!File.Exists(candidate)) return;

        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(candidate);
        bmp.EndInit();
        PreviewImage.Source = bmp;
    }

    private void ChoosePhoto_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp" };
        if (dlg.ShowDialog(this) != true) return;

        _selectedSourceFile = dlg.FileName;
        var bmp = new BitmapImage();
        bmp.BeginInit();
        bmp.CacheOption = BitmapCacheOption.OnLoad;
        bmp.UriSource = new Uri(_selectedSourceFile);
        bmp.EndInit();
        PreviewImage.Source = bmp;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ArticleBox.Text) ||
            string.IsNullOrWhiteSpace(NameBox.Text) ||
            CategoryComboBox.SelectedValue is not int categoryId ||
            ManufacturerComboBox.SelectedValue is not int manufacturerId ||
            SupplierComboBox.SelectedValue is not int supplierId ||
            UnitComboBox.SelectedValue is not int unitId)
        {
            MessageBox.Show(this, "Заполните все обязательные поля и выберите значения из списков.", "Проверка полей", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseDecimal(PriceBox.Text, out var price) || price < 0 ||
            !int.TryParse(StockBox.Text.Trim(), out var stock) || stock < 0 ||
            !TryParseDecimal(DiscountBox.Text, out var discount) || discount < 0 || discount > 100)
        {
            MessageBox.Show(this, "Проверьте цену (>= 0), количество (>= 0) и скидку (0–100).", "Проверка полей", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var finalPhoto = SavePhotoIfChanged();
        using var conn = new SqlConnection(AppConfig.ConnectionString);
        conn.Open();

        var sql = _productId.HasValue
            ? """
              UPDATE dbo.Products
              SET Article = @a, Name = @n, UnitId = @u, Price = @p, SupplierId = @s,
                  ManufacturerId = @m, CategoryId = @c, DiscountPercent = @d,
                  StockQuantity = @q, Description = @desc, PhotoPath = @photo
              WHERE ProductId = @id
              """
            : """
              INSERT INTO dbo.Products
                  (Article, Name, UnitId, Price, SupplierId, ManufacturerId, CategoryId, DiscountPercent, StockQuantity, Description, PhotoPath)
              VALUES
                  (@a, @n, @u, @p, @s, @m, @c, @d, @q, @desc, @photo)
              """;

        using var cmd = new SqlCommand(sql, conn);
        if (_productId.HasValue) cmd.Parameters.AddWithValue("@id", _productId.Value);
        cmd.Parameters.AddWithValue("@a", ArticleBox.Text.Trim());
        cmd.Parameters.AddWithValue("@n", NameBox.Text.Trim());
        cmd.Parameters.AddWithValue("@u", unitId);
        cmd.Parameters.AddWithValue("@p", Math.Round(price, 2));
        cmd.Parameters.AddWithValue("@s", supplierId);
        cmd.Parameters.AddWithValue("@m", manufacturerId);
        cmd.Parameters.AddWithValue("@c", categoryId);
        cmd.Parameters.AddWithValue("@d", Math.Round(discount, 2));
        cmd.Parameters.AddWithValue("@q", stock);
        cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(DescriptionBox.Text) ? DBNull.Value : DescriptionBox.Text.Trim());
        cmd.Parameters.AddWithValue("@photo", string.IsNullOrWhiteSpace(finalPhoto) ? DBNull.Value : finalPhoto);

        try
        {
            cmd.ExecuteNonQuery();
            DialogResult = true;
            Close();
        }
        catch (SqlException ex)
        {
            MessageBox.Show(this, ex.Message, "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? SavePhotoIfChanged()
    {
        if (string.IsNullOrWhiteSpace(_selectedSourceFile)) return _photoFileName;

        var productsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", "Products");
        Directory.CreateDirectory(productsDir);
        var fileName = $"{Guid.NewGuid():N}.png";
        var targetPath = Path.Combine(productsDir, fileName);

        var src = new BitmapImage();
        src.BeginInit();
        src.CacheOption = BitmapCacheOption.OnLoad;
        src.UriSource = new Uri(_selectedSourceFile);
        src.EndInit();

        var scale = Math.Min(1.0, Math.Min(300.0 / src.PixelWidth, 200.0 / src.PixelHeight));
        BitmapSource output = scale < 1.0
            ? new TransformedBitmap(src, new System.Windows.Media.ScaleTransform(scale, scale))
            : src;

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(output));
        using (var fs = File.Create(targetPath))
            encoder.Save(fs);

        if (!string.IsNullOrWhiteSpace(_photoFileName))
        {
            var oldPath = Path.Combine(productsDir, Path.GetFileName(_photoFileName));
            if (File.Exists(oldPath)) File.Delete(oldPath);
        }

        return fileName;
    }

    private static bool TryParseDecimal(string raw, out decimal value)
    {
        var normalized = raw.Trim().Replace(',', '.');
        return decimal.TryParse(normalized, NumberStyles.Number, CultureInfo.InvariantCulture, out value);
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
