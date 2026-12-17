#include <CoreFoundation/CoreFoundation.h>
#include <IOKit/hid/IOHIDManager.h>
#include <stdio.h>
#include "reader_io.h"
static void prop(IOHIDDeviceRef d, CFStringRef key) {
 CFTypeRef v=IOHIDDeviceGetProperty(d,key); char k[128]; CFStringGetCString(key,k,sizeof k,kCFStringEncodingUTF8); printf("%s=",k);
 if(!v) puts("<unavailable>");
 else if(CFGetTypeID(v)==CFStringGetTypeID()) {char s[512]; CFStringGetCString(v,s,sizeof s,kCFStringEncodingUTF8); puts(s);}
 else if(CFGetTypeID(v)==CFNumberGetTypeID()){int n=0;CFNumberGetValue(v,kCFNumberIntType,&n);printf("%d (0x%x)\n",n,n);}
 else if(CFGetTypeID(v)==CFDataGetTypeID()){const UInt8 *b=CFDataGetBytePtr(v);for(CFIndex i=0;i<CFDataGetLength(v);i++)printf("%02x",b[i]);puts("");}
 else puts("<other>");
}
int main(int argc,char **argv){
 setvbuf(stdout,NULL,_IOLBF,0);
 if(argc>2||(argc==2&&strcmp(argv[1],"--version")&&strcmp(argv[1],"--nfc")&&strcmp(argv[1],"--uhf")&&strcmp(argv[1],"--nfc-continuous")&&strcmp(argv[1],"--uhf-continuous")&&strcmp(argv[1],"--combined")&&strcmp(argv[1],"--sound-check")&&strcmp(argv[1],"--power-get")&&strcmp(argv[1],"--power-check"))){fprintf(stderr,"Uso: %s [--version|--nfc|--uhf|--nfc-continuous|--uhf-continuous|--combined]\n",argv[0]);return 64;}
 IOHIDManagerRef m=IOHIDManagerCreate(kCFAllocatorDefault,kIOHIDOptionsTypeNone);
 int vid=0x2047,pid=0x0301;CFNumberRef v=CFNumberCreate(NULL,kCFNumberIntType,&vid),p=CFNumberCreate(NULL,kCFNumberIntType,&pid);
 const void *keys[]={CFSTR(kIOHIDVendorIDKey),CFSTR(kIOHIDProductIDKey)};const void *vals[]={v,p};
 CFDictionaryRef match=CFDictionaryCreate(NULL,keys,vals,2,&kCFTypeDictionaryKeyCallBacks,&kCFTypeDictionaryValueCallBacks);
 IOHIDManagerSetDeviceMatching(m,match);CFRelease(match);CFRelease(v);CFRelease(p);
 CFSetRef ds=IOHIDManagerCopyDevices(m); CFIndex n=ds?CFSetGetCount(ds):0;printf("matching_devices=%ld\n",n);int status=n?0:2;
 if(n){IOHIDDeviceRef devices[n];CFSetGetValues(ds,(const void**)devices);for(CFIndex i=0;i<n;i++){
 IOHIDDeviceRef d=devices[i];puts("--- R1 candidate ---");
 CFStringRef props[]={CFSTR(kIOHIDVendorIDKey),CFSTR(kIOHIDProductIDKey),CFSTR(kIOHIDManufacturerKey),CFSTR(kIOHIDProductKey),CFSTR(kIOHIDTransportKey),CFSTR(kIOHIDPrimaryUsagePageKey),CFSTR(kIOHIDPrimaryUsageKey),CFSTR(kIOHIDMaxInputReportSizeKey),CFSTR(kIOHIDMaxOutputReportSizeKey),CFSTR(kIOHIDMaxFeatureReportSizeKey),CFSTR("ReportDescriptor"),CFSTR("InterfaceNumber")};
 for(unsigned j=0;j<sizeof(props)/sizeof(*props);j++)prop(d,props[j]);
 IOReturn r=IOHIDDeviceOpen(d,kIOHIDOptionsTypeNone);printf("open=0x%08x\n",r);if(r==kIOReturnSuccess){if(argc==2){if(n!=1){puts("Più dispositivi: test annullato");status=6;}else status=reader_test(d,argv[1]);}printf("close=0x%08x\n",IOHIDDeviceClose(d,kIOHIDOptionsTypeNone));}else status=3;
 }}if(ds)CFRelease(ds);CFRelease(m);return status;
}
