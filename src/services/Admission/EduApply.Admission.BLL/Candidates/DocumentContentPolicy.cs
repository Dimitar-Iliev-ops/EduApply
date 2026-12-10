using System.Security.Cryptography;
using EduApply.ServiceDefaults.Security;
namespace EduApply.Admission.BLL.Candidates;
public static class DocumentContentPolicy
{
    public const int MaximumBytes=5*1024*1024;
    public static string Validate(string fileName,string contentType,byte[] content)
    {
        if(string.IsNullOrWhiteSpace(fileName)||fileName.Length>150||fileName.Contains('/')||fileName.Contains('\\')||fileName.Contains(':')||fileName.Contains("..",StringComparison.Ordinal)||fileName.Any(char.IsControl))
            throw new ApiFailureException(400,"invalid_filename","Use a plain document filename without paths or control characters.");
        if(content.Length is <1 or >MaximumBytes) throw new ApiFailureException(400,"invalid_file_size","Document size must be 1 byte to 5 MiB.");
        var extension=Path.GetExtension(fileName).ToLowerInvariant(); var type=contentType.ToLowerInvariant();
        var pdf=extension==".pdf" && type=="application/pdf" && content.AsSpan().StartsWith("%PDF-"u8)
            && System.Text.Encoding.ASCII.GetString(content.AsSpan(Math.Max(0,content.Length-1024))).Contains("%%EOF",StringComparison.Ordinal);
        var png=extension==".png" && type=="image/png" && content.Length>=33 && content.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}) && content.AsSpan(12,4).SequenceEqual("IHDR"u8)
            && content.AsSpan(content.Length-8,4).SequenceEqual("IEND"u8);
        var jpeg=extension is ".jpg" or ".jpeg" && type=="image/jpeg" && content.Length>=4 && content[0]==255 && content[1]==216 && content[2]==255 && content[^2]==255 && content[^1]==217;
        if(!pdf&&!png&&!jpeg) throw new ApiFailureException(400,"invalid_file_type","Only matching PDF, PNG or JPEG filenames, MIME types and signatures are accepted.");
        return Convert.ToHexString(SHA256.HashData(content));
    }
}
