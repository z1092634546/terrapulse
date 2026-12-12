using System;
using System.IO;
using System.IO.Compression;

namespace Rally
{
    // Same orthographic mesh projection and depth contours as rally/model.js.
    // This small CPU renderer needs no second camera, lighting rig or GPU readback.
    // The caller only renders on a selection or drag, never on a match frame.
    public sealed class Turntable
    {
        // Slow the last few degrees around each full turn. Keep the pointer's
        // raw angle separate so continued dragging always leaves the stop.
        public static float DragAngle(float angle,bool released)
        {
            double delta=Math.Atan2(Math.Sin(angle),Math.Cos(angle));
            double degrees=Math.Abs(delta)*180/Math.PI;
            if(released && degrees<=18)return 0;
            double t=Math.Min(1,Math.Max(0,(degrees-8)/18));
            return (float)(delta*t*t*(3-2*t));
        }

        sealed class Part
        {
            public readonly float[] V, Screen;
            public readonly int[] Triangles;
            public readonly byte[] Maps;
            public readonly int Fur;
            public Part(byte[] source,int offset,bool body)
            {
                using(var reader=new BinaryReader(new GZipStream(
                    new MemoryStream(source,offset,source.Length-offset,false),CompressionMode.Decompress))){
                    Fur=reader.ReadInt32();
                    int floats=reader.ReadInt32(),ints=reader.ReadInt32();
                    V=new float[floats]; Screen=new float[floats]; Triangles=new int[ints];
                    Buffer.BlockCopy(reader.ReadBytes(floats*4),0,V,0,floats*4);
                    Buffer.BlockCopy(reader.ReadBytes(ints*4),0,Triangles,0,ints*4);
                    if(body)Maps=reader.ReadBytes(10*512*256*3);
                }
            }
        }

        readonly byte[] source;
        readonly int[] offsets=new int[24],shirts=new int[12],trim=new int[12];
        readonly byte[][] patches=new byte[12][];
        readonly Part[] arms=new Part[8];
        readonly int[] palette={0,0x321d13,0,0,0,0xfff0d0,0};
        Part body;
        int animal=-1;
        float[] depth;
        int[] material;
        int size;
        float scale,center,axis,cos,sin;

        public Turntable(byte[] source)
        {
            this.source=source;
            using(var reader=new BinaryReader(new MemoryStream(source))){
                for(int i=0;i<12;i++){
                    shirts[i]=reader.ReadInt32(); trim[i]=reader.ReadInt32();
                    patches[i]=reader.ReadBytes(84*70*3);
                }
                for(int i=0;i<offsets.Length;i++){
                    int bytes=reader.ReadInt32();
                    offsets[i]=(int)reader.BaseStream.Position;
                    reader.BaseStream.Seek(bytes,SeekOrigin.Current);
                }
            }
        }
        void Project(Part part)
        {
            float[] p=part.Screen,v=part.V;
            for(int k=0;k<v.Length;k+=3){
                p[k]=center+scale*(v[k]*cos+v[k+2]*sin);
                p[k+1]=axis+scale*v[k+1];
                p[k+2]=v[k+2]*cos-v[k]*sin;
            }
            var tri=part.Triangles;
            for(int i=0;i<tri.Length;i+=4){
                int a=tri[i]*3,b=tri[i+1]*3,c=tri[i+2]*3;
                float ax=p[a],ay=p[a+1],az=p[a+2],bx=p[b],by=p[b+1],bz=p[b+2];
                float cx=p[c],cy=p[c+1],cz=p[c+2],det=(bx-ax)*(cy-ay)-(cx-ax)*(by-ay);
                if(Math.Abs(det)<.000001f)continue;
                int x0=Math.Max(0,(int)Math.Ceiling(Math.Min(ax,Math.Min(bx,cx))));
                int x1=Math.Min(size-1,(int)Math.Max(ax,Math.Max(bx,cx)));
                int y0=Math.Max(0,(int)Math.Ceiling(Math.Min(ay,Math.Min(by,cy))));
                int y1=Math.Min(size-1,(int)Math.Max(ay,Math.Max(by,cy)));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                    float u=((x-ax)*(cy-ay)-(y-ay)*(cx-ax))/det;
                    float w=((y-ay)*(bx-ax)-(x-ax)*(by-ay))/det;
                    if(u<-.00001f||w<-.00001f||u+w>1.00001f)continue;
                    float d=az+u*(bz-az)+w*(cz-az);
                    int idx=y*size+x;
                    if(d>depth[idx]){ depth[idx]=d; material[idx]=tri[i+3]; }
                }
            }
        }
        static int RGB(byte[] bytes,int i)
        {
            i*=3;
            return (bytes[i]<<16)|(bytes[i+1]<<8)|bytes[i+2];
        }

