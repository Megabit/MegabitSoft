using System.Globalization;

namespace MegabitSoft.Components.Pages.Blog;

public sealed record BlogPost(
    string Path,
    string Title,
    DateOnly Published,
    string Category,
    string Excerpt,
    string LinkText)
{
    public string IsoDate => Published.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public string DisplayDate => Published.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
}
