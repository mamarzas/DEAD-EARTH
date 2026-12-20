"""Serialize scene entry points and their concrete data and prefab dependencies."""
from metadata import guid,generate,ROOT

assets=ROOT/'Assets'


def ref(path,fid):
    return '{fileID: %d, guid: %s, type: %d}'%(fid,guid('Assets/'+path),2 if path.endswith('.asset') else 3)


def write(path,text):
    dest=assets/path
    dest.parent.mkdir(parents=True,exist_ok=True)
    dest.write_text('\n'.join(line.rstrip() for line in text.split('\n')))


def component(name,script,properties,scene=False):
    yaml='''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1 &100100
GameObject:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  serializedVersion: 6
  m_Component:
  - component: {fileID: 400100}
  - component: {fileID: 1140100}
  m_Layer: 0
  m_Name: '''+name+'''
  m_TagString: Untagged
  m_IsActive: 1
--- !u!4 &400100
Transform:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 100100}
  serializedVersion: 2
  m_LocalRotation: {x: 0, y: 0, z: 0, w: 1}
  m_LocalPosition: {x: 0, y: 0, z: 0}
  m_LocalScale: {x: 1, y: 1, z: 1}
  m_Children: []
  m_Father: {fileID: 0}
--- !u!114 &1140100
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {fileID: 0}
  m_PrefabInstance: {fileID: 0}
  m_PrefabAsset: {fileID: 0}
  m_GameObject: {fileID: 100100}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: '''+ref('Scripts/'+script+'.cs',11500000)+'''
  m_Name:
  m_EditorClassIdentifier:
'''
    yaml+=''.join('  '+key+': '+value+'\n' for key,value in properties.items())
    if scene:
        yaml+='''--- !u!1660057539 &9223372036854775807
SceneRoots:
  m_ObjectHideFlags: 0
  m_Roots:
  - {fileID: 400100}
'''
    return yaml


def rebuild():
    fields={'communications':ref('Resources/Comms.json',4900000)}
    menu=dict(fields,keyArt=ref('Resources/Art/Aftermath.jpg',2800000),wordmark=ref('Resources/Art/DeadEarth.png',2800000))
    fields['layout']=ref('Resources/Landing.json',4900000)
    for name in ['Ajax','Sentry','Warden']:
        folder='Player' if name=='Ajax' else 'Enemies'
        path=f'Prefabs/{folder}/{name}.prefab'
        write(path,component(name,'Characters/FieldActor',dict(modelName=name,rifle=ref('Resources/Weapons/AR4.asset',11400000),sidearm=ref('Resources/Weapons/K9.asset',11400000))))
        fields[name.lower()]=ref(path,1140100)
    for name,line in [('coastal','tape'),('perimeter','dlg.trace.01')]:
        path='Data/Evidence/'+name+'.asset'
        write(path,'''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!114 &11400000
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_Script: '''+ref('Scripts/Story/EchoTraceDefinition.cs',11500000)+f'''
  m_Name: {name}
  traceId: trace.{name}
  titleKey: trace.{name}
  transcriptKey: {line}
  discoverPromptKey: interaction.echo.discover
  replayPromptKey: interaction.echo.replay
  audioFragment: '''+ref('Resources/Audio/Voice/'+line+'.ogg',8300000)+'\n')
        fields[name]=ref(path,11400000)
    write('Scenes/MainMenu.unity',component('Title','UI/TitleConsole',menu,True))
    write('Scenes/Chapter01.unity',component('Red Bay','Story/QuietLanding',fields,True))
    config='''%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!1045 &1
EditorBuildSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 2
  m_Scenes:
'''
    for scene in ['MainMenu','Chapter01']:
        path='Assets/Scenes/'+scene+'.unity'
        config+=f'  - enabled: 1\n    path: {path}\n    guid: {guid(path)}\n'
    (ROOT/'ProjectSettings/EditorBuildSettings.asset').write_text(config+'  m_configObjects: {}\n')
    generate()


if __name__=='__main__':rebuild()