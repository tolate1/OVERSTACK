from pathlib import Path
import hashlib, json
root = Path(__file__).resolve().parent
manifest = json.loads((root / 'source-parts/manifest.json').read_text(encoding='utf-8'))
for name, spec in manifest.items():
    data = b''.join((root / part).read_bytes() for part in spec['parts'])
    digest = hashlib.sha256(data).hexdigest()
    if digest != spec['sha256']:
        raise SystemExit(f'{name}: SHA-256 mismatch: {digest}')
    (root / name).write_bytes(data)
    print(f'{name}: {len(data)} bytes; SHA-256 {digest} verified')
