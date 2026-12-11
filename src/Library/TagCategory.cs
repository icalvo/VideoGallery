namespace VideoGallery.Library;

public class TagCategory(string name, char code, TagCategoryColor foregroundColor, TagCategoryColor backgroundColor)
{
    public string Name { get; private set; } = name;
    public char Code { get; private set; } = code;
    public TagCategoryColor ForegroundColor { get; private set; } = foregroundColor;
    public TagCategoryColor BackgroundColor { get; private set; } = backgroundColor;
    public ICollection<Tag> Tags { get; } = [];
    public static TagCategory Default(char code) => new("", code, "white", "black");

    public void Update(string name, TagCategoryColor foregroundColor, TagCategoryColor backgroundColor)
    {
        Name = name;
        ForegroundColor = foregroundColor;
        BackgroundColor = backgroundColor;
    }
}
