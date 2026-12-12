Shader "Rally/Club Paper"
{
    Properties { _Frame ("Half size and camera right", Vector) = (18,14,.52,.85) }
    SubShader
    {
        Tags { "Queue"="Background" "DisableBatching"="True" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "ClubTone.cginc"
            float4 _Frame;

            struct Varyings { float4 clipPos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(float4 position : POSITION)
            {
                Varyings o;
                // Quad coordinates go from -.5 to +.5. Use the camera's projection
                // flip for rendering both to the screen and to the Game view texture.
                o.clipPos=float4(2*position.x,2*position.y*_ProjectionParams.x,.5,1);
                o.uv=position.xy+.5;
                return o;
            }
            float glint(float2 uv,float2 at,float size)
            {
                float2 p=abs(uv-at)*_ScreenParams.xy/(_ScreenParams.y*size);
                p.x*=1.31;
                return 1.0-smoothstep(.86,1.04,max(p.x,p.y)+min(p.x,p.y)*3.0);
            }
            float4 frag(Varyings i) : SV_Target
            {
                if(_RallyCourt.z<.5)
                    return clubColour(lerp(float3(.95,.89,.74),float3(.60,.79,.81),i.uv.y));
                float2 uv=i.uv;
                float3 colour=float3(250,235,201)/255.0;
                float2 v=min(uv,1.0-uv);
                float spread=max(7.0,_ScreenParams.y/83.0);
                float2 cell=floor(v*_ScreenParams.xy/spread+.5);
                float radius=.325*saturate(1.0-length(cell*spread/_ScreenParams.xy/float2(.32,.55)));
                float dist=length(v*_ScreenParams.xy-spread*cell);
                float dots=1.0-smoothstep(radius*spread-.55,radius*spread+.55,dist);
                if((uv.x-.5)*(uv.y-.5)>0 && radius>.001)
                    colour=lerp(colour,float3(.93,.71,.40),dots*_RallyLook.w);
                float dark=glint(uv,float2(.15,.66),.010)+glint(uv,float2(.89,.30),.014)
                          +glint(uv,float2(.26,.79),.012)+glint(uv,float2(.74,.18),.012);
                float red=glint(uv,float2(.12,.63),.020)+glint(uv,float2(.85,.34),.025);
                colour=lerp(colour,float3(.149,.141,.125),dark);
                colour=lerp(colour,float3(.93,.314,.204),red);
                // Project the offset footprint of the raised court onto the paper.
                float2 p=(uv*2-1)*_Frame.xy+float2(-.28,.42+.56);
                float2 board=p.x*_Frame.zw+p.y*float2(-_Frame.w,_Frame.z)/.64;
                float2 d=abs(board)-_RallyCourt.xy;
                float shadow=1.0-smoothstep(-.014,.014,max(d.x,d.y));
                colour=lerp(colour,float3(.835,.718,.486),shadow);
                return clubColour(colour+_RallyLook.w*.035*(speckle(floor(i.clipPos.xy))-.5));
            }
            ENDCG
        }
    }
    Fallback Off
}
