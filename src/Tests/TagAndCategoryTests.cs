using VideoGallery.Library;

namespace VideoGallery.Tests;

public class TagAndCategoryTests
{
    [Theory]
    [InlineData("a:actor-1", true)]
    [InlineData("x:pending_2", true)]
    [InlineData("invalid", false)]
    [InlineData("A:upper", false)]
    [InlineData("a:", false)]
    public void TagIsValidChecksFormat(string name, bool expected)
    {
        Assert.Equal(expected, Tag.IsValid(name));
    }

    [Fact]
    public void TagConstructorAndUpdatesKeepNameInSync()
    {
        var tag = new Tag(Tag.Compose('a', "alice"));

        Assert.Equal("a:alice", tag.Name);
        Assert.Equal('a', tag.TagCategoryId);
        Assert.Equal("alice", tag.TagText);

        tag.TagText = "bob-2";
        Assert.Equal("a:bob-2", tag.Name);

        tag.TagCategoryId = 'q';
        Assert.Equal("q:bob-2", tag.Name);
    }

    [Fact]
    public void TagRejectsInvalidName()
    {
        Assert.Throws<ArgumentException>(() => new Tag("not-a-tag"));
        Assert.Throws<ArgumentException>(() => new Tag("A:upper"));
        Assert.Throws<ArgumentException>(() => new Tag("a:BAD"));
        Assert.Throws<ArgumentException>(() => new Tag("a:valid!"));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Tag("a:"));
    }

    [Fact]
    public void UnsavedTagsWithDifferentNamesAreDistinctInHashSet()
    {
        var video = new Video(Guid.NewGuid(), "v.mp4", TimeSpan.FromMinutes(1), 1, null);
        video.AddTags(new Tag("x:pending"), new Tag("q:hd"), new Tag("x:pending"));

        Assert.Equal(2, video.Tags.Count());
    }

    [Fact]
    public void TagCategoryUpdateChangesNameAndColorsButKeepsCode()
    {
        var category = new TagCategory("Actors", 'a', "white", "black");

        category.Update("Performers", "#112233", "#445566");

        Assert.Equal('a', category.Code);
        Assert.Equal("Performers", category.Name);
        Assert.Equal("#112233", category.ForegroundColor.CssName);
        Assert.Equal("#445566", category.BackgroundColor.CssName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TagCategoryColorRejectsEmptyCssName(string cssName)
    {
        Assert.Throws<ArgumentNullException>(() => new TagCategoryColor(cssName));
    }
}
