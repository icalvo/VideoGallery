namespace VideoGallery.Library.Infrastructure;

public sealed class NoopDisposable : IDisposable
{
    public void Dispose() => GC.SuppressFinalize(this);
}
