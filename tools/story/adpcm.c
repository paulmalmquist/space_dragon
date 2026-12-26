// stdin: 16-bit samples of one channel. stdout: two samples in every byte (IMA ADPCM).
#include <stdio.h>
#include <stdlib.h>
static const int step[89]={7,8,9,10,11,12,13,14,16,17,19,21,23,25,28,31,34,37,41,45,50,55,60,66,73,80,88,97,107,118,130,143,157,173,190,209,230,253,279,307,337,371,408,449,494,544,598,658,724,796,876,963,1060,1166,1282,1411,1552,1707,1878,2066,2272,2499,2749,3024,3327,3660,4026,4428,4871,5358,5894,6484,7132,7845,8630,9493,10442,11487,12635,13899,15289,16818,18500,20350,22385,24623,27086,29794,32767};
static const int move[16]={-1,-1,-1,-1,2,4,6,8,-1,-1,-1,-1,2,4,6,8};
int main(void){int p=0,k=0,hold=0,half=0;short s;while(fread(&s,2,1,stdin)==1){int st=step[k],d=s-p,c=0;if(d<0){c=8;d=-d;}int q=st>>3;if(d>=st){c|=4;d-=st;q+=st;}if(d>=st>>1){c|=2;d-=st>>1;q+=st>>1;}if(d>=st>>2){c|=1;q+=st>>2;}p+=c&8?-q:q;if(p>32767)p=32767;if(p<-32768)p=-32768;k+=move[c];if(k<0)k=0;if(k>88)k=88;if(half){putchar(hold|c<<4);half=0;}else{hold=c;half=1;}}if(half)putchar(hold);return 0;}
