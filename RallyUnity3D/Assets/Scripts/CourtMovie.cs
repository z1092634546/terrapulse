using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Rally
{
    // Small QuickTime muxer for the local Unity build. JPEG and stereo PCM are
    // streamed straight to disk. Each video frame has its actual display time,
    // so dropped captures don't make a slow device's game look sped up.
    public sealed class CourtMovie : IDisposable
    {
        struct Chunk
        {
            public int Offset, Size, Time;
        }
        readonly List<Chunk> pictures=new List<Chunk>(), sound=new List<Chunk>();
        readonly Stream file;
        readonly int width,height,rate;
        readonly long media;
        int samples;
        public bool Full => file.Position>=1_900_000_000;
        public int Frames => pictures.Count;
        void Word(int value)
        {
            file.WriteByte((byte)(value>>8)); file.WriteByte((byte)value);
        }
        void Number(int value){Word(value>>16);Word(value);}
        void Code(string value)
        {
            var bytes=Encoding.ASCII.GetBytes(value);
            file.Write(bytes,0,bytes.Length);
        }
        void Zeros(int n){for(int i=0;i<n;i++)file.WriteByte(0);}
        long Begin(string kind)
        {
            long start=file.Position;
            Number(0);Code(kind);return start;
        }
        void End(long start)
        {
            long end=file.Position;
            file.Position=start;Number(checked((int)(end-start)));file.Position=end;
        }
        void Matrix()
        {
            Number(65536);Zeros(12);Number(65536);Zeros(12);Number(1<<30);
        }
        public CourtMovie(Stream stream,int w,int h,int sampleRate)
        {
            file=stream; width=w; height=h; rate=sampleRate;
            long type=Begin("ftyp");
            Code("qt  "); Number(0); Code("qt  "); End(type);
            media=Begin("mdat");
        }
        public void Picture(byte[] jpeg,int milliseconds)
        {
            int time=Frames==0?0:Math.Max(pictures[Frames-1].Time+1,milliseconds);
            var row=new Chunk{Offset=(int)file.Position,Size=jpeg.Length,Time=time};
            file.Write(jpeg,0,jpeg.Length);pictures.Add(row);
        }
        public void Audio(byte[] pcm,int length)
        {
            if(rate<=0 || length==0)return;
            var row=new Chunk{Offset=(int)file.Position,Size=length/4};
            file.Write(pcm,0,length);sound.Add(row);samples+=row.Size;
        }
        public void Finish(int milliseconds)
        {
            if(Frames==0)return;
            int duration=Math.Max(pictures[Frames-1].Time+1,milliseconds);
            End(media);
            long movie=Begin("moov"),header=Begin("mvhd");
            Zeros(12);Number(1000);Number(duration);Number(65536);Word(256);
            Zeros(10);Matrix();Zeros(24);Number(3);End(header);
            Track(true,duration);
            if(samples>0)Track(false,Math.Min(duration,(int)(samples*1000L/rate)));
            End(movie);
        }
        void Track(bool video,int duration)
        {
            long track=Begin("trak"),tk=Begin("tkhd");
            Number(7);Zeros(8);Number(video?1:2);Number(0);Number(duration);
            Zeros(12);Word(video?0:256);Word(0);Matrix();
            Number(video?width<<16:0);Number(video?height<<16:0);End(tk);
            long md=Begin("mdia"),mh=Begin("mdhd");
            Zeros(12);Number(video?1000:rate);Number(video?duration:samples);Zeros(4);End(mh);
            long handler=Begin("hdlr");
            Number(0);Code("mhlr");Code(video?"vide":"soun");Zeros(13);End(handler);
            long minf=Begin("minf"),info=Begin(video?"vmhd":"smhd");
            Number(video?1:0);Zeros(video?8:4);End(info);
            long dinf=Begin("dinf"),dref=Begin("dref");
            Number(0);Number(1);Number(12);Code("url ");Number(1);End(dref);End(dinf);
            long table=Begin("stbl"),description=Begin("stsd");
            Number(0);Number(1);
            long entry=Begin(video?"jpeg":"sowt");
            Zeros(6);Word(1);
            if(video){
                Zeros(16);Word(width);Word(height);Number(72<<16);Number(72<<16);
                Number(0);Word(1);Zeros(32);Word(24);Word(-1);
            }else{
                Zeros(8);Word(2);Word(16);Zeros(4);Number(rate<<16);
            }
            End(entry);End(description);
            long times=Begin("stts");
            Number(0);
            if(video){
                Number(Frames);
                for(int i=0;i<Frames;i++){
                    Number(1); Number((i+1<Frames?pictures[i+1].Time:duration)-pictures[i].Time);
                }
            }else{Number(1);Number(samples);Number(1);}
            End(times);
            var rows=video?pictures:sound;
            long chunks=Begin("stsc");
            Number(0);Number(video?1:rows.Count);
            if(video){Number(1);Number(1);Number(1);}
            else for(int i=0;i<rows.Count;i++){Number(i+1);Number(rows[i].Size);Number(1);}
            End(chunks);
            long sizes=Begin("stsz");
            Number(0);Number(video?0:4);Number(video?Frames:samples);
            if(video)foreach(var row in pictures)Number(row.Size);
            End(sizes);
            long offsets=Begin("stco");
            Number(0);Number(rows.Count);
            foreach(var row in rows)Number(row.Offset);
            End(offsets);End(table);End(minf);End(md);End(track);
        }
        public void Dispose(){file.Dispose();}
    }
}