        // Output is RGBA, ordered from the bottom row for Texture2D.
        public void Render(Kit kit,float angle,int width,byte[] pixels)
        {
            if(size!=width){
                size=width; depth=new float[size*size]; material=new int[depth.Length];
            }
            if(animal!=kit.Animal){
                animal=kit.Animal;
                body=new Part(source,offsets[animal],true);
            }
            int pose=kit.Pose;
            if(arms[pose]==null)arms[pose]=new Part(source,offsets[16+pose],false);
            palette[3]=shirts[kit.Sign];palette[4]=trim[kit.Sign];palette[6]=body.Fur;
            center=size*.5f; scale=size/320f*.88f;
            axis=146*size/320f;
            cos=(float)Math.Cos(angle);sin=(float)Math.Sin(angle);
            for(int i=0;i<depth.Length;i++)depth[i]=-1000;
            Project(arms[pose]);Project(body);
            Array.Clear(pixels,0,pixels.Length);
            int w=Math.Max(1,(int)Math.Round(2.4f*scale)),h=w*size;
            for(int y=w;y<size-w;y++)for(int x=w;x<size-w;x++){
                int i=y*size+x;
                float d=depth[i],px=(x-center)/scale,py=(y-axis)/scale;
                float l=depth[i-w],r=depth[i+w],t=depth[i-h],b=depth[i+h];
                float far=Math.Min(Math.Min(l,r),Math.Min(t,b)),near=Math.Max(Math.Max(l,r),Math.Max(t,b));
                int col=palette[1],alpha=255;
                float light=1;
                if(d==-1000&&near==-1000){
                    if(px*px/11560+(py-175)*(py-175)/97>1)continue;
                    col=0x70340c;alpha=77;
                }else if(d!=-1000&&near-d<21&&(d-far<24||far!=-1000&&d-far<37)){
                    int id=material[i];
                    float u=px*cos-d*sin,z=px*sin+d*cos;
                    col=id<7?palette[id]:id;
                    if(id==2){
                        int map=z>0?kit.Expression:9;
                        col=RGB(body.Maps,((int)(py*2+128)+256*map)*512+(int)(u*2+256));
                    }else if(id==3&&z>0&&Math.Abs(u)<21&&py>=63&&py<98){
                        col=RGB(patches[kit.Sign],Math.Min(69,(int)(py*2-126))*84+Math.Min(83,(int)(u*2+42)));
                    }
                    if(id!=1){
                        float slope=(r-l)*.55f+(b-t)*.75f;
                        light=slope<-6?.82f:slope<-2?.93f:slope>7?1.04f:1;
                    }
                }
                int offset=4*((size-1-y)*size+x);
                pixels[offset]=(byte)Math.Min(255,(col>>16)*light);
                pixels[offset+1]=(byte)Math.Min(255,((col>>8)&255)*light);
                pixels[offset+2]=(byte)Math.Min(255,(col&255)*light);
                pixels[offset+3]=(byte)alpha;
            }
        }
    }
}
