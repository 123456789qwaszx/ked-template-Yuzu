"""Build Yuzu in a new output folder. The runtime provides inventory and project validation."""
import argparse
import copy
import os
from pathlib import Path
import shutil
import subprocess
import sys
import zipfile

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root.parent / "ked-presentation-runtime/scripts"))
import template_bundle as kit

policy = kit.read(root/"template.json")
name, version = policy["templateId"], policy["version"]
sample = root/"sample-project"


def compile_player(unity, target, qa):
    target.mkdir(parents=True)
    log = target.with_suffix(".log")
    subprocess.run([unity, "-batchmode", "-nographics", "-quit", "-projectPath", root,
                    "-executeMethod", "YuzuBuild.Windows", "-logFile", log],
                   env=dict(os.environ, KED_BUILD_STAGE=str(target), KED_YUZU_CHECK="1" if qa else "0"),
                   check=True, timeout=3600)
    kit.check("YUZU_BUILD_OK "+version in log.read_text(encoding="utf-8"), "Unity build failed")


def sources():
    settings = (root/"ProjectSettings/ProjectSettings.asset").read_text(encoding="utf-8")
    kit.check("  bundleVersion: "+version+"\n" in settings, "Version mismatch")
    kit.check(kit.read(sample/"game/template-assets.json")["templateId"]==name, "Template ID mismatch")
    kit.validate_script(sample,policy["features"])
    files = kit.project_files(root,"sample-project")
    kit.verify_receipts(sample,sample,files)
    for path in ("story/project.vnproject.json", "game/template-assets.json", "game/archive.json", "game/ending.json"):
        kit.check(path in files, "Missing "+path)
    return files


def stage(output, build, captures, files):
    kit.check((captures/"passed.txt").exists(), "Capture verification must complete")
    kit.check(not (build/"dialogue-qa.png").exists(), "Use a release Player")
    stage = output/"template"
    player = stage/"Player"
    for relative in kit.runtime_files(build):
        if relative.lower().endswith((".pdb",".log",".mdb",".sym")) or any(
                part.lower().endswith(("_donotship","_butdontshipitwithyourgame")) for part in Path(relative).parts):
            continue
        dest = player/relative
        dest.parent.mkdir(exist_ok=True,parents=True)
        shutil.copyfile(build/relative,dest)
    licenses = player/"Licenses"
    licenses.mkdir()
    for src, dest in [
        ("Classic/UI/Fonts/OFL.txt","NotoSansKR-OFL.txt"),
        ("TextMesh Pro/Fonts/LiberationSans - OFL.txt","LiberationSans-OFL.txt"),
        ("TextMesh Pro/Sprites/EmojiOne Attribution.txt","EmojiOne-Attribution.txt")
    ]:
        shutil.copyfile(root/"Assets"/src,licenses/dest)
    (player/"Notices.txt").write_text("KED Yuzu "+version+" · 여름 주파수 · KED\nNoto Sans KR, Liberation Sans · SIL OFL 1.1\nSee Licenses for font and emoji notices.\n",encoding="utf-8")
    kit.copy_sample(sample,stage/"sample-project",files)
    shutil.copytree(stage/"sample-project",stage/"Starter")
    editor = stage/"Editor"
    editor.mkdir()
    shutil.copyfile(root/"Editor/dialogue.json",editor/"dialogue.json")
    for src,dest in [("dialogue","dialogue_box"),("nameplate","speaker_nameplate")]:
        shutil.copyfile(root/f"Assets/Classic/UI/Common/Summer/Sprites/{src}.png",editor/(dest+".png"))
    feed = output/"template-feed"/name
    folder = feed/("v"+version)
    folder.mkdir(parents=True)
    catalog = copy.deepcopy(policy["catalog"])
    for target in [editor,feed]:
        (target/"screenshots").mkdir()
    for shot in catalog["screenshots"]:
        base = Path(shot["path"]).name
        kit.check((captures/base).stat().st_size<=8*1024**2, "Oversize screenshot")
        shot["path"]="screenshots/"+base
        for target in [editor,feed]:
            shutil.copyfile(captures/base,target/shot["path"])
    kit.write(feed/"catalog.json",catalog)
    kit.write(stage/kit.INVENTORY,dict(**policy,files=kit.records(stage)))
    archive=folder/f"{name}-v{version}-win-x64.zip"
    with zipfile.ZipFile(archive,"x",zipfile.ZIP_DEFLATED,compresslevel=5) as z:
        for path in kit.files(stage):
            z.write(stage/path,path)
    kit.write(folder/"release.json",dict(format="ked-release/1",tool=name,name="Yuzu",version=version,
        packages={"win-x64":dict(asset=archive.name,run=policy["executable"],sha256=kit.digest(archive),size=archive.stat().st_size)}))
    (folder/"ked-template.sha256").write_text(kit.digest(stage/kit.INVENTORY)+"\n",encoding="ascii")
    print(archive,flush=True)


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--unity",type=Path,default=Path("C:/Program Files/Unity/Hub/Editor/6000.3.16f1/Editor/Unity.exe"))
    parser.add_argument("--output",type=Path,default=root/"Builds"/version)
    parser.add_argument("--check",action="store_true")
    parser.add_argument("--captures",type=Path,help="Reuse an existing verified capture directory")
    args=parser.parse_args()
    sources()
    if args.check:
        print("YUZU_SOURCES_OK")
        return
    output=args.output.resolve()
    output.mkdir(exist_ok=False,parents=True)
    captures=args.captures
    if not captures:
        compile_player(args.unity,output/"check",True)
        subprocess.run([sys.executable,"-X","utf8",root/"scripts/verify-player.py",output/"check",output/"qa","--capture"],check=True)
        captures=output/"qa/captures"
    build=output/"windows"
    compile_player(args.unity,build,False)
    stage(output,build,captures,sources())


if __name__=="__main__":
    main()
