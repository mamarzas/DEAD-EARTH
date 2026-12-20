"""Allocate stable import IDs for new source assets. Never change an existing GUID."""
from pathlib import Path
import re
import uuid

ROOT = Path(__file__).resolve().parents[1]


def guid(relative):
    meta = ROOT / (str(relative) + '.meta')
    if meta.is_file():
        return re.search(r'^guid: (\w+)', meta.read_text(), re.M).group(1)
    return uuid.uuid5(uuid.NAMESPACE_URL, 'mamarzas/DEAD-EARTH/' + str(relative)).hex


def importer(path):
    if path.is_dir():
        return 'folderAsset: yes\nDefaultImporter:'
    if path.suffix == '.cs':
        return 'MonoImporter:\n  serializedVersion: 2\n  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}'
    if path.suffix in ['.jpg', '.png']:
        detail='Textures' in path.parts and path.stem!='Sparks'
        numeric=path.stem.endswith(('N','ORM')) or path.stem in ('Fibre','Grit','Roughness')
        return f'''TextureImporter:
  serializedVersion: 13
  mipmaps:
    enableMipMap: {int(detail)}
    sRGBTexture: {int(not numeric)}
  maxTextureSize: {1024 if detail else 2048}
  nPOTScale: 0
  alphaIsTransparency: {int(not detail)}
  textureType: 0
  textureSettings:
    serializedVersion: 2
    filterMode: {2 if detail else 1}
    aniso: {2 if detail else 1}
    wrapU: {0 if detail else 1}
    wrapV: {0 if detail else 1}
  platformSettings:
  - serializedVersion: 3
    buildTarget: Android
    maxTextureSize: {1024 if detail else 2048}
    textureFormat: -1
    textureCompression: 1
    compressionQuality: 70
    overridden: 1'''
    if path.suffix in ['.ogg', '.wav']:
        stream = 'Music' in path.parts or 'Ambience' in path.parts
        return f'''AudioImporter:
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: {2 if stream else 1}
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 0.65
    conversionMode: 0
    preloadAudioData: {0 if stream else 1}
  forceToMono: {0 if stream else 1}
  loadInBackground: 1'''
    return {'.asmdef': 'AssemblyDefinitionImporter:', '.json': 'TextScriptImporter:',
            '.bytes': 'TextScriptImporter:', '.shader': 'ShaderImporter:', '.ttf': 'TrueTypeFontImporter:',
            '.asset': 'NativeFormatImporter:\n  mainObjectFileID: 11400000',
            '.prefab': 'PrefabImporter:'}.get(path.suffix, 'DefaultImporter:')


def generate():
    seen = set()
    for path in sorted((ROOT / 'Assets').rglob('*')):
        if path.suffix == '.meta' or path.name.startswith('.'):
            continue
        key = guid(path.relative_to(ROOT))
        if key in seen:
            raise ValueError('Duplicate GUID: ' + str(path))
        seen.add(key)
        meta = Path(str(path) + '.meta')
        if not meta.exists():
            meta.write_text(f'''fileFormatVersion: 2
guid: {key}
{importer(path)}
  externalObjects: {{}}
  userData:
  assetBundleName:
  assetBundleVariant:
''')
    print(f'{len(seen)} import identifiers checked')


if __name__ == '__main__':
    generate()