"""Build the native Windows x64 package on Linux with GCC, LLVM 19 and GNU binutils."""
import os, subprocess as sp, struct, pathlib, tempfile, hashlib, shutil
from coff import assemble
P=pathlib.Path
root=P(__file__).resolve().parent
src=root.parent
def run(*cmd):sp.run(cmd,check=True)
libraries={
 'KERNEL32':'ExitProcess CreateDirectoryW RemoveDirectoryW GetFileAttributesW GetModuleFileNameW GetCommandLineW lstrcmpiW CreateFileW WriteFile CloseHandle DeleteFileW MoveFileExW GetTempPathW GetTempFileNameW',
 'SHELL32':'SHGetFolderPathW ShellExecuteW CommandLineToArgvW',
 'USER32':'MessageBoxW',
 'OLE32':'CoInitialize CoUninitialize CoCreateInstance',
 'SHLWAPI':'UrlCreateFromPathW',
 'ADVAPI32':'RegCreateKeyExW RegSetValueExW RegCloseKey RegDeleteKeyW'}
def imports():
 assemble('.text\n.globl stub\nstub:\n ret\n','stub.obj')
 for dll,names in libraries.items():
  P('api.def').write_text('LIBRARY '+dll+'.dll\nEXPORTS\n'+''.join(name+'=stub\n' for name in names.split()))
  run('ld','-mi386pep','--dll','--no-insert-timestamp','-e','stub','--out-implib',dll+'.a','stub.obj','api.def','-o',dll+'.dll')
def resources():
 raw=(src/'KhoScan.ico').read_bytes()
 count=struct.unpack_from('<H',raw,4)[0]
 group=bytearray(raw[:6]); icons={}
 for j in range(count):
  pos=6+16*j
  length,off=struct.unpack_from('<II',raw,pos+8)
  group.extend(raw[pos:pos+12]+struct.pack('<H',j+1))
  icons[j+1]=raw[off:off+length]
 manifest=b'''<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<assembly xmlns="urn:schemas-microsoft-com:asm.v1" manifestVersion="1.0">
<assemblyIdentity name="KhoScan.Desktop" processorArchitecture="amd64" version="1.0.0.0" type="win32"/>
<trustInfo xmlns="urn:schemas-microsoft-com:asm.v3"><security><requestedPrivileges>
<requestedExecutionLevel level="asInvoker" uiAccess="false"/>
</requestedPrivileges></security></trustInfo>
<compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1"><application>
<supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/>
</application></compatibility></assembly>'''
 groups={3:icons,14:{1:group},24:{1:manifest}}
 items=[(g,i,data) for g in groups for i,data in groups[g].items()]
 names=list(groups)
 pos=16+8*len(groups)
 head=lambda n:struct.pack('<IIIHH',0,0,0,0,n)
 r=bytearray(head(len(groups)))
 for g in names:
  r.extend(struct.pack('<II',g,pos|0x80000000));pos+=16+8*len(groups[g])
 for g in names:
  r.extend(head(len(groups[g])))
  for i in groups[g]:
   r.extend(struct.pack('<II',i,pos|0x80000000));pos+=24
 for g,i,data in items:
  r.extend(head(1)+struct.pack('<II',1033,pos));pos+=16
 assert len(r)+16*len(items)==pos
 P('dirs').write_bytes(r)
 asm='.section .rsrc,"dr"\n.incbin "dirs"\n'
 for j,(_,_,data) in enumerate(items):
  asm+=f'.rva resource{j}\n.long {len(data)},0,0\n'
 for j,(_,_,data) in enumerate(items):
  P('res'+str(j)).write_bytes(data)
  asm+=f'.balign 4\nresource{j}:\n.incbin "res{j}"\n'
 assemble(asm,'resources.obj')
def compile_exe(setup):
 args=['gcc','-S','-Os','-fshort-wchar','-mabi=ms','-mno-red-zone','-fno-ident','-fno-stack-protector','-fno-asynchronous-unwind-tables','-fno-unwind-tables','-ffreestanding','-fno-builtin','-o','app.s']
 if setup:args.append('-DSETUP')
 run(*args,str(root/'native.c'))
 asm=P('app.s').read_text()+'\n.section .rdata,"dr"\n.balign 8\n.quad mainCRTStartup\n'
 if setup:asm+='.balign 8\npage:\n.incbin "KhoScan.html"\npageEnd:\n.balign 8\nlauncher:\n.incbin "KhoScan.exe"\nlauncherEnd:\n'
 assemble(asm,'app.obj')
 run('ld','-mi386pep','--no-insert-timestamp','--subsystem','windows:6.0','--dynamicbase','--nxcompat','--high-entropy-va','-e','mainCRTStartup','-s','-o','KhoScan-Setup.exe' if setup else 'KhoScan.exe','app.obj','resources.obj',*[n+'.a' for n in libraries])
if __name__=='__main__':
 with tempfile.TemporaryDirectory() as d:
  os.chdir(d)
  shutil.copy(src/'KhoScan.html','.')
  imports();resources();compile_exe(False);compile_exe(True)
  for name in ['KhoScan.exe','KhoScan-Setup.exe']:
   shutil.copy(name,src/name)
   print(name,hashlib.sha256(P(name).read_bytes()).hexdigest())
  os.chdir(root)
