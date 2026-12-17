#include <string.h>
#include <signal.h>
#include <time.h>
#include "../r1_uhf_presence.h"
#include <stdlib.h>
#include "../r1_protocol.h"
#include "../r1_presence.h"
#include "../r1_commands.h"
static unsigned char incoming[4096];static size_t used;static int got;static volatile sig_atomic_t interrupted;
static void stop_signal(int s){(void)s;interrupted=1;}
static void receive(void *ctx,IOReturn r,void *sender,IOHIDReportType type,uint32_t rid,uint8_t *b,CFIndex n){
 (void)ctx;(void)sender;(void)type;printf("RX result=%08x id=%u n=%ld ",r,rid,n);for(CFIndex i=0;i<n;i++)printf("%02X",b[i]);puts("");
 if(r==0 && n>0 && used+(size_t)n<=sizeof incoming){memcpy(incoming+used,b,n);used+=n;got=1;}
}
static double monotonic_seconds(void) {
 return (double)clock_gettime_nsec_np(CLOCK_UPTIME_RAW)/1e9;
}

static int exchange_with_timeout(IOHIDDeviceRef d, uint8_t cmd, const uint8_t *payload,
                                 size_t n, uint8_t *response, size_t *rn, double timeout) {
 unsigned char out[64];
 if(r1_build_report(cmd,payload,n,out))return -2;
 used=0;got=0;
 printf("TX ");for(size_t i=0;i<64;i++)printf("%02X",out[i]);puts("");
 IOReturn r=IOHIDDeviceSetReport(d,kIOHIDReportTypeOutput,0,out,64);
 printf("write=%08x\n",r);if(r)return -2;
 double end=monotonic_seconds()+timeout;
 while(!interrupted){
  double remaining=end-monotonic_seconds();
  if(remaining<=0)break;
  CFRunLoopRunInMode(kCFRunLoopDefaultMode,remaining<0.020?remaining:0.020,true);
  if(got&&!r1_find_reply(incoming,used,cmd,response,2048,rn)){
   printf("VALID_FRAME command=%02X payload=",cmd);
   for(size_t j=0;j<*rn;j++)printf("%02X",response[j]);
   puts("");return 0;
  }
 }
 if(!interrupted)printf("TIMEOUT: nessuna risposta valida entro %.0f ms\n",timeout*1000);
 return -1;
}

static int exchange(IOHIDDeviceRef d,uint8_t cmd,const uint8_t *payload,size_t n,
                    uint8_t *response,size_t *rn) {
 return exchange_with_timeout(d,cmd,payload,n,response,rn,1.0);
}
typedef IOHIDDeviceRef R1Transport;

static void r1_pause(double seconds) {
 CFRunLoopRunInMode(kCFRunLoopDefaultMode,seconds,false);
}

#include "../r1_reader.h"

static int reader_test(IOHIDDeviceRef d,const char *mode) {
 uint8_t buffer[64];
 signal(SIGINT,stop_signal);
 signal(SIGTERM,stop_signal);
 IOHIDDeviceRegisterInputReportCallback(d,buffer,sizeof buffer,receive,NULL);
 IOHIDDeviceScheduleWithRunLoop(d,CFRunLoopGetCurrent(),kCFRunLoopDefaultMode);
 int status=r1_run_reader(d,mode);
 IOHIDDeviceUnscheduleFromRunLoop(d,CFRunLoopGetCurrent(),kCFRunLoopDefaultMode);
 return status;
}
