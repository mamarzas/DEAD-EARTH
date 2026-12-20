"""Resolve bundled core packages from the exact editor before first import on a build host."""
import json
import sys
from pathlib import Path

path = Path(__file__).resolve().parents[1] / 'Packages' / 'manifest.json'
core = Path(sys.argv[1]) / 'Resources' / 'PackageManager' / 'BuiltInPackages'
manifest = json.loads(path.read_text())
for name in list(manifest['dependencies']):
    definition = core / name / 'package.json'
    if definition.exists():
        version = json.loads(definition.read_text())['version']
        print(name, version)
        manifest['dependencies'][name] = version
    elif not name.startswith('com.unity.modules.'):
        raise SystemExit('No bundled package found: ' + str(definition))
path.write_text(json.dumps(manifest, indent=2) + '\n')