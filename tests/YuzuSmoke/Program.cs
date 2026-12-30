extern alias launcher;
using System.IO.Compression;
using launcher::Kl.Core;
using Kwb.Core;
using Ked.Workbench;

// Isolated Launcher, real Workbench composition and real Studio session.
const string id = "ked-template-yuzu";
var packageRoot = Path.GetFullPath(args[0]);
var temp = Directory.CreateDirectory(Path.Combine(packageRoot, "smoke-"+Guid.NewGuid().ToString("N")[..8]));
var paths = new LauncherPaths(temp.FullName);
var source = Path.Combine(packageRoot,"template-feed",id);
var target = Path.Combine(paths.Root,"template-feed",id);
foreach (var file in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
{
    var copy=Path.Combine(target,Path.GetRelativePath(source,file));
    Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
    File.Copy(file,copy);
}
var live = new LauncherSession(paths,new launcher::Kl.Core.ToolsFile("owner",[]),new FolderReleaseSource(paths.Root),
    new launcher::Kl.Core.SystemProcessStarter(),default,offline:true);
void Check(bool ok,string? problem)
{
    if(!ok) throw new InvalidDataException(problem ?? "Yuzu verification failed");
}
var entry=live.TemplateCatalog().Single(g=>g.Id==id);
Check(entry.Available && entry.Info.Screenshots.Length==8,"Missing catalog images");
foreach (var shot in entry.Info.Screenshots)
{
    using var image=live.OpenCatalogScreenshot(id,shot);
    Check(image.Length>0,"Empty image");
}
var installed=await live.AddTemplateAsync(id,default);
var item=installed.Package ?? throw new InvalidDataException(installed.Problem);
Console.WriteLine("Installed "+item.Label+" "+item.Fingerprint);
foreach(bool sample in new[]{true,false})
{
    var created=live.CreateTemplateProject(item,paths.Root,sample?"견본":"편집 프로젝트",sample);
    var view=created.Project ?? throw new InvalidDataException(created.Problem);
    var opened=live.OpenProject(view.Folder);
    Check(opened.Project!=null,opened.Problem);
    Check(live.Workbench()?.Play.CanPlay==true,"Cannot play this project");
    Console.WriteLine("Created "+view.Folder);
}
// Optional previous ZIP exercises the same version change as the Launcher project detail page.
if (args.Length>2)
{
    var older=live.InstallTemplate(args[2]);
    var from=older.Package ?? throw new InvalidDataException(older.Problem);
    var copy=live.CreateTemplateProject(from,paths.Root,"버전 변경 검사",false);
    var work=copy.Project ?? throw new InvalidDataException(copy.Problem);
    var original=live.OpenProject(work.Folder).Project ?? throw new InvalidDataException("Old project");
    var manuscript=Path.Combine(original.Folder,"story","chapters","sf_summer01.vnstory.json");
    var before=File.ReadAllBytes(manuscript);
    var changed=live.ChangeTemplateVersion(original,live.SelectedPlayer(original),item);
    Check(changed==null,changed);
    var after=live.OpenProject(original.Folder).Project ?? throw new InvalidDataException("Upgrade");
    Check(live.SelectedPlayer(after).Package?.Fingerprint==item.Fingerprint,"Selected version");
    Check(before.SequenceEqual(File.ReadAllBytes(manuscript)),"Upgrade changed the story");
    Console.WriteLine("Upgraded "+from.Manifest.Version+" to "+item.Manifest.Version+" with unchanged story");
}
var project=live.Project()!.Project!;
var root=project.Folder;
var player=Path.GetFullPath(Path.Combine(paths.Root,"templates",id,item.Manifest.Version,item.Manifest.Executable));
var spec=new Start(2,Start.NewId(),Start.Now+120,root,project.Manifest.ProjectId,
    Binary.Capture(Path.Combine(root,"ked-project.json")).Hash,paths.Root,true,false,
    Binary.Capture(player),item.Manifest.Features,null,[new("writer","writer","Director","0.0.0",null,"설치 필요")]);
using (WorkbenchSession.Claim(spec))
{
    var bench=new WorkbenchSession(spec);
    var file=bench.Scripts().Single();
    Check(await bench.BeginStudioEdit()==null,"Unexpected draft");
    try
    {
        var before=bench.ReadSource(file);
        var changed=before.Replace("아직 한 줄도 못 썼어.","아직 한 줄도 쓰지 못했어.");
        Check(changed!=before,"Missing sample text");
        var result=await bench.SaveStudio(file,changed);
        Check(result.Saved,result.Message);
        Check(bench.ReadScript(file).Contains("아직 한 줄도 쓰지 못했어."),"Composition did not update game script");
    }
    finally { await bench.EndStudioEdit(); }
    Console.WriteLine("Workbench saved "+file);
    bench.ObservePlayer(true);
    try
    {
        var play = bench.Play("previewStart");
        Check(play.Ok,play.Message);
        await Until(()=>bench.CurrentReading() is { Line:"sf01_001" },"Workbench previewStart");
        var jump=bench.PreviewLine(root,"sf01_007");
        Check(jump.Ok,jump.Message);
        await Until(()=>bench.CurrentReading(true) is { Line:"sf01_007", Scene:not null },"Workbench previewLine");
        Console.WriteLine("Workbench previewStart / previewLine / scene OK");
    }
    finally
    {
        bench.OwnedGame(root)?.RequestClose();
        await Until(()=>bench.InspectGame(root)==Kwb.Core.GameState.Closed,"Workbench Player exit");
        bench.ObservePlayer(false);
    }
}
async Task Until(Func<bool> ready,string reason)
{
    var limit=DateTime.UtcNow.AddSeconds(45);
    while(!ready())
    {
        if (DateTime.UtcNow>limit) throw new TimeoutException(reason);
        await Task.Delay(120);
    }
}
live.ObservePlayer(true);
try
{
    var start=live.StartGame(root);
    Check(start.Ok,start.Message);
    await Until(()=>live.PositionLabel(live.InspectGame(root)).Label=="게임 홈 표시 확인","home");
    var preview=live.PreviewLine(root,"sf01_005");
    Check(preview.Ok,preview.Message);
    await Until(()=>live.CurrentReading(true) is {Line:"sf01_005",CanReplace:true},"previewLine");
    var problem=live.TryDisplayText(live.CurrentReading(true)!,"창밖의 바다가 보인다.");
    Check(problem==null,problem);
    await Until(()=>live.CurrentReading() is {Edit:1,Message:var msg} && msg.Contains("반영됨"),"replaceText");
    var seek=live.PreviewLine(root,"sf01_005",600000);
    Check(seek.Ok,seek.Message);
    await Until(()=>live.CurrentReading() is {Line:"sf01_005",CanReplace:false,Edit:0},"seek");
    Console.WriteLine("Launcher studioHome / previewLine / replaceText / seek OK");
}
finally
{
    live.OwnedGame(root)?.RequestClose();
    await Until(()=>live.InspectGame(root)==launcher::Kl.Core.GameState.Closed,"Player exit");
    live.ObservePlayer(false);
}
if (args.Length>1)
{
    var export=temp.CreateSubdirectory("export");
    File.Copy(args[1],Path.Combine(export.FullName,"KedStart.exe"));
    var check=live.ReviewDistribution(root);
    var review=check.Review ?? throw new InvalidDataException(check.Problem);
    var zip=live.ExportDistribution(review.ConfirmTerms(),paths.Root,"YuzuTest");
    Check(zip.File!=null,zip.Problem);
    using var release=ZipFile.OpenRead(zip.File!);
    foreach(var required in new[]{"game/archive.json","game/ending.json","game/script/index.json","ked-project.json"})
        Check(release.Entries.Any(e=>e.FullName.EndsWith("/"+required)),"Distribution missing "+required);
    Check(!release.Entries.Any(e=>e.FullName.Contains("/story/") || e.FullName.Contains("/.ked/")),"Private data in release");
    Console.WriteLine("Distribution verified "+zip.File);
}
Console.WriteLine("YUZU_SMOKE_OK");
