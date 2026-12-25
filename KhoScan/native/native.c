// KhoScan standalone, per-user Windows x64 setup and launcher.
// No runtime downloads. Build using the adjacent build.py.
typedef unsigned short W;
typedef unsigned int U;
typedef unsigned long long Size;
typedef void *Handle;
typedef struct {U a; unsigned short b,c; unsigned char d[8];} Id;
typedef int (*Method)(void*,...);
typedef struct {Method *fn;} Object;

extern void ExitProcess(U);
extern int MessageBoxW(Handle,const W*,const W*,U);
extern int SHGetFolderPathW(Handle,int,Handle,U,W*);
extern int CreateDirectoryW(const W*,Handle);
extern int RemoveDirectoryW(const W*);
extern U GetFileAttributesW(const W*);
extern U GetModuleFileNameW(Handle,W*,U);
extern W *GetCommandLineW(void);
extern W **CommandLineToArgvW(const W*,int*);
extern int lstrcmpiW(const W*,const W*);
extern Handle CreateFileW(const W*,U,U,Handle,U,U,Handle);
extern int WriteFile(Handle,const void*,U,U*,Handle);
extern int CloseHandle(Handle);
extern int DeleteFileW(const W*);
extern int MoveFileExW(const W*,const W*,U);
extern U GetTempPathW(U,W*);
extern U GetTempFileNameW(const W*,const W*,U,W*);
extern int CoInitialize(Handle);
extern void CoUninitialize(void);
extern int CoCreateInstance(const Id*,Handle,U,const Id*,Object**);
extern int UrlCreateFromPathW(const W*,W*,U*,U);
extern Size ShellExecuteW(Handle,const W*,const W*,const W*,const W*,int);
extern int RegCreateKeyExW(Handle,const W*,U,W*,U,U,Handle,Handle*,U*);
extern int RegSetValueExW(Handle,const W*,U,U,const void*,U);
extern int RegCloseKey(Handle);
extern int RegDeleteKeyW(Handle,const W*);
#define HKCU ((Handle)0xffffffff80000001ULL)
#define CAP 260
#define TITLE L"KhoScan 1.0"
#define KEY L"Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\KhoScan"
static W folder[CAP],app[CAP],html[CAP],desk[CAP],menu[CAP],tmp[CAP],scratch[CAP],browser[CAP],self[CAP],url[2048],params[2100];
static int length(const W* a){int i=0;while(a[i])i++;return i;}
static int join(W *out,U cap,const W *a,const W *b,const W *c){
 U i=0;
 const W *arr[]={a,b,c};
 for(int j=0;j<3;j++)for(const W *p=arr[j];*p;p++){
  if(i+1>=cap){out[0]=0;return 0;}
  out[i++]=*p;
 }
 out[i]=0;
 return 1;
}
static int exists(const W *path){return GetFileAttributesW(path)!=0xffffffffu;}
static int path(W *out,int csidl,const W *part){
 if(SHGetFolderPathW(0,csidl,0,0,scratch)!=0)return 0;
 return join(out,CAP,scratch,L"\\",part);
}
static int paths(void){
 return path(folder,28,L"KhoScan")&&join(html,CAP,folder,L"\\KhoScan.html",L"")
   &&join(app,CAP,folder,L"\\KhoScan.exe",L"")
   &&path(desk,16,L"KhoScan.lnk")&&path(menu,2,L"KhoScan.lnk");
}
static int findBrowser(void){
 for(int j=0;j<2;j++)for(int k=0;k<3;k++){
   if(path(browser,k==0?42:k==1?38:28,j?L"Google\\Chrome\\Application\\chrome.exe":L"Microsoft\\Edge\\Application\\msedge.exe")&&exists(browser))return 1;
 }
 return 0;
}
static int ask(const W *text){return MessageBoxW(0,text,TITLE,0x40024)==6;}
static int error(const W *text){MessageBoxW(0,text,TITLE,0x40010);return 1;}
static int launch(void){
 if(!findBrowser())return error(L"Cần có Microsoft Edge hoặc Google Chrome trên máy tính.");
 if(!exists(html))return error(L"Thiếu tệp KhoScan.html. Hãy chạy lại bộ cài.");
 U n=2048;
 if(UrlCreateFromPathW(html,url,&n,0)<0||!join(params,2100,L"--app=\"",url,L"\" --window-size=1280,880"))return error(L"Không tạo được đường dẫn tới ứng dụng.");
 if(ShellExecuteW(0,L"open",browser,params,folder,1)<=32)return error(L"Không thể mở trình duyệt. Hãy thử mở KhoScan.html trong thư mục cài đặt.");
 return 0;
}
#ifdef SETUP
extern const unsigned char page[],pageEnd[],launcher[],launcherEnd[];
static int writeAsset(const W *dst,const unsigned char *data,U size){
 if(!GetTempFileNameW(folder,L"khs",0,tmp))return 0;
 Handle h=CreateFileW(tmp,0x40000000,0,0,2,0x80,0);
 if(h==(Handle)-1){DeleteFileW(tmp);return 0;}
 U n=0;int ok=WriteFile(h,data,size,&n,0)&&n==size;
 if(!CloseHandle(h)||!ok||!MoveFileExW(tmp,dst,9)){DeleteFileW(tmp);return 0;}
 return 1;
}
static int linkTo(const W *name){
 static const Id cls={0x21401,0,0,{0xc0,0,0,0,0,0,0,0x46}};
 static const Id iid={0x214f9,0,0,{0xc0,0,0,0,0,0,0,0x46}};
 static const Id persist={0x10b,0,0,{0xc0,0,0,0,0,0,0,0x46}};
 Object *obj=0,*file=0;
 if(CoCreateInstance(&cls,0,1,&iid,&obj)<0)return 0;
 int ok=obj->fn[20](obj,app)>=0&&obj->fn[9](obj,folder)>=0&&obj->fn[0](obj,&persist,&file)>=0;
 if(ok){ok=file->fn[6](file,name,1)>=0;file->fn[2](file);}
 obj->fn[2](obj);
 return ok;
}
static int regstr(Handle key,const W *name,const W *value){
 return RegSetValueExW(key,name,0,1,value,(length(value)+1)*2)==0;
}
static int registerApp(void){
 Handle h;
 if(!join(params,2100,L"\"",app,L"\" /uninstall")||RegCreateKeyExW(HKCU,KEY,0,0,0,2,0,&h,0))return 0;
 int ok=regstr(h,L"DisplayName",L"KhoScan")&&regstr(h,L"DisplayVersion",L"1.0.0")&&regstr(h,L"DisplayIcon",app)&&regstr(h,L"InstallLocation",folder)&&regstr(h,L"UninstallString",params);
 RegCloseKey(h);return ok;
}
static int run(void){
 if(!findBrowser())return error(L"Hãy cài Microsoft Edge hoặc Google Chrome trước khi cài KhoScan.");
 if(!join(params,2100,L"Cài KhoScan cho tài khoản Windows hiện tại?\n\nThư mục cài đặt\n",folder,L"\n\nTạo lối tắt trên Desktop và trong Start. Nếu đã cài, hai tệp ứng dụng sẽ được cập nhật."))return 1;
 if(!ask(params))return 0;
 if(!CreateDirectoryW(folder,0)&&!exists(folder))return error(L"Không tạo được thư mục KhoScan.");
 if(!writeAsset(app,launcher,(U)(launcherEnd-launcher))||!writeAsset(html,page,(U)(pageEnd-page)))return error(L"Không thể ghi tệp ứng dụng. Đóng KhoScan và thử lại.");
 int ok=registerApp(),links=0;
 if(CoInitialize(0)>=0){int a=linkTo(menu),b=linkTo(desk);links=a&&b;CoUninitialize();}
 if(!ok||!links)MessageBoxW(0,L"Đã ghi tệp nhưng chưa tạo được đầy đủ lối tắt hoặc mục gỡ cài đặt. Mở %LOCALAPPDATA%\\KhoScan\\KhoScan.exe để sử dụng.",TITLE,0x40030);
 if(ask(L"Đã cài KhoScan. Mở ứng dụng ngay?"))return launch();
 return 0;
}
#else
static int removeApp(void){
 if(!ask(L"Gỡ KhoScan và xóa hai lối tắt? Các tệp Excel của bạn được giữ nguyên."))return 0;
 U n=GetModuleFileNameW(0,self,CAP);
 if(!n||n>=CAP||lstrcmpiW(app,self))return error(L"Hãy gỡ ứng dụng từ Settings > Apps.");
 n=GetTempPathW(CAP,scratch);
 if(!n||n>=CAP||!GetTempFileNameW(scratch,L"khs",0,tmp))return error(L"Không thể tạo tệp tạm để gỡ cài đặt.");
 if(!MoveFileExW(app,tmp,1)){DeleteFileW(tmp);return error(L"Không thể gỡ KhoScan. Hãy đóng ứng dụng và thử lại.");}
 DeleteFileW(tmp);
 if(exists(html)&&!DeleteFileW(html)){
  MoveFileExW(tmp,app,0);return error(L"Hãy đóng KhoScan rồi thử lại.");
 }
 DeleteFileW(menu);DeleteFileW(desk);RegDeleteKeyW(HKCU,KEY);RemoveDirectoryW(folder);
 MessageBoxW(0,L"Đã gỡ KhoScan.",TITLE,0x40040);return 0;
}
static int run(void){
 int n=0; W **argv=CommandLineToArgvW(GetCommandLineW(),&n);
 if(argv&&n==2&&!lstrcmpiW(argv[1],L"/uninstall"))return removeApp();
 return launch();
}
#endif
void mainCRTStartup(void){ExitProcess(paths()?run():error(L"Không xác định được thư mục người dùng Windows hoặc đường dẫn quá dài."));}
