"""Record status relative to restored PR 24. The CSV deliberately does not list itself."""
import subprocess
from pathlib import Path
import csv

root=Path(__file__).resolve().parents[1]
target='Documentation/Audit/CHANGED_FILES.csv'
base='171245c'


def why(path):
    if path.startswith('Assets/Online'):return 'Independent session and lobby contracts, offline notice and tests'
    if path.startswith('Assets/Resources/Audio'):return 'Variant bank for footsteps, gear or casing effects'
    if path.startswith('Assets/Resources/Art/Marks'):return 'Shared geometric interface symbols'
    if path.startswith('Assets/Resources/Art/'):return 'Cinematic title and online location art'
    if path.startswith('Assets/Resources/Models/'):return 'Baked UV and normal streams, rig clips or new set dressing'
    if path.startswith('Assets/Resources/Textures'):return 'Albedo, normal or packed surface inputs, particle art'
    if path.startswith('Assets/Resources/'):return 'Layout and rendering assets'
    if path.startswith('Assets/Scenes'):return 'Title scene reference to Aftermath'
    if path.startswith('Assets/Scripts'):return 'Native runtime: '+path.split('/')[2]
    if path.startswith('Assets/Tests'):return 'Native integration and boundary tests'
    if path.startswith('Assets/Editor'):return 'Native build version alignment'
    if path.startswith('FieldPlayer/android'):return 'Separate Field package and ephemeral signing'
    if path.startswith('FieldPlayer/src/online'):return 'Unavailable status and future API types'
    if path.startswith('FieldPlayer/src/game'):return 'Field simulation, controls, persistence, presentation and audio'
    if path.startswith('FieldPlayer/src/'):return 'Field HUD and interactive presentation'
    if path.startswith('FieldPlayer/tests'):return 'Runnable field verification'
    if path.startswith('FieldPlayer/'):return 'Field dependency pin or packaging'
    if path.startswith('Documentation/'):return 'Technical report, inventory, build documentation or evidence'
    if path.startswith('scripts/'):return 'Asset tooling, validation or packaging'
    if path.startswith('Recovery/'):return 'Verified normalized original before refit'
    return 'Project layout, readme or CI'


def changes(ref,folder):
    data=subprocess.check_output(['git','diff','--no-renames','--name-status','-z',ref,'--',*folder],cwd=root).decode().strip('\0').split('\0')
    return list(zip(data[::2],data[1::2]))


with (root/target).open('w',encoding='utf8',newline='') as f:
    out=csv.writer(f,lineterminator='\n');out.writerow(['Status','File','Purpose','Compared to'])
    for status,name in changes(base,['Assets','Packages','ProjectSettings','FieldPlayer','scripts','Documentation','Recovery','.github','README.md','.gitignore']):
        if name==target:continue
        if name.startswith('.github/workflows/') and 'zip' in name or name.startswith('.github/workflows/import-'):
            detail='Retired original import action, preserved under Documentation/Audit'
        else:detail=why(name)
        out.writerow([status,name,detail,'171245c restored inventory'])
    for status,name in changes('0186abd',['Assets','Packages','ProjectSettings']):
        if status=='A' and (name.endswith(('.prefab','.unity','.asset')) or name.startswith('ProjectSettings')):
            out.writerow(['Integrated',name,'Restored from PR 24 project tree, not newly authored','0186abd upstream main root'])
print('Recorded tracked changes in',target)