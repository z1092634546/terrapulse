Shader "Rally/Club Ink"
{
    Properties
    {
        _Swatch ("sRGB ink", Vector) = (1,1,1,1)
        _Part ("Park, court, apron, stroke", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        CGINCLUDE
        #include "ClubTone.cginc"
        float4 _Swatch, _Part, _RallyFeet01, _RallyFeet23;
        static const float3 coffee = float3(.149,.134,.116);

        struct Vertex { float4 position : POSITION; float3 normal : NORMAL; };
        struct Varyings {
            float4 clipPos : SV_POSITION;
            float3 world : TEXCOORD0;
            float3 n : TEXCOORD1;
        };
        Varyings paintVertex(Vertex v)
        {
            Varyings o;
            o.world = mul(unity_ObjectToWorld,v.position).xyz;
            o.n = UnityObjectToWorldNormal(v.normal);
            o.clipPos = UnityObjectToClipPos(v.position);
            return o;
        }
        Varyings outlineVertex(Vertex v)
        {
            Varyings o = paintVertex(v);
            float weight = _Part.w * _RallyLook.y;
            // Constant screen-space ink width, even for small players at the far baseline.
            float2 n = mul((float3x3)UNITY_MATRIX_V,o.n).xy;
            float2 offset = n * rsqrt(max(.0001,dot(n,n)));
            float px = clamp(_ScreenParams.y / 850.0,.76,1.65) * weight;
            o.clipPos.xy += offset * (2.0*px/_ScreenParams.xy) * o.clipPos.w;
            if(weight < .001) o.clipPos=float4(0,0,0,1);
            return o;
        }
        void clearSideline(float3 p)
        {
            // Camera-facing fence rails and sponsor boards are part of the same
            // FBX mesh as the field. Only hide these narrow strips in poster view.
            if(_Part.x > .5 && _RallyCourt.z > .5 && p.y > .009)
            {
                float2 margin = float2(_RallyCourt.x-p.x,_RallyCourt.y+p.z);
                if(p.y<2.43 && ((margin.x<.50 && p.z<_RallyCourt.y-.50) ||
                   (margin.y<.50 && p.x>-_RallyCourt.x+.50))) discard;
            }
        }
        float oval(float2 d,float radius)
        {
            return 1.0-smoothstep(.83,1.0,dot(d,d)/(radius*radius));
        }
        float3 court(float3 world, float3 albedo)
        {
            float2 p=world.xz;
            if(_Part.z>.5)
            {
                float2 inset=_RallyCourt.xy-abs(p);
                float lineSize=.048*_RallyLook.y;
                if(world.y<-.009)
                {
                    float along=inset.x < inset.y ? p.y : p.x;
                    float gap=abs(frac(along*.82)-.5);
                    float seam=min(gap,min(-world.y,.38+world.y));
                    albedo=lerp(float3(.74,.34,.22),coffee,
                        (1.0-smoothstep(lineSize*.25,lineSize*.25+.015,seam))*saturate(_RallyLook.y*3));
                }
                else
                {
                    float edge=1.0-smoothstep(lineSize,lineSize+.025,min(inset.x,inset.y));
                    albedo=lerp(albedo,coffee,edge*saturate(_RallyLook.y*3));
                }
                float2 parasol=lerp(float2(7.32,11),float2(4.87,7.1),saturate(_RallyCourt.w));
                float radius=lerp(1.57,1.22,saturate(_RallyCourt.w));
                float2 q=p-float2(.32,-.53);
                float shade=oval(q-parasol,radius)+oval(q+parasol,radius);
                albedo*=1.0-shade*float3(.20,.29,.24);
            }
            else
            {
                // Keep the regulation markings legible when the FBX's thin strips
                // project to less than a pixel on a landscape phone.
                float2 q=abs(p);
                float2 bounds=_RallyCourt.w<.5 ? float2(5.485,11.885) : float2(3.05,6.70);
                float tape=min(abs(q.x-bounds.x),abs(q.y-bounds.y));
                if(_RallyCourt.w<.5){
                    tape=min(tape,abs(q.x-4.115));
                    if(q.x<4.115)tape=min(tape,abs(q.y-6.4));
                    if(q.y<6.4)tape=min(tape,q.x);
                }else{
                    float serve=_RallyCourt.w>1.5 ? 1.98 : 2.13;
                    tape=min(tape,abs(q.y-serve));
                    if(q.y>serve)tape=min(tape,q.x);
                    if(_RallyCourt.w>1.5)tape=min(tape,min(abs(q.x-2.59),abs(q.y-5.94)));
                }
                float width=_RallyCourt.w<.5 ? .048 : .036;
                float softness=_RallyCourt.w<.5 ? .013 : .010;
                albedo=lerp(albedo,float3(1,.957,.843),1.0-smoothstep(width-softness,width+softness,tape));
            }
            // Contact shadows have a fixed print edge and follow the animated feet.
            float2 q=p-float2(.06,-.07);
            float shade=oval(q-_RallyFeet01.xy,.75)+oval(q-_RallyFeet01.zw,.75)
                       +oval(q-_RallyFeet23.xy,.75)+oval(q-_RallyFeet23.zw,.75);
            albedo*=1.0-saturate(shade)*float3(.17,.27,.28);
            float2 tile=p*float2(15,18);
            float fleck=speckle(floor(tile));
            float spot=1.0-smoothstep(.11,.34,length(frac(tile)-.5));
            return albedo+_RallyLook.w*spot*(step(.977,fleck)*.18-step(fleck,.041)*.08);
        }
        float4 fill(Varyings i) : SV_Target
        {
            clearSideline(i.world);
            float3 pigment=_Swatch.rgb;
            if(_Part.y>.5)
            {
                pigment=court(i.world,pigment);
            }
            else
            {
                // A single graphic shadow, without additive lights or glossy reflections.
                float3 normal=i.n*rsqrt(max(.001,dot(i.n,i.n)));
                float key=dot(normal,float3(-.42,.83,-.36));
                float tone=(1.0-smoothstep(-.24,-.12,key))*.24+
                           (1.0-smoothstep(.14,.27,key))*.10;
                pigment*=1.0-_RallyLook.z*tone*float3(.87,1,1.12);
            }
            float noise=speckle(floor(i.clipPos.xy))-.5;
            return clubColour(pigment+.024*noise*_RallyLook.w);
        }
        float4 contour(Varyings i) : SV_Target
        {
            clearSideline(i.world);
            return clubColour(coffee);
        }
        ENDCG

        Pass
        {
            Name "Paint"
            Cull Back
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex paintVertex
            #pragma fragment fill
            ENDCG
        }
        Pass
        {
            Name "Ink"
            Cull Front
            ZWrite Off
            Offset 1, 1
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex outlineVertex
            #pragma fragment contour
            ENDCG
        }
    }
    Fallback Off
}
