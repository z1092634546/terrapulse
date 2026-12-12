using UnityEngine;

namespace Rally
{
    // Attached to the court's AudioListener. Never opens a microphone or
    // records system audio. Two buffers keep file I/O off Unity's audio thread.
    public sealed class RallyAudioTap : MonoBehaviour
    {
        readonly object gate=new object();
        byte[] pending=new byte[262144],spare=new byte[262144];
        int used;
        volatile bool capturing;
        public void StartMix()
        {
            lock(gate){used=0;capturing=true;}
        }
        void OnAudioFilterRead(float[] data,int channels)
        {
            if(!capturing || channels<1)return;
            lock(gate)
            {
                if(!capturing)return;
                for(int i=0;i+channels<=data.Length && used+4<=pending.Length;i+=channels){
                    for(int c=0;c<2;c++){
                        float v=data[i+(channels==1?0:c)];
                        int sample=v<-1?-32768:v>1?32767:(int)(v*32767);
                        pending[used++]=(byte)sample;
                        pending[used++]=(byte)(sample>>8);
                    }
                }
            }
        }
        public void Drain(CourtMovie output,bool stop=false)
        {
            int length;
            lock(gate)
            {
                if(stop)capturing=false;
                length=used;used=0;
                var tmp=spare;spare=pending;pending=tmp;
            }
            output?.Audio(spare,length);
        }
    }
}
