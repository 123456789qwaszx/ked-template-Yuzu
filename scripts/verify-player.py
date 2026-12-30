"""Run against disposable copies only. Uses the Studio protocol probe from the pinned runtime."""
import sys
from pathlib import Path
import shutil
import argparse

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root.parent/"ked-presentation-runtime/scripts"))
import template_bundle as bundle

parser = argparse.ArgumentParser()
parser.add_argument("player",type=Path)
parser.add_argument("work",type=Path)
parser.add_argument("--capture",action="store_true")
args = parser.parse_args()
args.work.mkdir(parents=True,exist_ok=False)
sample = root/"sample-project"
policy = bundle.read(root/"template.json")
if args.capture:
    images = args.work/"captures"
    images.mkdir()
    shutil.copyfile(root/"Assets/Classic/UI/Screens/Play/Sprites/choice_normal.png",args.player/"dialogue-qa.png")
    project = args.work/"검수"
    bundle.materialize(sample,project,policy,"a"*64)
    # Exercise the real voice resolver in the disposable QA copy, even for an unvoiced starter.
    booth = project/"game/script/summer_frequency_01_booth.yarn"
    script = booth.read_text(encoding="utf-8")
    if " voice " not in script.split("#line:sf01_001")[0]:
        script = script.replace("<<at in bgm shore 0.8s>>", "<<at in bgm shore 0.8s>>\n<<at start voice tune>>", 1)
        booth.write_text(script,encoding="utf-8",newline="\n")
    bundle.launch(args.player,project,policy,args.work/"capture.log",capture=images)
else:
    for name in ("studio","release","reject"):
        project = args.work/name
        bundle.materialize(sample,project,policy,"b"*64,distribution=name!="studio")
        bundle.launch(args.player,project,policy,args.work/(name+".log"),studio=name=="studio",expect_rejection=name=="reject")
print("YUZU_PLAYER_OK")
