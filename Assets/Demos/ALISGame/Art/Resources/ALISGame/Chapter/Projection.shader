Shader "SkyDeck/Chapter Projection"
{
    Properties {
        _MainTex ("Color", 2D) = "white" {}
        _Mask ("Mask", Float) = 0
        _Flash ("Hit", Float) = 0
        _Fade ("Opacity", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Pass
        {
            Cull Off
            ZWrite On
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "../../../SkyDeck/AcademyLight.cginc"
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; };
            sampler2D _MainTex;
            float _Mask, _Flash, _Fade;
            V vert(appdata_base a) {
                V v;
                v.pos = UnityObjectToClipPos(a.vertex);
                v.uv = a.texcoord;
                v.n = UnityObjectToWorldNormal(a.normal);
                return v;
            }
            fixed4 frag(V v):SV_Target {
                fixed4 c = tex2D(_MainTex,v.uv);
                if (_Mask > 1.5) { clip(max(c.r,max(c.g,c.b)) - .08); c.rgb *= 1.65; }
                else {
                    if (_Mask > .5) clip(c.a - .4);
                    float d=dot(normalize(v.n),normalize(float3(.49,.8,-.4)));
                    c.rgb*=lerp(1,AcademyLight(d,1),.36);
                }
                clip(_Fade - frac(dot(floor(v.pos.xy),float2(.5,.25))));
                c.rgb = lerp(c.rgb,float3(1,.87,.78),_Flash);
                return fixed4(c.rgb,1);
            }
            ENDCG
        }
    }
}
