using System.Xml.Linq;
namespace EduApply.Integration.Tests;
public sealed class ArchitectureTests
{
    [Fact]
    public void ProjectGraphHasNoCyclesOrForbiddenLayerReferences()
    {
        var root=new DirectoryInfo(AppContext.BaseDirectory);
        while(root is not null && !File.Exists(Path.Combine(root.FullName,"EduApply.sln"))) root=root.Parent;
        Assert.NotNull(root);
        var graph=Directory.GetFiles(Path.Combine(root.FullName,"src"),"*.csproj",SearchOption.AllDirectories)
            .Where(p => !p.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .ToDictionary(Path.GetFullPath,p=>XDocument.Load(p).Descendants("ProjectReference")
                .Select(x=>Path.GetFullPath(Path.Combine(Path.GetDirectoryName(p)!,x.Attribute("Include")!.Value))).ToArray());
        foreach(var service in new[]{"Identity","Admission","Ranking"})
        foreach(var layer in new[]{"API","BLL","DAL"})
        {
            var name=$"EduApply.{service}.{layer}";
            var project=graph.Keys.Single(p=>Path.GetFileNameWithoutExtension(p)==name);
            var refs=graph[project].Select(p=>Path.GetFileNameWithoutExtension(p)).ToArray();
            var expected=layer switch {
                "API"=>new[]{$"EduApply.{service}.BLL","EduApply.ServiceDefaults"},
                "BLL"=>new[]{$"EduApply.{service}.DAL","EduApply.ServiceDefaults"},
                _=>Array.Empty<string>()};
            Assert.Equal(expected.Order(),refs.Order());
        }
        foreach(var node in graph.Keys) Visit(node,new HashSet<string>(),graph);
        var shared=graph.Keys.Single(p=>Path.GetFileNameWithoutExtension(p)=="EduApply.ServiceDefaults");
        Assert.Empty(graph[shared]);
        foreach(var controller in Directory.GetFiles(Path.Combine(root.FullName,"src/services"),"*Controller.cs",SearchOption.AllDirectories))
            Assert.DoesNotContain("DbContext",File.ReadAllText(controller));
    }
    private static void Visit(string node, HashSet<string> path, Dictionary<string,string[]> graph)
    {
        Assert.True(path.Add(node),$"Circular dependency at {node}");
        foreach(var next in graph[node]) Visit(next,path,graph);
        path.Remove(node);
    }
}
