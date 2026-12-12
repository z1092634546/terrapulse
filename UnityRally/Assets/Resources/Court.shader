Shader "Rally/Court" {
 Properties { _Color ("Color", Color) = (1,1,1,1) }
 SubShader {
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   fixed4 _Color;
   float4 vert(float4 p : POSITION) : SV_POSITION {return UnityObjectToClipPos(p);}
   fixed4 frag() : SV_Target {return _Color;}
   ENDCG
  }
 }
}
