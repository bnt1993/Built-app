from ctypes import *
import re,sys,pathlib as pl
lib=CDLL("libLLVM-19.so")
def call(name,restype,*argtypes):
 f=getattr(lib,"LLVM"+name);f.restype=restype;f.argtypes=argtypes;return f
ptr=c_void_p;string=c_char_p
for x in ['TargetInfo','Target','TargetMC','AsmPrinter','AsmParser']:call("InitializeX86"+x,None)()
triple=b'x86_64-pc-windows-msvc'
target=ptr();error=string()
assert not call('GetTargetFromTriple',c_int,string,POINTER(ptr),POINTER(string))(triple,byref(target),byref(error))
tm=call('CreateTargetMachine',ptr,ptr,string,string,string,c_int,c_int,c_int)(target,triple,b'x86-64',b'',2,0,0)
def assemble(input,output):
 a=re.sub(r'^\s*\.(?:type|size|file|ident|section\s+\.note|hidden|local)\b.*$', '',input,flags=re.M)
 a=re.sub(r'\.section\s+\.rodata.*',r'.section .rdata,"dr"',a).replace('@PLT','').replace('.string\t','.asciz\t')
 a=re.sub(r'\.comm\s+([^,]+),(\d+),(\d+)',lambda m:f'.lcomm {m[1]}, {m[2]}, {m[3]}',a)
 m=call('ModuleCreateWithName',ptr,string)(b'KhoScan')
 call('SetTarget',None,ptr,string)(m,triple)
 s=a.encode()
 call('SetModuleInlineAsm2',None,ptr,string,c_size_t)(m,s,len(s))
 if call('TargetMachineEmitToFile',c_int,ptr,ptr,string,c_int,POINTER(string))(tm,m,output.encode(),1,byref(error)):raise Exception(error.value)
if __name__=='__main__':assemble(pl.Path(sys.argv[1]).read_text(),sys.argv[2])
