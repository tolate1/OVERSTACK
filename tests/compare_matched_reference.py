"""Compare exact-entry state and screenshot pixels across downloaded CI zips.

No automatic artistic pass threshold is assigned. Scaling to the same viewport
is reported, not hidden. State mismatch fails; raster metrics are descriptive.
"""
import argparse
import io
import json
import math
from pathlib import Path
import zipfile
from PIL import Image, ImageChops, ImageStat

def compare_state(original, native):
    mismatch=[]
    def walk(a,b,path):
        if isinstance(a,dict):
            if not isinstance(b,dict):
                mismatch.append(path);return
            for key,val in a.items():
                if key=="canvas":continue
                if key not in b:mismatch.append(path+"."+key)
                else:walk(val,b[key],path+"."+key)
        elif isinstance(a,list):
            if not isinstance(b,list) or len(a)!=len(b):mismatch.append(path)
            else:
                for i,(x,y) in enumerate(zip(a,b)):walk(x,y,f"{path}[{i}]")
        elif isinstance(a,(float,int)) and isinstance(b,(float,int)):
            if not math.isclose(a,b,abs_tol=.001,rel_tol=0):mismatch.append(path)
        elif a!=b:mismatch.append(path)
    walk(original,native,"entry")
    return mismatch

def compare_frame(r,n,reference_name,native_name,out,label):
    original=Image.open(io.BytesIO(r.read(reference_name))).convert("RGB")
    native=Image.open(io.BytesIO(n.read(native_name))).convert("RGB")
    resized=original.resize(native.size,Image.Resampling.LANCZOS)
    diff=ImageChops.difference(resized,native)
    diff.save(out/(label+"-absolute-diff.png"))
    pair=Image.new("RGB",(native.width*2,native.height))
    pair.paste(resized,(0,0));pair.paste(native,(native.width,0));pair.save(out/(label+"-pair.png"))
    histogram=diff.convert("L").histogram()
    return {"reference_size":original.size,"native_size":native.size,"reference_resampling":"Lanczos",
            "mean_absolute_rgb_error":ImageStat.Stat(diff).mean,"luma_pixels_gt_16":sum(histogram[17:]),
            "pixel_count":native.width*native.height}

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--reference",type=Path,required=True)
    parser.add_argument("--native",type=Path,required=True)
    parser.add_argument("--out",type=Path,required=True)
    parser.add_argument("--allow-missing-native-state",action="store_true",help="Historical archives only; never use as a CI acceptance gate.")
    args=parser.parse_args();args.out.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(args.reference) as r,zipfile.ZipFile(args.native) as n:
        report=json.loads(r.read("matched-reference.json"))
        entry=next(c["entry"] for c in report["captures"] if c["viewport"]==[320,568])
        try:native=json.loads(n.read("captures/source_arena_entry.json"))
        except KeyError:
            if not args.allow_missing_native_state:raise
            native=None
        if native is not None:
            assert native["reference_commit"]==report["reference_commit"] and native["seed"]==report["seed"]
            mismatches=compare_state(entry,native)
        else:mismatches=None
        result={"reference_commit":report["reference_commit"],"seed":report["seed"],"state_mismatches":mismatches,
                "visual_acceptance":False,
                "entry":compare_frame(r,n,"reference-entry-320.png","captures/source_arena_entry.png",args.out,"entry"),
                "preview":compare_frame(r,n,"reference-feed-full-320.png","captures/source_feed_preview_full.png",args.out,"preview")}
        (args.out/"comparison.json").write_text(json.dumps(result,indent=2),encoding="utf-8")
        print(json.dumps(result,indent=2))
        if mismatches:raise SystemExit(1)

if __name__=="__main__":main()
