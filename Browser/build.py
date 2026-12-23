"""Package the WebGL companion with the original PNGs for offline play."""
from pathlib import Path
import base64, json

root = Path(__file__).resolve().parent.parent
out = root / 'Build/WebGL'
out.mkdir(parents=True, exist_ok=True)
images = sorted((root / 'Assets/UI/Resources').glob('*.png'))
urls = ['data:image/png;base64,' + base64.b64encode(p.read_bytes()).decode() for p in images]
template = (root / 'Browser/game.html').read_text(encoding='utf8')
script = (root / 'Browser/game.js').read_text(encoding='utf8')
(out / 'index.html').write_text(template.replace('/*GAME*/', script).replace('/*ART*/', json.dumps(urls)), encoding='utf8')
