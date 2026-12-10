using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EduApply.Ranking.BLL.RankingInputs;
using EduApply.Ranking.BLL.Execution;
namespace EduApply.Ranking.BLL.Management;
public static class RankingSnapshotReader
{
 public static RankingInput Read(RankingSnapshotEnvelope envelope)
 {
  if(envelope is null||envelope.SnapshotId==Guid.Empty||envelope.Version!=1||envelope.PayloadJson is null||Encoding.UTF8.GetByteCount(envelope.PayloadJson)>20*1024*1024
   ||Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(envelope.PayloadJson)))!=envelope.Sha256) throw new RankingDataException("snapshot_hash_mismatch");
  try {return JsonSerializer.Deserialize<RankingInput>(envelope.PayloadJson)??throw new JsonException();}
  catch(JsonException) {throw new RankingDataException("snapshot_schema_invalid");}
 }
}
