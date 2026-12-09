namespace PoliPage.AspNetCore.ExampleApp.Endpoints;

// What the demo routes read from the query string. The demo page edits these fields; a call
// without them renders getting-started / welcome with { name: "SDK Demo" }.
internal static class DemoInput
{
    public const string DefaultProject = "getting-started";
    public const string DefaultTemplate = "welcome";
    public const string DefaultName = "SDK Demo";

    public const int DefaultThumbnailWidth = 240;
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

    // ?width= (64 to 1200, default 240) and ?format= (png, jpeg, webp, default: the API's).
    // Returns null and sets `error` when a value is out of range.
    public static ThumbnailOptions? ThumbnailsFromQuery(HttpRequest request, out string? error)
    {
        ArgumentNullException.ThrowIfNull(request);

        error = null;
        var width = DefaultThumbnailWidth;
        var rawWidth = Read(request, "width");
        if (rawWidth is not null
            && (!int.TryParse(rawWidth, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out width)
                || width < MinThumbnailWidth
                || width > MaxThumbnailWidth))
        {
            error = $"width must be an integer from {MinThumbnailWidth} to {MaxThumbnailWidth}.";
            return null;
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
