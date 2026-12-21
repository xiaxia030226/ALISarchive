Shader "SkyDeck/EvadeEcho" {
 SubShader {
  Tags { "Queue"="Transparent" "RenderType"="Transparent" }
  Pass {
   ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float _Fade;
   struct v2f { float4 pos:SV_POSITION; float rim:TEXCOORD0; };
   v2f vert(appdata_base v){
     v2f o;
     o.pos=UnityObjectToClipPos(v.vertex);
     o.rim=1-abs(mul((float3x3)UNITY_MATRIX_V,UnityObjectToWorldNormal(v.normal)).z);
     return o;
   }
   float4 frag(v2f i):SV_Target {
     return float4(.06,.46+.52*i.rim,1,_Fade*(.3+.55*i.rim));
   }
   ENDCG
  }
 }
}
