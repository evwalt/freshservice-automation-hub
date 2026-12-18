using Hub;
using Xunit;
using Microsoft.Extensions.Configuration;
using System.IO.Compression;

public class CabTests
{
    [Fact]
    public async Task PendingChangesFlagFreezeAndExport()
    {
        var service=new Cab(new ChangeSource(),new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Freeze:Start"]="2027-01-15",["Freeze:End"]="2027-04-16" }).Build());
        var from=new DateTime(2027,2,1);
        var item=Assert.Single(await service.Get(from));
        Assert.True(item.Freeze);
        Assert.Contains("Freeze conflict: YES",Cab.Markdown(from,[item]));
        using var zip=new ZipArchive(new MemoryStream(Cab.Word(from,[item])));
        Assert.NotNull(zip.GetEntry("word/document.xml"));
        Assert.False(service.InFreeze(new DateTime(2027,4,16),null));
    }
    private sealed class ChangeSource : IChangeService
    {
        public Task<List<Change>> Changes(CancellationToken ct=default)=>Task.FromResult(new List<Change>{new(1,"Portal patch",1,3,2,new DateTime(2027,2,1),new DateTime(2027,2,2),DateTime.UtcNow,null)});
    }
}
