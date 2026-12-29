namespace PoliPage.AspNetCore.ExampleApp.Endpoints;

// What the demo routes read from the query string. A call without them renders
// getting-started / welcome with { name: "SDK Demo" }.
internal static class DemoInput
{
    public const string DefaultProject = "getting-started";
    public const string DefaultTemplate = "welcome";
    public const string DefaultName = "SDK Demo";

    public const int MinThumbnailWidth = 64;
    public const int MaxThumbnailWidth = 1200;

    // ?project=, ?template= and ?name= (data.name); an absent or blank value keeps its default.
    public static RenderInput FromQuery(HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new RenderInput
        {
            Project = Read(request, "project") ?? DefaultProject,
            Template = Read(request, "template") ?? DefaultTemplate,
            Data = new { name = Read(request, "name") ?? DefaultName },
        };
    }

    // ?width= (64 to 1200) and ?format= (png, jpeg, webp). One that is absent or blank is not sent: the
    // API's default applies.
    // Returns null and sets `error` when a value is invalid.
    public static ThumbnailOptions? ThumbnailsFromQuery(HttpRequest request, out string? error)
    {
        ArgumentNullException.ThrowIfNull(request);

        error = null;
        int? width = null;
        var rawWidth = Read(request, "width");
        if (rawWidth is not null)
        {
            // BigInteger: an integer too large for int is out of range, not a non-integer.
            if (!System.Numerics.BigInteger.TryParse(rawWidth, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var parsed))
            {
                // The API contract's wording (impl.documents-thumbnails-invalid-width).
                error = "width must be an integer";
                return null;
            }

            if (parsed < MinThumbnailWidth || parsed > MaxThumbnailWidth)
            {
                error = $"width must be an integer from {MinThumbnailWidth} to {MaxThumbnailWidth}.";
                return null;
            }

            width = (int)parsed;
        }

        ThumbnailFormat? format = null;
        var rawFormat = Read(request, "format");
        if (rawFormat is not null)
        {
            format = rawFormat switch
            {
                "png" => ThumbnailFormat.Png,
                "jpeg" => ThumbnailFormat.Jpeg,
                "webp" => ThumbnailFormat.Webp,
                _ => null,
            };
            if (format is null)
            {
                error = "format must be png, jpeg or webp.";
                return null;
            }
        }

        return new ThumbnailOptions { Width = width, Format = format };
    }

    private static string? Read(HttpRequest request, string key)
    {
        var value = request.Query[key].ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
