namespace MergingBlocks.Services.Files
{
    public interface IFileLoader
    {
        bool TryLoadFile<T>(string path, out T data);
    }

    public interface IFileWriter
    {
        bool TrySaveFile<T>(string path, T data);
    }

    // What a service that persists something needs: read and write by format. Naming the seam is what
    // lets save-dependent rules be tested against an in-memory store instead of the real disk.
    public interface IFileStore
    {
        bool TryLoad<T>(FileType fileType, string path, out T data);

        bool TryWrite<T>(FileType fileType, string path, T data);
    }
}
