"""Parse every executable inline script before spending time on browser QA."""
from html.parser import HTMLParser
from pathlib import Path
import subprocess
import tempfile

class Scripts(HTMLParser):
    def __init__(self):
        super().__init__(convert_charrefs=False)
        self.active = None
        self.scripts = []
    def handle_starttag(self, tag, attrs):
        a = dict(attrs)
        if tag == 'script' and 'src' not in a and a.get('type','') in ('','text/javascript','application/javascript','module'):
            self.active = [a.get('id',f'inline-{len(self.scripts)+1}'), a.get('type') == 'module', []]
    def handle_data(self, data):
        if self.active is not None:
            self.active[2].append(data)
    def handle_endtag(self, tag):
        if tag == 'script' and self.active is not None:
            self.scripts.append(self.active)
            self.active = None

root = Path(__file__).resolve().parent
for file in ('OVERSTACK.html','baseline.html','Component_Lab_4.67.html'):
    parser = Scripts()
    parser.feed((root / file).read_text(encoding='utf-8'))
    if not parser.scripts:
        raise SystemExit(f'{file}: no scripts found')
    for name, module, chunks in parser.scripts:
        with tempfile.NamedTemporaryFile(suffix='.mjs' if module else '.js', mode='w', encoding='utf-8') as tmp:
            tmp.write(''.join(chunks))
            tmp.flush()
            print(f'Checking {file}: {name}', flush=True)
            subprocess.run(['node','--check',tmp.name],check=True)
            subprocess.run(['node','--expose-internals',str(root/'canvas_arity_check.cjs'),tmp.name,'module' if module else 'script'],check=True)
