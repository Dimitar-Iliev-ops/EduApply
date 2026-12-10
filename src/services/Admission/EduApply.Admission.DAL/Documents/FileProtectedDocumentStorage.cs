using Microsoft.Extensions.Options;
namespace EduApply.Admission.DAL.Documents;
public sealed class FileProtectedDocumentStorage(IOptions<DocumentStorageOptions> options) : IProtectedDocumentStorage
{
    private string Root()
    {
        var root=options.Value.RootPath;
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root) || root.Split(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar).Any(x=>x.Equals("wwwroot",StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Private absolute document storage outside web roots must be configured.");
        root=Path.GetFullPath(root); Directory.CreateDirectory(root);
        if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(root,UnixFileMode.UserRead|UnixFileMode.UserWrite|UnixFileMode.UserExecute);
        return root;
    }
    private string Location(Guid key) => Path.Combine(Root(),key.ToString("N")+".object");
    public async Task<Guid> WriteAsync(byte[] content,CancellationToken ct)
    {
        var key=Guid.NewGuid(); var final=Location(key); var staging=final+".upload";
        try
        {
            await using(var stream=new FileStream(staging,FileMode.CreateNew,FileAccess.Write,FileShare.None,81920,FileOptions.Asynchronous))
                await stream.WriteAsync(content,ct);
            if (!OperatingSystem.IsWindows()) File.SetUnixFileMode(staging,UnixFileMode.UserRead|UnixFileMode.UserWrite);
            File.Move(staging,final,false); return key;
        }
        finally { if (File.Exists(staging)) File.Delete(staging); }
    }
    public Task<byte[]> ReadAsync(Guid key,CancellationToken ct)
    { var path=Location(key); if(new FileInfo(path).Length>5242880) throw new IOException("Stored content exceeds its limit."); return File.ReadAllBytesAsync(path,ct); }
    public bool Exists(Guid key) => File.Exists(Location(key));
    public IEnumerable<StoredDocumentObject> OlderThan(DateTimeOffset cutoff)
    {
        foreach(var path in Directory.EnumerateFiles(Root()))
        {
            var name=Path.GetFileName(path);
            if (!(name.EndsWith(".object",StringComparison.Ordinal) || name.EndsWith(".object.upload",StringComparison.Ordinal))) continue;
            if (!Guid.TryParseExact(name.Split('.')[0],"N",out var key)) continue;
            var modified=new DateTimeOffset(File.GetLastWriteTimeUtc(path));
            if (modified<cutoff) yield return new(key,modified);
        }
    }
    public void Remove(Guid key)
    { var path=Location(key); File.Delete(path); File.Delete(path+".upload"); }
}
