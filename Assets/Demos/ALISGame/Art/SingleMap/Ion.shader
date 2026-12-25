Shader "ALISGame/SingleMap/Ion" {
Properties {
 _Phase("Combat age",Range(0,1))=0
 _Mode("0 bolt 1 laser 2 aim 3 spark 4 charge",Float)=0
}
SubShader {
 Tags {"Queue"="Transparent+18" "RenderType"="Transparent"}
 Pass {
 Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float _Phase,_Mode;
 struct Out {float4 pos:SV_POSITION;float4 c:COLOR;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float3 view:TEXCOORD2;};
 Out vert(appdata_full v){
 Out o;
 float3 p=v.vertex.xyz;
 if (_Mode==3) p*=.35+.65*_Phase;
 if (_Mode==4) {
 float a=_Phase*3.14;
 p.xy=mul(float2x2(cos(a),-sin(a),sin(a),cos(a)),p.xy)*(1-.86*_Phase);
 }
 if (_Mode==1) p.xy*=1-.85*smoothstep(.74,1,_Phase);
 o.p=p;o.pos=UnityObjectToClipPos(float4(p,1));o.c=v.color;
 o.n=UnityObjectToWorldNormal(v.normal);o.view=WorldSpaceViewDir(float4(p,1));return o;
 }
 float4 frag(Out i):SV_Target{
 float a=1;
 float3 c=i.c.rgb;
 if(_Mode<1.5){
 float d=abs(dot(normalize(i.view),normalize(i.n)));
 float core=smoothstep(.64,.93,d);
 float stripe=sin(i.p.z*51-_Phase*22);
 c=lerp(float3(.009,.16,1),float3(.02,.92,1),smoothstep(.12,.72,d));
 c=lerp(c,float3(.96,1,1),core);
 if(_Mode<.5) a=smoothstep(-.24,.06,i.p.z);
 else {a=1-smoothstep(.78,1,_Phase);c+=.18*stripe*stripe*core;}
 }else if(_Mode==2) a=.6+.36*_Phase;
 else if(_Mode==3) a=1-_Phase;
 else a=1-smoothstep(.88,1,_Phase);
 return float4(c,a);
 }
 ENDCG
 }
}
}
