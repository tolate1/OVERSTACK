"""Capture the sealed browser reference with the native entry fixture seed.

The harness belongs to the migration branch. It never writes to the original
source checkout, alters gameplay files, or counts an unmatched image as parity.
"""
import argparse
import base64
import functools
import hashlib
import json
from pathlib import Path
import subprocess
import threading
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer

from playwright.sync_api import sync_playwright

SEALED = "838342490bbaffc9f954369a7e127081cc0262d9"
SEED = 12345

def decode_canvas(data, path):
    path.write_bytes(base64.b64decode(data.split(",", 1)[1]))

def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--out", type=Path, required=True)
    args = parser.parse_args()
    source = args.source.resolve()
    out = args.out.resolve()
    out.mkdir(parents=True, exist_ok=True)
    revision = subprocess.check_output(["git", "-C", str(source), "rev-parse", "HEAD"], text=True).strip()
    if revision != SEALED:
        raise RuntimeError(f"Expected sealed source {SEALED}, got {revision}")
    html = source / "OVERSTACK.html"
    if not html.is_file():
        raise FileNotFoundError(html)
    handler = functools.partial(SimpleHTTPRequestHandler, directory=str(source))
    server = ThreadingHTTPServer(("127.0.0.1", 0), handler)
    threading.Thread(target=server.serve_forever, daemon=True).start()
    errors = []
    report = {"reference_commit": revision, "assembled_sha256": hashlib.sha256(html.read_bytes()).hexdigest(),
              "seed": SEED, "captures": [], "visual_acceptance": False, "errors": errors}
    try:
        with sync_playwright() as pw:
            browser = pw.firefox.launch(timeout=30000)
            try:
                for width, height in [(320, 568), (390, 844)]:
                    context = browser.new_context(viewport={"width": width, "height": height}, device_scale_factor=1)
                    page = context.new_page()
                    page.on("pageerror", lambda error: errors.append(str(error)))
                    page.goto(f"http://127.0.0.1:{server.server_port}/OVERSTACK.html", wait_until="load", timeout=45000)
                    page.wait_for_function("window.__test && window.salvage507 && dnaGrounds.every(i=>i.complete&&i.naturalWidth) && Object.values(renderedActors).every(i=>i.complete&&i.naturalWidth)", timeout=30000)
                    page.evaluate("document.fonts.ready")
                    page.wait_for_timeout(200)
                    # Direct non-debug reset uses real 5.08 salvage and a fixed
                    # seed. Freeze simulation only AFTER entering the room.
                    state = page.evaluate("""seed => {
                      debug=false; selectedHero='scout'; reset(seed);
                      if (!S.salvage507?.crate) throw Error('Sealed salvage mode missing');
                      const savedTick=tick; tick=()=>{};
                      window.qaReleaseTick=()=>{tick=savedTick};
                      hud(); draw();
                      return {room:S.room,phase:S.phase,hero:S.hero,x:S.x,y:S.y,hp:S.hp,
                        elapsed:S.time,activeTime:S.activeTime,
                        enemies:S.enemies.map(e=>({kind:e.kind,x:e.x,y:e.y,hp:e.hp})),
                        reserve:[...S.encounter.reserve],
                        crate:{id:S.salvage507.crate.id,family:S.salvage507.crate.family,x:S.salvage507.crate.x,y:S.salvage507.crate.y},
                        rng:[spawnState,combatState,lootState],
                        canvas:{width:cv.width,height:cv.height},png:cv.toDataURL()};
                    }""", SEED)
                    assert state["room"] == 1 and state["phase"] == "active" and state["hero"] == "scout", state
                    assert (state["x"], state["y"]) == (180, 350), state
                    assert [(e["kind"],e["x"],e["y"]) for e in state["enemies"]] == [
                        ("dart",180,188),("mite",77,237),("mite",283,236)], state
                    assert state["reserve"] == ["ram","mite","mite"], state
                    assert state["elapsed"] == 0, state
                    decode_canvas(state.pop("png"), out / f"reference-entry-canvas-{width}.png")
                    page.screenshot(path=str(out / f"reference-entry-{width}.png"), timeout=20000)
                    # Controlled clearance for preview only; not a natural win.
                    # Record live state before and after the original preview.
                    preview = page.evaluate("""() => {
                      S.enemies=[]; S.encounter.reserve=[]; clear(); take(S.offered[0]);
                      if(S.phase!=='exit') throw Error('Expected cleared sector');
                      const before=JSON.stringify(S), rng=[spawnState,combatState,lootState];
                      const image=feedPreview();
                      if(!image)throw Error('Missing original next-sector preview');
                      positionFeed(-game.clientHeight);
                      const unchanged=JSON.stringify(S)===before&&JSON.stringify(rng)===JSON.stringify([spawnState,combatState,lootState]);
                      return {room:S.room,next:nextBattleRoom(),unchanged,png:image.toDataURL()};
                    }""")
                    assert preview["room"] == 1 and preview["next"] == 2 and preview["unchanged"], preview
                    decode_canvas(preview.pop("png"), out / f"reference-feed-canvas-{width}.png")
                    page.screenshot(path=str(out / f"reference-feed-full-{width}.png"), timeout=20000)
                    page.evaluate("stopFeedMotion();window.qaReleaseTick?.()")
                    report["captures"].append({"viewport":[width,height], "entry":state,"preview":preview})
                    context.close()
                assert not errors, errors
            finally:
                browser.close()
    finally:
        server.shutdown()
        (out / "matched-reference.json").write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding="utf-8")
    print("G1_REFERENCE_ENTRY_OK seed=12345 viewports=2 frozen_source=true preview_rng=true")

if __name__ == "__main__":
    main()
