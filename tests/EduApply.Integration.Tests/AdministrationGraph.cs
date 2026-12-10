using System.Text.Json;
namespace EduApply.Integration.Tests;
public sealed record AdministrationGraph(JsonElement Campaign,JsonElement School,JsonElement Program,JsonElement Subject,JsonElement Formula,JsonElement Class,JsonElement Stage);
