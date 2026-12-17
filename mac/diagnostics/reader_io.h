#include <string.h>
#include <signal.h>
#include <time.h>
#include "../../driver/r1_uhf_presence.h"
#include <stdlib.h>
#include "../../driver/r1_protocol.h"
#include "../../driver/r1_presence.h"
#include "../../driver/r1_commands.h"
static unsigned char incoming[4096];static size_t used;static int got;static volatile sig_atomic_t interrupted;
static void stop_signal(int s){(void)s;interrupted=1;}
static void receive(void *ctx,IOReturn r,void *sender,IOHIDReportType type,uint32_t rid,uint8_t *b,CFIndex n){
 (void)ctx;(void)sender;(void)type;printf("RX result=%08x id=%u n=%ld ",r,rid,n);for(CFIndex i=0;i<n;i++)printf("%02X",b[i]);puts("");
 if(r==0 && n>0 && used+(size_t)n<=sizeof incoming){memcpy(incoming+used,b,n);used+=n;got=1;}
}
static int exchange(IOHIDDeviceRef d,unsigned char cmd,const unsigned char *payload,size_t n,unsigned char *response,size_t *rn){
 unsigned char out[64];if(r1_build_report(cmd,payload,n,out))return -1;
 used=0;got=0;printf("TX ");for(size_t i=0;i<64;i++)printf("%02X",out[i]);puts("");
 IOReturn r=IOHIDDeviceSetReport(d,kIOHIDReportTypeOutput,0,out,64);printf("write=%08x\n",r);if(r)return -1;
 double end=CFAbsoluteTimeGetCurrent()+1.0;
 while(!interrupted&&CFAbsoluteTimeGetCurrent()<end){CFRunLoopRunInMode(kCFRunLoopDefaultMode,0.02,false);
 if(got&&!r1_find_reply(incoming,used,cmd,response,2048,rn)){printf("VALID_FRAME command=%02X payload=",cmd);for(size_t j=0;j<*rn;j++)printf("%02X",response[j]);puts("");return 0;}
 }
 puts("TIMEOUT: nessuna risposta valida entro 1000 ms");return -1;
}
/* UHFGetBeep A1/08, UHFSetBeep A1/07; HFBuzzerWork F2/03. */
static int beep_requested=0, original_beep=-1, beep_changed=0;
static int configure_sound(IOHIDDeviceRef d) {
 unsigned char r[2048], get[]={8};size_t n=0;
 if(exchange(d,0xa1,get,1,r,&n)||n!=2||r[0]!=8||r[1]>1){puts("SOUND_CONFIG_FAILED");return -1;}
 original_beep=r[1];
 if(original_beep){unsigned char off[]={7,0};beep_changed=1;
 if(exchange(d,0xa1,off,2,r,&n)||n!=1||r[0]!=1){puts("SOUND_CONFIG_FAILED");return -1;}}
 puts("SOUND_AUTO_DISABLED");return 0;
}
static void read_beep(IOHIDDeviceRef d){
 if(!beep_requested||interrupted)return;
 unsigned char r[2048],beep[]={3,0,55};size_t n=0;
 int ok=!exchange(d,0xf2,beep,3,r,&n)&&n>=2&&r[0]==3&&r[1]==0;
 puts(ok?"READ_BEEP_OK":"READ_BEEP_FAILED");
}
static int restore_sound(IOHIDDeviceRef d){
 if(!beep_changed)return 0;
 unsigned char r[2048],set[]={7,(unsigned char)original_beep};size_t n=0;int saved=interrupted;interrupted=0;
 int ok=!exchange(d,0xa1,set,2,r,&n)&&n==1&&r[0]==1;interrupted=saved;
 puts(ok?"SOUND_RESTORED":"SOUND_RESTORE_FAILED");return ok?0:-1;
}
static int get_uhf_power(IOHIDDeviceRef d,int *dbm){
 unsigned char r[2048],empty=0;size_t n=0;
 if(exchange(d,R1_UHF_GET_POWER,&empty,0,r,&n)||r1_parse_power(r,n,dbm))return -1;
 printf("UHF_POWER_DBM=%d\n",*dbm);return 0;
}
static int set_uhf_power(IOHIDDeviceRef d,int dbm){
 if(dbm<5||dbm>30)return -1;
 unsigned char r[2048],bytes[6];size_t n=0;r1_power_payload(dbm,bytes);
 int ok=!exchange(d,R1_UHF_SET_POWER,bytes,6,r,&n)&&n>=1&&r[0]==1;
 printf("UHF_POWER_SET=%s %d\n",ok?"OK":"FAILED",dbm);return ok?0:-1;
}
static int original_power=-1,changed_power=0;
static int configure_power(IOHIDDeviceRef d){
 const char *v=getenv("R1_UHF_POWER_DBM");if(!v||!*v)return 0;
 char *end=NULL;long selected=strtol(v,&end,10);if(*end||selected<5||selected>30)return -1;
 if(get_uhf_power(d,&original_power))return -1;
 if(selected!=original_power){changed_power=1;if(set_uhf_power(d,(int)selected))return -1;}
 return 0;
}
static int restore_power(IOHIDDeviceRef d){
 if(!changed_power)return 0;int saved=interrupted;interrupted=0;
 int rc=set_uhf_power(d,original_power);interrupted=saved;
 puts(rc?"UHF_POWER_RESTORE_FAILED":"UHF_POWER_RESTORED");return rc;
}
static void report_removed(const char *id){printf("REMOVED=%s\n",id);}
static int continuous_read(IOHIDDeviceRef d,int uhf) {
 unsigned char reply[2048];size_t n=0;Presence presence={0};R1UhfPresence epcs={0};int status=0;
 if(!uhf){unsigned char on=0x12;if(exchange(d,0xf2,&on,1,reply,&n)||n<2||reply[0]!=on||reply[1])return 4;}
 puts("CONTINUOUS_READY");
 while(!interrupted){
  unsigned char request[2]={uhf?0:0x41,uhf?0x64:0x52};
  int rc=exchange(d,uhf?0x80:0xf2,request,2,reply,&n);
  char id[125]={0};size_t len=0;
  if(!rc){
   if(uhf&&!r1_parse_uhf_epc(reply,n,id,sizeof id))len=strlen(id)/2;
   if(!uhf&&!r1_parse_nfc_uid(reply,n,id,sizeof id))len=strlen(id)/2;
  }
  if(interrupted)break;
  double now=(double)clock_gettime_nsec_np(CLOCK_UPTIME_RAW)/1e9;
  if (!uhf && presence_observe(&presence,id,now)) {
      printf("UID=%s\n",id);
      read_beep(d);
  }
  int nfc_due = !uhf && presence_due(&presence,now);
  if (!len && (uhf || nfc_due || !presence.id[0])) {
      unsigned char ver=2;
      if(exchange(d,0xf2,&ver,1,reply,&n)||n<3||reply[0]!=2||reply[1]!=0){
          if(!interrupted){puts("READER_CONNECTION_LOST");status=4;}
          break;
      }
      if(nfc_due){report_removed(presence.id);presence_clear(&presence);}
  }
  if (uhf) {
      int arrived=r1_uhf_poll(&epcs,len ? id : NULL,now,report_removed);
      if(arrived<0){puts("UHF_TRACKING_FAILED");status=4;break;}
      if(arrived){printf("EPC=%s\n",id);read_beep(d);}
  }
  puts("HEARTBEAT");CFRunLoopRunInMode(kCFRunLoopDefaultMode,0.15,false);
 }
 if(uhf){unsigned char empty=0;int saved=interrupted;interrupted=0;
 int rc=exchange(d,0x8c,&empty,0,reply,&n);interrupted=saved;
 printf("UHF_STOP_RESPONSE=%s\n",rc?"MISSING":"RECEIVED");if(rc)status=7;}
 r1_uhf_clear(&epcs);
 puts("CONTINUOUS_STOPPED");return status;
}
static int reader_test(IOHIDDeviceRef d,const char *mode){
 uint8_t buf[64];unsigned char reply[2048];size_t n=0;int status=4;signal(SIGINT,stop_signal);signal(SIGTERM,stop_signal);
 IOHIDDeviceRegisterInputReportCallback(d,buf,sizeof buf,receive,NULL);IOHIDDeviceScheduleWithRunLoop(d,CFRunLoopGetCurrent(),kCFRunLoopDefaultMode);
 unsigned char ver=2;
 if(exchange(d,0xf2,&ver,1,reply,&n)||n<3||reply[0]!=2||reply[1]!=0)goto done;
 printf("HF_VERSION=");for(size_t i=2;i<n;i++)putchar(reply[i]>=32&&reply[i]<127?reply[i]:'.');puts("");status=0;if(!strcmp(mode,"--version"))goto done;
 beep_requested=getenv("R1_READ_BEEP")&&strcmp(getenv("R1_READ_BEEP"),"1")==0;
 if(beep_requested&&configure_sound(d)){status=8;goto done;}
 if(!strcmp(mode,"--sound-check"))goto done;
 if(!strcmp(mode,"--power-check")){if(configure_power(d))status=9;goto done;}
 if(!strcmp(mode,"--power-get")){int dbm;if(get_uhf_power(d,&dbm))status=9;goto done;}
 if((!strcmp(mode,"--uhf")||!strcmp(mode,"--uhf-continuous"))&&configure_power(d)){status=9;goto done;}
 if(!strcmp(mode,"--nfc-continuous")||!strcmp(mode,"--uhf-continuous")){status=continuous_read(d,!strcmp(mode,"--uhf-continuous"));goto done;}
 if(!strcmp(mode,"--uhf")){
 status=5;
 for(int attempt=0;attempt<5&&!interrupted;attempt++){
 unsigned char single[]={0x00,0x64};
 if(!exchange(d,R1_UHF_INVENTORY,single,2,reply,&n)&&n>=7){
 char id[125];
 if(!r1_parse_uhf_epc(reply,n,id,sizeof id)){
 printf("EPC=%s\n",id);read_beep(d);status=0;break;
 }else puts("UHF frame ricevuto, struttura EPC non validata");
 }
 }
 {unsigned char empty=0;int saved=interrupted;interrupted=0;
 int stopped=exchange(d,0x8c,&empty,0,reply,&n);interrupted=saved;
 printf("UHF_STOP_RESPONSE=%s\n",stopped?"MISSING":"RECEIVED");if(stopped)status=7;
 }
 goto done;
 }
 unsigned char on=0x12;if(exchange(d,0xf2,&on,1,reply,&n)||n<2||reply[0]!=on||reply[1]!=0){status=4;goto done;}
 status=5;double end=CFAbsoluteTimeGetCurrent()+10;
 while(!interrupted&&CFAbsoluteTimeGetCurrent()<end){unsigned char activate[]={0x41,0x52};
 if(!exchange(d,R1_HF_COMMAND,activate,2,reply,&n)){
 char id[125];if(!r1_parse_nfc_uid(reply,n,id,sizeof id)){printf("UID=%s\n",id);read_beep(d);status=0;break;}}
 CFRunLoopRunInMode(kCFRunLoopDefaultMode,0.1,false);
 }
 if(status==5)puts("Nessun UID valido letto nella finestra NFC.");
 done:if(restore_power(d))status=9;if(restore_sound(d))status=8;IOHIDDeviceUnscheduleFromRunLoop(d,CFRunLoopGetCurrent(),kCFRunLoopDefaultMode);return status;
}
