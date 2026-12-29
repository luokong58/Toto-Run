"""Pack an existing Unity x64 build into a per-user Windows Installer with WiX 3.14."""
import os, sys, subprocess, uuid, re, hashlib
from pathlib import Path
from xml.etree.ElementTree import Element, SubElement as add, ElementTree

ROOT=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'Tools'/'Art'))
from archive import binary, release
upgrade=uuid.UUID('f51fdfe3-e2be-49e9-86aa-aec216e95bbc')

def guid(name):
    return str(uuid.uuid5(upgrade,name)).upper()
def ident(prefix,relative):
    return prefix+hashlib.sha256(relative.encode('utf8')).hexdigest()[:26]

def write_wix(path,version):
    doc=Element('Wix',xmlns='http://schemas.microsoft.com/wix/2006/wi')
    product=add(doc,'Product',Id='*',Name='Toto 快跑',Manufacturer='TotoRunTeam',Language='2052',
                Codepage='936',Version=version,UpgradeCode=str(upgrade).upper())
    add(product,'Package',InstallerVersion='500',Compressed='yes',InstallScope='perUser',
        InstallPrivileges='limited',SummaryCodepage='936',Description='Toto 快跑 Windows x64')
    add(product,'MajorUpgrade',DowngradeErrorMessage='已安装较新的 Toto 快跑。')
    add(product,'MediaTemplate',EmbedCab='yes',CompressionLevel='high')
    add(product,'Icon',Id='Toto.ico',SourceFile=str(ROOT/'Builds/Win64/TotoRun.exe'))
    add(product,'Property',Id='ARPPRODUCTICON',Value='Toto.ico')
    add(product,'Property',Id='ARPURLINFOABOUT',Value='https://github.com/luokong58/Toto-Run')
    parent=add(product,'Directory',Id='TARGETDIR',Name='SourceDir')
    menu=add(parent,'Directory',Id='ProgramMenuFolder')
    local=add(parent,'Directory',Id='LocalAppDataFolder')
    folders={'':add(local,'Directory',Id='INSTALLDIR',Name='TotoRun')}
    feature=add(product,'Feature',Id='Game',Level='1',Title='Toto 快跑',Absent='disallow')
    groups={}
    def component(folder,key):
        cid=ident('C',key)
        elem=add(folder,'Component',Id=cid,Guid=guid(key),Win64='yes')
        add(elem,'RegistryValue',Root='HKCU',Key=r'Software\TotoRunTeam\TotoRun\Installer',
            Name=cid,Type='string',Value=version,KeyPath='yes')
        add(feature,'ComponentRef',Id=cid)
        return elem
    for p,relative in sorted(binary(),key=lambda r:r[1]):
        parts=relative.split('/')
        prefix=''
        for part in parts[:-1]:
            rel=(prefix+'/'+part).lstrip('/')
            if rel not in folders:folders[rel]=add(folders[prefix],'Directory',Id=ident('D',rel),Name=part)
            prefix=rel
        if prefix not in groups:
            groups[prefix]=component(folders[prefix],'directory/'+prefix)
        fid='TotoExe' if relative=='TotoRun.exe' else ident('F',relative)
        add(groups[prefix],'File',Id=fid,Name=parts[-1],Source=str(p))
    for prefix,elem in folders.items():
        c=groups.get(prefix)
        if c is None:c=component(elem,'directory/'+prefix)
        add(c,'RemoveFolder',Id=ident('R',prefix),On='uninstall')
    c=component(menu,'program-menu')
    add(c,'Shortcut',Id='StartToto',Name='Toto 快跑',Target='[INSTALLDIR]TotoRun.exe',WorkingDirectory='INSTALLDIR',Icon='Toto.ico')
    add(product,'Property',Id='WIXUI_INSTALLDIR',Value='INSTALLDIR')
    add(product,'UIRef',Id='WixUI_InstallDir')
    ui=add(product,'UI')
    for dialog,control,target,condition in [('WelcomeDlg','Next','InstallDirDlg','NOT Installed'),('InstallDirDlg','Back','WelcomeDlg','1')]:
        add(ui,'Publish',Dialog=dialog,Control=control,Event='NewDialog',Value=target,Order='10').text=condition
    ElementTree(doc).write(path,encoding='utf-8',xml_declaration=True)

if __name__=='__main__':
    version=re.search(r'(?m)^  bundleVersion: ([0-9.]+)',(ROOT/'ProjectSettings/ProjectSettings.asset').read_text('utf8'))[1]
    tools=Path(os.environ.get('WIX_BIN',ROOT/'Logs/Merge/WiX')).resolve()
    work=ROOT/'Logs/Merge/Installer'
    work.mkdir(exist_ok=True,parents=True)
    write_wix(work/'TotoRun.wxs',version)
    subprocess.run([tools/'candle.exe','-nologo','-arch','x64','TotoRun.wxs'],cwd=work,check=True)
    # Per-user only. The ALLUSERS warning doesn't apply to this package.
    subprocess.run([tools/'light.exe','-nologo','-ext','WixUIExtension','-cultures:zh-cn','-spdb','-sice:ICE91',
                    '-out',release/'TotoRun-Setup-x64.msi','TotoRun.wixobj'],cwd=work,check=True)
